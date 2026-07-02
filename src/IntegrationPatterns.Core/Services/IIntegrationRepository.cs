using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public interface IIntegrationRepository
{
    Task AddAsync(IntegrationRequest request, CancellationToken cancellationToken = default);

    Task<IntegrationRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<IntegrationRequest>> ListAsync(CancellationToken cancellationToken = default);

    Task UpdateAsync(IntegrationRequest request, CancellationToken cancellationToken = default);
}

