using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Api.Contracts;

public sealed record IntegrationRequestResponse(
    Guid Id,
    string Type,
    string Status,
    string SubjectReference,
    string? CorrelationId,
    IReadOnlyDictionary<string, string> Payload,
    string? ExternalReference,
    string? LastErrorCode,
    string? LastErrorMessage,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc,
    DateTimeOffset? SubmittedUtc,
    DateTimeOffset? CompletedUtc,
    DateTimeOffset? NextRetryAvailableUtc,
    IReadOnlyCollection<RetryAttemptResponse> RetryAttempts)
{
    public static IntegrationRequestResponse FromDomain(IntegrationRequest request) =>
        new(
            request.Id,
            request.Type.ToString(),
            request.Status.ToString(),
            request.SubjectReference,
            request.CorrelationId,
            new Dictionary<string, string>(request.Payload, StringComparer.OrdinalIgnoreCase),
            request.ExternalReference,
            request.LastErrorCode,
            request.LastErrorMessage,
            request.CreatedUtc,
            request.UpdatedUtc,
            request.SubmittedUtc,
            request.CompletedUtc,
            request.NextRetryAvailableUtc,
            request.RetryAttempts.Select(RetryAttemptResponse.FromDomain).ToArray());
}

public sealed record RetryAttemptResponse(
    Guid Id,
    int AttemptNumber,
    DateTimeOffset AttemptedUtc,
    bool Succeeded,
    bool WasTransientFailure,
    string? ExternalReference,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static RetryAttemptResponse FromDomain(RetryAttempt retryAttempt) =>
        new(
            retryAttempt.Id,
            retryAttempt.AttemptNumber,
            retryAttempt.AttemptedUtc,
            retryAttempt.Succeeded,
            retryAttempt.WasTransientFailure,
            retryAttempt.ExternalReference,
            retryAttempt.ErrorCode,
            retryAttempt.ErrorMessage);
}
