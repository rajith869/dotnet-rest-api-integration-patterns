namespace IntegrationPatterns.Core.Domain;

public sealed class IntegrationRequest
{
    private readonly Dictionary<string, string> _payload;
    private readonly List<RetryAttempt> _retryAttempts = [];

    private IntegrationRequest(
        Guid id,
        IntegrationRequestType type,
        string subjectReference,
        string? correlationId,
        IReadOnlyDictionary<string, string> payload,
        DateTimeOffset createdUtc)
    {
        Id = id;
        Type = type;
        Status = IntegrationRequestStatus.Created;
        SubjectReference = subjectReference;
        CorrelationId = correlationId;
        _payload = new Dictionary<string, string>(payload, StringComparer.OrdinalIgnoreCase);
        CreatedUtc = createdUtc;
        UpdatedUtc = createdUtc;
    }

    public Guid Id { get; }

    public IntegrationRequestType Type { get; }

    public IntegrationRequestStatus Status { get; private set; }

    public string SubjectReference { get; }

    public string? CorrelationId { get; }

    public IReadOnlyDictionary<string, string> Payload => _payload;

    public IReadOnlyList<RetryAttempt> RetryAttempts => _retryAttempts.AsReadOnly();

    public DateTimeOffset CreatedUtc { get; }

    public DateTimeOffset UpdatedUtc { get; private set; }

    public DateTimeOffset? SubmittedUtc { get; private set; }

    public DateTimeOffset? CompletedUtc { get; private set; }

    public DateTimeOffset? NextRetryAvailableUtc { get; private set; }

    public string? ExternalReference { get; private set; }

    public string? LastErrorCode { get; private set; }

    public string? LastErrorMessage { get; private set; }

    public bool LastFailureWasTransient { get; private set; }

    public static IntegrationRequest Create(
        IntegrationRequestType type,
        string subjectReference,
        string? correlationId,
        IReadOnlyDictionary<string, string> payload,
        DateTimeOffset? createdUtc = null) =>
        new(Guid.NewGuid(), type, subjectReference, correlationId, payload, createdUtc ?? DateTimeOffset.UtcNow);

    public void MarkSubmitted(DateTimeOffset submittedUtc)
    {
        Status = IntegrationRequestStatus.Submitted;
        SubmittedUtc = submittedUtc;
        NextRetryAvailableUtc = null;
        ClearError();
        Touch(submittedUtc);
    }

    public void MarkCompleted(string? externalReference, DateTimeOffset completedUtc)
    {
        Status = IntegrationRequestStatus.Completed;
        ExternalReference = externalReference;
        CompletedUtc = completedUtc;
        NextRetryAvailableUtc = null;
        ClearError();
        Touch(completedUtc);
    }

    public void MarkRetryScheduled(
        string errorCode,
        string errorMessage,
        DateTimeOffset updatedUtc,
        DateTimeOffset nextRetryAvailableUtc)
    {
        Status = IntegrationRequestStatus.RetryScheduled;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage;
        LastFailureWasTransient = true;
        NextRetryAvailableUtc = nextRetryAvailableUtc;
        Touch(updatedUtc);
    }

    public void MarkFailed(
        string errorCode,
        string errorMessage,
        bool wasTransientFailure,
        DateTimeOffset updatedUtc)
    {
        Status = IntegrationRequestStatus.Failed;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage;
        LastFailureWasTransient = wasTransientFailure;
        NextRetryAvailableUtc = null;
        Touch(updatedUtc);
    }

    public void MarkValidationFailed(
        string errorCode,
        string errorMessage,
        DateTimeOffset updatedUtc)
    {
        Status = IntegrationRequestStatus.ValidationFailed;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage;
        LastFailureWasTransient = false;
        NextRetryAvailableUtc = null;
        Touch(updatedUtc);
    }

    public void RecordRetryAttempt(RetryAttempt retryAttempt, DateTimeOffset updatedUtc)
    {
        _retryAttempts.Add(retryAttempt);
        Touch(updatedUtc);
    }

    private void ClearError()
    {
        LastErrorCode = null;
        LastErrorMessage = null;
        LastFailureWasTransient = false;
    }

    private void Touch(DateTimeOffset updatedUtc)
    {
        UpdatedUtc = updatedUtc;
    }
}
