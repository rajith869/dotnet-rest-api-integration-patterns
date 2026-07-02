using System.Collections.Concurrent;
using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;

namespace IntegrationPatterns.Infrastructure.Audit;

public sealed class InMemoryIntegrationAuditLogger : IIntegrationAuditLogger
{
    private readonly ConcurrentBag<IntegrationAuditLog> _auditLogs = [];

    public Task LogAsync(IntegrationAuditLog auditLog, CancellationToken cancellationToken = default)
    {
        _auditLogs.Add(auditLog);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<IntegrationAuditLog>> ListAsync(
        Guid? integrationRequestId = null,
        CancellationToken cancellationToken = default)
    {
        var logs = _auditLogs
            .Where(log => integrationRequestId is null || log.IntegrationRequestId == integrationRequestId)
            .OrderBy(log => log.OccurredUtc)
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<IntegrationAuditLog>>(logs);
    }
}

