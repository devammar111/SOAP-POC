namespace Accounting.Domain;

public sealed class AuditLog(Guid organizationId, Guid userId, string entityName, Guid entityId, string operation,
    string previousValues, string newValues, DateTime timestamp, string correlationId) : ITenantRecord
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrganizationId { get; private init; } = organizationId;
    public Guid UserId { get; private init; } = userId;
    public string EntityName { get; private init; } = entityName;
    public Guid EntityId { get; private init; } = entityId;
    public string Operation { get; private init; } = operation;
    public string PreviousValues { get; private init; } = previousValues;
    public string NewValues { get; private init; } = newValues;
    public DateTime Timestamp { get; private init; } = timestamp;
    public string CorrelationId { get; private init; } = correlationId;
}

public sealed class IdempotencyRecord(Guid organizationId, string operation, string key,
    string fingerprint, DateTime createdAt) : ITenantRecord
{
    public Guid OrganizationId { get; private init; } = organizationId;
    public string Operation { get; private init; } = operation;
    public string Key { get; private init; } = key;
    public string Fingerprint { get; private init; } = fingerprint;
    public Guid ResultId { get; private set; }
    public DateTime CreatedAt { get; private init; } = createdAt;
    public void Complete(Guid resultId) => ResultId = resultId;
}

public sealed class DocumentSequence : ITenantRecord
{
    public Guid OrganizationId { get; private init; }
    public string DocumentType { get; private init; } = "";
    public long LastNumber { get; private init; }
}
