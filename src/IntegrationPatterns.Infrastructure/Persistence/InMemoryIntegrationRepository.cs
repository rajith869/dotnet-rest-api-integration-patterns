using System.Collections.Concurrent;
using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;

namespace IntegrationPatterns.Infrastructure.Persistence;

public sealed class InMemoryIntegrationRepository : IIntegrationRepository
{
    private readonly ConcurrentDictionary<Guid, IntegrationRequest> _requests = new();

    public Task AddAsync(IntegrationRequest request, CancellationToken cancellationToken = default)
    {
        _requests[request.Id] = request;
        return Task.CompletedTask;
    }

    public Task<IntegrationRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _requests.TryGetValue(id, out var request);
        return Task.FromResult(request);
    }

    public Task<IReadOnlyCollection<IntegrationRequest>> ListAsync(CancellationToken cancellationToken = default)
    {
        var requests = _requests.Values
            .OrderByDescending(request => request.CreatedUtc)
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<IntegrationRequest>>(requests);
    }

    public Task UpdateAsync(IntegrationRequest request, CancellationToken cancellationToken = default)
    {
        _requests[request.Id] = request;
        return Task.CompletedTask;
    }
}

