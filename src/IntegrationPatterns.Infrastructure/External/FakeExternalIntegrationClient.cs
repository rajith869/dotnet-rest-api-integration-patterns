using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;

namespace IntegrationPatterns.Infrastructure.External;

public sealed class FakeExternalIntegrationClient : IExternalIntegrationClient
{
    public Task<ExternalServiceResponse> SubmitAsync(
        IntegrationRequest request,
        CancellationToken cancellationToken = default)
    {
        var scenario = TryGetPayloadValue(request, "simulate")?.Trim().ToLowerInvariant();

        var response = scenario switch
        {
            "transient" => ExternalServiceResponse.TransientFailure(
                "TRANSIENT_EXTERNAL_SERVICE_UNAVAILABLE",
                "The simulated external service is temporarily unavailable."),

            "transient-once" when request.Status != IntegrationRequestStatus.RetryScheduled =>
                ExternalServiceResponse.TransientFailure(
                    "TRANSIENT_EXTERNAL_SERVICE_UNAVAILABLE",
                    "The simulated external service is temporarily unavailable."),

            "business-error" => ExternalServiceResponse.BusinessFailure(
                "EXTERNAL_BUSINESS_RULE_REJECTED",
                "The simulated external service rejected the request for a business-rule reason."),

            _ => ExternalServiceResponse.Success(BuildExternalReference(request))
        };

        return Task.FromResult(response);
    }

    private static string BuildExternalReference(IntegrationRequest request)
    {
        var typeCode = request.Type.ToString().ToUpperInvariant();
        var idCode = request.Id.ToString("N")[..8].ToUpperInvariant();
        return $"EXT-{typeCode}-{idCode}";
    }

    private static string? TryGetPayloadValue(IntegrationRequest request, string key)
    {
        foreach (var item in request.Payload)
        {
            if (string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return item.Value;
            }
        }

        return null;
    }
}

