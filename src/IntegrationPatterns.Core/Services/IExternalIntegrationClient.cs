using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public interface IExternalIntegrationClient
{
    Task<ExternalServiceResponse> SubmitAsync(
        IntegrationRequest request,
        CancellationToken cancellationToken = default);
}

