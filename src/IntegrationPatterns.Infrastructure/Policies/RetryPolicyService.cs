using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;

namespace IntegrationPatterns.Infrastructure.Policies;

public sealed class RetryPolicyService : IRetryPolicyService
{
    public int MaxRetryAttempts => 3;

    public bool CanRetry(IntegrationRequest request) =>
        request.Status == IntegrationRequestStatus.RetryScheduled &&
        request.LastFailureWasTransient &&
        request.RetryAttempts.Count < MaxRetryAttempts;

    public TimeSpan GetRetryDelay(int attemptNumber) =>
        attemptNumber switch
        {
            <= 1 => TimeSpan.FromSeconds(5),
            2 => TimeSpan.FromSeconds(15),
            _ => TimeSpan.FromSeconds(30)
        };
}

