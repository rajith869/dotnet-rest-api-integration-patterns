namespace IntegrationPatterns.Core.Domain;

public sealed record IntegrationAuditLog(
    Guid Id,
    Guid IntegrationRequestId,
    string Action,
    string Message,
    DateTimeOffset OccurredUtc,
    string? DetailCode)
{
    public static IntegrationAuditLog Create(
        Guid integrationRequestId,
        string action,
        string message,
        string? detailCode = null,
        DateTimeOffset? occurredUtc = null) =>
        new(Guid.NewGuid(), integrationRequestId, action, message, occurredUtc ?? DateTimeOffset.UtcNow, detailCode);
}

