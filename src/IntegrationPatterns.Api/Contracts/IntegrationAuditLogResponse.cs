using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Api.Contracts;

public sealed record IntegrationAuditLogResponse(
    Guid Id,
    Guid IntegrationRequestId,
    string Action,
    string Message,
    DateTimeOffset OccurredUtc,
    string? DetailCode)
{
    public static IntegrationAuditLogResponse FromDomain(IntegrationAuditLog auditLog) =>
        new(
            auditLog.Id,
            auditLog.IntegrationRequestId,
            auditLog.Action,
            auditLog.Message,
            auditLog.OccurredUtc,
            auditLog.DetailCode);
}
