using System.Security.Claims;
using System.Text;
using Accounting.Application;
using Accounting.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Accounting.SoapApi.Security;

internal sealed class JwtSettings
{
    public string Issuer { get; init; } = "accounting-soap";
    public string Audience { get; init; } = "accounting-clients";
    public string SigningKey { get; init; } = "073e7d270291302186bb1de9a287554f";
    public int AccessMinutes { get; init; } = 15;
    public int RefreshDays { get; init; } = 14;
    public SymmetricSecurityKey Key => new(Encoding.UTF8.GetBytes(SigningKey));

    public void Validate()
    {
        if (Encoding.UTF8.GetByteCount(SigningKey) < 32 || string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience)
            || AccessMinutes is < 1 or > 60 || RefreshDays is < 1 or > 90)
            throw new InvalidOperationException("Set Jwt__SigningKey (at least 32 bytes) and valid JWT issuer, audience and lifetimes.");
    }
}

internal sealed class AccessTokenIssuer(JwtSettings settings, TimeProvider clock) : IAccessTokenIssuer
{
    public (string Token, DateTime ExpiresAt) Issue(OperationIdentity identity, string securityStamp)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(settings.AccessMinutes);
        var principal = PermissionPolicies.Principal(identity);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(settings.Key, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(principal.Claims.Append(new Claim("sst", securityStamp))
                .Append(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))))
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}

internal static class PermissionPolicies
{
    public static IServiceCollection AddAccountingSecurity(this IServiceCollection services, JwtSettings settings)
    {
        services.AddSingleton(settings);
        services.AddSingleton<IAccessTokenIssuer, AccessTokenIssuer>();
        services.AddScoped<IOperationAuthorization, OperationAuthorization>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = settings.Key,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ValidateIssuer = true,
                ValidIssuer = settings.Issuer,
                ValidateAudience = true,
                ValidAudience = settings.Audience,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ClockSkew = TimeSpan.Zero,
                NameClaimType = "name",
                RoleClaimType = "role"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = ValidateMembership,
                OnAuthenticationFailed = context =>
                {
                    context.HttpContext.RequestServices.GetRequiredService<ILogger<AccessTokenIssuer>>()
                        .LogDebug("Bearer token rejected by {FailureType}", context.Exception.GetType().Name);
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
            foreach (var permission in Roles.AllPermissions)
                options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().RequireClaim("permission", permission));
            options.AddPolicy("Organizations.Create", policy => policy.RequireAuthenticatedUser()
                .RequireRole(Roles.SuperAdmin).RequireClaim("permission", "Organizations.Create"));
        });
        return services;
    }

    private static async Task ValidateMembership(TokenValidatedContext context)
    {
        var claims = context.Principal;
        if (claims is null || !Guid.TryParse(claims.FindFirstValue("sub"), out var userId)
            || !Guid.TryParse(claims.FindFirstValue("org"), out var organizationId))
        {
            context.Fail("Invalid identity.");
            return;
        }

        var directory = context.HttpContext.RequestServices.GetRequiredService<MembershipDirectory>();
        var member = await directory.Find(userId, organizationId, context.HttpContext.RequestAborted);
        if (member is null || member.Value.User.SecurityStamp is not { } stamp || claims.FindFirstValue("sst") != stamp
            || !claims.FindAll("role").Select(claim => claim.Value).ToHashSet().SetEquals(member.Value.Identity.Roles))
        {
            context.Fail("Membership or session is no longer valid.");
            return;
        }

        context.Principal = Principal(member.Value.Identity);
        context.HttpContext.Items[typeof(OperationIdentity)] = member.Value.Identity;
    }

    public static ClaimsPrincipal Principal(OperationIdentity identity) => new(new ClaimsIdentity(
        new[]
        {
            new Claim("sub", identity.UserId.ToString("D")), new Claim("org", identity.OrganizationId.ToString("D")),
            new Claim("name", identity.UserName)
        }.Concat(identity.Roles.Select(role => new Claim("role", role)))
         .Concat(identity.Permissions.Select(permission => new Claim("permission", permission))),
        JwtBearerDefaults.AuthenticationScheme, "name", "role"));

    private sealed class OperationAuthorization(IAuthorizationService policies, CallerSession caller) : IOperationAuthorization
    {
        public async Task<bool> Allows(string permission, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            return caller.Identity is { } identity && (await policies.AuthorizeAsync(Principal(identity), permission)).Succeeded;
        }
    }
}
