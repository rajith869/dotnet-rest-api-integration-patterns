using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public interface IIntegrationAuditLogger
{
    Task LogAsync(IntegrationAuditLog auditLog, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<IntegrationAuditLog>> ListAsync(
        Guid? integrationRequestId = null,
        CancellationToken cancellationToken = default);
}
