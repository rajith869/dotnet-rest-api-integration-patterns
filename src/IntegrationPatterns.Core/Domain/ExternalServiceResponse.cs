namespace IntegrationPatterns.Core.Domain;

public sealed record ExternalServiceResponse(
    bool IsSuccess,
    bool IsTransientFailure,
    string? ExternalReference,
    string? ErrorCode,
    string? ErrorMessage,
    int StatusCode)
{
    public static ExternalServiceResponse Success(string externalReference, int statusCode = 200) =>
        new(true, false, externalReference, null, null, statusCode);

    public static ExternalServiceResponse TransientFailure(
        string errorCode,
        string errorMessage,
        int statusCode = 503) =>
        new(false, true, null, errorCode, errorMessage, statusCode);

    public static ExternalServiceResponse BusinessFailure(
        string errorCode,
        string errorMessage,
        int statusCode = 422) =>
        new(false, false, null, errorCode, errorMessage, statusCode);
}

