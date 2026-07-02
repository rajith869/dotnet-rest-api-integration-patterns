using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public interface IRetryPolicyService
{
    int MaxRetryAttempts { get; }

    bool CanRetry(IntegrationRequest request);

    TimeSpan GetRetryDelay(int attemptNumber);
}

