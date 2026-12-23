using Microsoft.AspNetCore.Identity;

namespace Accounting.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>;

public sealed class OrganizationMembership(Guid organizationId, Guid userId, string role)
{
    public Guid OrganizationId { get; private init; } = organizationId;
    public Guid UserId { get; private init; } = userId;
    public string Role { get; private init; } = role;
}

public sealed class RefreshTokenRecord(string hash, Guid organizationId, Guid userId, DateTime expiresAt, string securityStamp)
{
    public string Hash { get; private init; } = hash;
    public Guid OrganizationId { get; private init; } = organizationId;
    public Guid UserId { get; private init; } = userId;
    public DateTime ExpiresAt { get; private init; } = expiresAt;
    public string SecurityStamp { get; private init; } = securityStamp;
    public DateTime? RevokedAt { get; private set; }
    public void Revoke(DateTime now) => RevokedAt ??= now;
}

public sealed record IdentityOptionsForAccounting(int RefreshDays);
