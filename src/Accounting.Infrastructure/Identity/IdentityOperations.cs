using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Accounting.Application;
using Accounting.Domain;
using Accounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Identity;

public interface IAccessTokenIssuer
{
    (string Token, DateTime ExpiresAt) Issue(OperationIdentity identity, string securityStamp);
}

public sealed class MembershipDirectory(AccountingDbContext db, UserManager<AppUser> users)
{
    public async Task<(AppUser User, OperationIdentity Identity)?> Find(Guid userId, Guid organizationId, CancellationToken ct)
    {
        var organizationActive = await db.Set<Organization>().IgnoreQueryFilters(["OrganizationIsolation"]).AsNoTracking()
            .AnyAsync(org => org.Id == organizationId, ct);
        if (!organizationActive) return null;
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || await users.IsLockedOutAsync(user)) return null;
        var roles = await db.Set<OrganizationMembership>().AsNoTracking()
            .Where(row => row.UserId == userId && row.OrganizationId == organizationId)
            .OrderBy(row => row.Role).Select(row => row.Role).ToArrayAsync(ct);
        return roles.Length == 0 ? null : (user, new(user.Id, organizationId, user.UserName ?? "", roles, Roles.PermissionsFor(roles)));
    }
}

internal sealed class IdentityOperations(AccountingDbContext db, UserManager<AppUser> users, MembershipDirectory membership,
    CallerSession caller, TimeProvider clock, IAccessTokenIssuer tokens, IdentityOptionsForAccounting settings)
    : IIdentityOperations, IOrganizationDirectory
{
    private OperationIdentity Current => caller.Identity!;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<TokenView> Login(LoginInput input, CancellationToken ct)
    {
        var name = input.UsernameOrEmail.Trim();
        var user = await users.FindByNameAsync(name) ?? await users.FindByEmailAsync(name);
        var account = user is null ? null : await membership.Find(user.Id, input.OrganizationId, ct);
        if (account is null || user is null) throw Unauthorized();
        if (!await users.CheckPasswordAsync(user, input.Password))
        {
            EnsureSuccess(await users.AccessFailedAsync(user));
            throw Unauthorized();
        }

        EnsureSuccess(await users.ResetAccessFailedCountAsync(user));
        var response = NewTokens(user, account.Value.Identity);
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<TokenView> RefreshToken(RefreshInput input, CancellationToken ct)
    {
        var hash = Hash(input.RefreshToken);
        var original = await db.Set<RefreshTokenRecord>().AsNoTracking().SingleOrDefaultAsync(row => row.Hash == hash, ct);
        if (original is null) throw Unauthorized();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({original.OrganizationId.ToString("D")}, 0))", ct);
        var token = await db.Set<RefreshTokenRecord>().SingleAsync(row => row.Hash == hash, ct);
        if (token.RevokedAt is not null || token.ExpiresAt <= Now) throw Unauthorized();
        var member = await membership.Find(token.UserId, token.OrganizationId, ct);
        if (member is null || token.SecurityStamp != member.Value.User.SecurityStamp) throw Unauthorized();
        token.Revoke(Now);
        return NewTokens(member.Value.User, member.Value.Identity);
    }

    public async Task<Acknowledgement> RevokeToken(RefreshInput input, CancellationToken ct)
    {
        var hash = Hash(input.RefreshToken);
        var token = await db.Set<RefreshTokenRecord>().SingleOrDefaultAsync(row => row.Hash == hash
            && row.UserId == Current.UserId && row.OrganizationId == Current.OrganizationId, ct);
        token?.Revoke(Now);
        return new(true);
    }

    public async Task<Acknowledgement> ChangePassword(ChangePasswordInput input, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(Current.UserId.ToString()) ?? throw Unauthorized();
        EnsureSuccess(await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword));
        var active = await db.Set<RefreshTokenRecord>().Where(row => row.UserId == user.Id && row.RevokedAt == null).ToArrayAsync(ct);
        foreach (var token in active) token.Revoke(Now);
        Audit(user.Id, "ChangePassword", null, null);
        return new(true);
    }

    public async Task<UserView> GetCurrentUser(EmptyInput input, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(Current.UserId.ToString()) ?? throw Unauthorized();
        return View(user, Current.Roles);
    }

    public async Task<UserView> CreateUser(UserInput input, CancellationToken ct)
    {
        var roles = ValidateRoleGrant(input.Roles);
        var name = Rules.Text(input.Username, 100, true);
        var email = Rules.Text(input.Email, 254, true);
        Rules.Require(await users.FindByNameAsync(name) is null && await users.FindByEmailAsync(email) is null,
            "DUPLICATE_RESOURCE", "The username or email is already in use.");
        var user = new AppUser { Id = Guid.NewGuid(), UserName = name, Email = email, LockoutEnabled = true };
        EnsureSuccess(await users.CreateAsync(user, input.Password));
        foreach (var role in roles) db.Add(new OrganizationMembership(Current.OrganizationId, user.Id, role));
        Audit(user.Id, "CreateUser", null, roles);
        return View(user, roles);
    }

    public async Task<UserView> GetUserById(EntityKey input, CancellationToken ct)
    {
        var roles = await MemberRoles(input.Id, ct);
        var user = await users.FindByIdAsync(input.Id.ToString()) ?? throw MissingUser();
        return View(user, roles);
    }

    public async Task<PagedUserView> GetUsers(PageInput input, CancellationToken ct)
    {
        var (page, size) = Bounds(input.Page, input.PageSize);
        var memberships = db.Set<OrganizationMembership>().AsNoTracking().Where(row => row.OrganizationId == Current.OrganizationId);
        var query = users.Users.AsNoTracking().Where(user => memberships.Any(row => row.UserId == user.Id));
        var term = Rules.Text(input.Search, 254).ToUpperInvariant();
        if (term.Length > 0) query = query.Where(user => user.NormalizedUserName!.Contains(term) || user.NormalizedEmail!.Contains(term));
        var count = await query.CountAsync(ct);
        var accounts = await query.OrderBy(user => user.NormalizedUserName).ThenBy(user => user.Id)
            .Skip((page - 1) * size).Take(size).ToArrayAsync(ct);
        var ids = accounts.Select(user => user.Id).ToArray();
        var roleRows = await memberships.Where(row => ids.Contains(row.UserId)).ToArrayAsync(ct);
        var byUser = roleRows.ToLookup(row => row.UserId, row => row.Role);
        return new(accounts.Select(user => View(user, byUser[user.Id].Order().ToArray())).ToArray(), page, size, count);
    }

    public async Task<UserView> SetUserRoles(UserRolesInput input, CancellationToken ct)
    {
        var requested = ValidateRoleGrant(input.Roles);
        var current = await ManageMember(input.UserId, ct);
        var previous = current.Select(row => row.Role).Order().ToArray();
        foreach (var row in current.Where(row => !requested.Contains(row.Role))) db.Remove(row);
        foreach (var role in requested.Except(previous)) db.Add(new OrganizationMembership(Current.OrganizationId, input.UserId, role));
        var user = await users.FindByIdAsync(input.UserId.ToString()) ?? throw MissingUser();
        Audit(user.Id, "SetUserRoles", previous, requested);
        return View(user, requested);
    }

    public async Task<Acknowledgement> RemoveUser(EntityKey input, CancellationToken ct)
    {
        var rows = await ManageMember(input.Id, ct);
        db.RemoveRange(rows);
        var active = await db.Set<RefreshTokenRecord>().Where(row => row.OrganizationId == Current.OrganizationId
            && row.UserId == input.Id && row.RevokedAt == null).ToArrayAsync(ct);
        foreach (var token in active) token.Revoke(Now);
        Audit(input.Id, "RemoveUser", rows.Select(row => row.Role).Order().ToArray(), null);
        return new(true);
    }

    public Task AssignOwner(Guid organizationId, Guid userId, CancellationToken ct)
    {
        db.Add(new OrganizationMembership(organizationId, userId, Roles.SuperAdmin));
        return Task.CompletedTask;
    }

    private async Task<OrganizationMembership[]> ManageMember(Guid userId, CancellationToken ct)
    {
        Rules.Require(userId != Current.UserId, "FORBIDDEN", "You cannot change your own membership.");
        var rows = await db.Set<OrganizationMembership>().Where(row => row.OrganizationId == Current.OrganizationId
            && row.UserId == userId).ToArrayAsync(ct);
        if (rows.Length == 0) throw MissingUser();
        ValidateRoleGrant(rows.Select(row => row.Role));
        return rows;
    }

    private async Task<string[]> MemberRoles(Guid userId, CancellationToken ct)
    {
        var roles = await db.Set<OrganizationMembership>().AsNoTracking().Where(row => row.OrganizationId == Current.OrganizationId
            && row.UserId == userId).OrderBy(row => row.Role).Select(row => row.Role).ToArrayAsync(ct);
        return roles.Length > 0 ? roles : throw MissingUser();
    }

    private string[] ValidateRoleGrant(IEnumerable<string>? requested)
    {
        var roles = requested?.Distinct().Order().ToArray() ?? [];
        Rules.Require(roles.Length > 0 && roles.All(Roles.Names.Contains), "VALIDATION_ERROR", "Supply one or more recognized roles.");
        Rules.Require(Current.Roles.Contains(Roles.SuperAdmin) || !roles.Any(role => role is Roles.SuperAdmin or Roles.Admin),
            "FORBIDDEN", "Only a SuperAdmin can manage administrative memberships.");
        return roles;
    }

    private TokenView NewTokens(AppUser user, OperationIdentity identity)
    {
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var stamp = user.SecurityStamp ?? throw Unauthorized();
        db.Add(new RefreshTokenRecord(Hash(refresh), identity.OrganizationId, identity.UserId, Now.AddDays(settings.RefreshDays), stamp));
        var access = tokens.Issue(identity, stamp);
        return new(access.Token, refresh, "Bearer", access.ExpiresAt, identity.UserId, identity.UserName,
            identity.OrganizationId, identity.Roles, identity.Permissions);
    }

    private UserView View(AppUser user, string[] roles) => new(user.Id, user.UserName ?? "", user.Email ?? "",
        Current.OrganizationId, roles, Roles.PermissionsFor(roles));

    private void Audit(Guid userId, string operation, string[]? oldRoles, string[]? newRoles) => db.Add(new AuditLog(
        Current.OrganizationId, Current.UserId, "OrganizationMembership", userId, operation, JsonSerializer.Serialize(oldRoles),
        JsonSerializer.Serialize(newRoles), Now, caller.CorrelationId));

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static AccountingException Unauthorized() => new("UNAUTHENTICATED", "Invalid credentials or token.");
    private static AccountingException MissingUser() => new("RESOURCE_NOT_FOUND", "The requested organization member was not found.");

    private static (int Page, int Size) Bounds(int page, int size)
    {
        page = page == 0 ? 1 : page;
        size = size == 0 ? 50 : size;
        Rules.Require(page is >= 1 and <= 100_000 && size is >= 1 and <= 200, "VALIDATION_ERROR", "Invalid page or page size.");
        return (page, size);
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded) return;
        if (result.Errors.Any(error => error.Code == "ConcurrencyFailure"))
            throw new AccountingException("CONCURRENCY_CONFLICT", "The user account changed.");
        throw new RequestValidationException(new Dictionary<string, string[]>
        {
            ["Identity"] = result.Errors.Select(error => error.Code).Distinct().ToArray()
        });
    }
}
