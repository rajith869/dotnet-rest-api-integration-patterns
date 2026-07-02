using IntegrationPatterns.Core.Commands;
using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public interface IIntegrationRequestService
{
    Task<ServiceResult<IntegrationRequest>> CreateAsync(
        CreateIntegrationRequestCommand command,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IntegrationRequest>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<IntegrationRequest>> ListAsync(
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IntegrationRequest>> SubmitAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IntegrationRequest>> RetryAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}

