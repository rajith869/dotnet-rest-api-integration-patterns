namespace IntegrationPatterns.Core.Domain;

public sealed class RetryAttempt
{
    private RetryAttempt(
        Guid id,
        int attemptNumber,
        DateTimeOffset attemptedUtc,
        bool succeeded,
        bool wasTransientFailure,
        string? externalReference,
        string? errorCode,
        string? errorMessage)
    {
        Id = id;
        AttemptNumber = attemptNumber;
        AttemptedUtc = attemptedUtc;
        Succeeded = succeeded;
        WasTransientFailure = wasTransientFailure;
        ExternalReference = externalReference;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public Guid Id { get; }

    public int AttemptNumber { get; }

    public DateTimeOffset AttemptedUtc { get; }

    public bool Succeeded { get; }

    public bool WasTransientFailure { get; }

    public string? ExternalReference { get; }

    public string? ErrorCode { get; }

    public string? ErrorMessage { get; }

    public static RetryAttempt FromResponse(
        int attemptNumber,
        ExternalServiceResponse response,
        DateTimeOffset attemptedUtc) =>
        new(
            Guid.NewGuid(),
            attemptNumber,
            attemptedUtc,
            response.IsSuccess,
            response.IsTransientFailure,
            response.ExternalReference,
            response.ErrorCode,
            response.ErrorMessage);
}

