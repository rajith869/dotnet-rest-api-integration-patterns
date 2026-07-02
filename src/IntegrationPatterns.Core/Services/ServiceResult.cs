namespace IntegrationPatterns.Core.Services;

public sealed class ServiceResult<T>
    where T : class
{
    private static readonly IReadOnlyDictionary<string, string[]> EmptyValidationErrors =
        new Dictionary<string, string[]>();

    private ServiceResult(
        bool isSuccess,
        T? value,
        ServiceErrorType errorType,
        string errorCode,
        string message,
        IReadOnlyDictionary<string, string[]> validationErrors)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorType = errorType;
        ErrorCode = errorCode;
        Message = message;
        ValidationErrors = validationErrors;
    }

    public bool IsSuccess { get; }

    public T? Value { get; }

    public ServiceErrorType ErrorType { get; }

    public string ErrorCode { get; }

    public string Message { get; }

    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; }

    public static ServiceResult<T> Success(T value) =>
        new(true, value, ServiceErrorType.None, string.Empty, string.Empty, EmptyValidationErrors);

    public static ServiceResult<T> NotFound(string errorCode, string message) =>
        new(false, null, ServiceErrorType.NotFound, errorCode, message, EmptyValidationErrors);

    public static ServiceResult<T> ValidationFailure(
        IReadOnlyDictionary<string, string[]> validationErrors,
        string errorCode,
        string message,
        T? value = null) =>
        new(false, value, ServiceErrorType.Validation, errorCode, message, validationErrors);

    public static ServiceResult<T> Conflict(string errorCode, string message, T? value = null) =>
        new(false, value, ServiceErrorType.Conflict, errorCode, message, EmptyValidationErrors);

    public static ServiceResult<T> TransientFailure(string errorCode, string message, T? value = null) =>
        new(false, value, ServiceErrorType.TransientFailure, errorCode, message, EmptyValidationErrors);

    public static ServiceResult<T> BusinessFailure(string errorCode, string message, T? value = null) =>
        new(false, value, ServiceErrorType.BusinessFailure, errorCode, message, EmptyValidationErrors);
}

