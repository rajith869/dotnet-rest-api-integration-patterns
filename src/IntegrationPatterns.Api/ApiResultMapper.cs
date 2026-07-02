using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;

namespace IntegrationPatterns.Api;

internal static class ApiResultMapper
{
    public static IResult ToErrorResult<T>(ServiceResult<T> result)
        where T : class =>
        result.ErrorType switch
        {
            ServiceErrorType.NotFound => ToProblem(result, StatusCodes.Status404NotFound, "Integration request not found"),
            ServiceErrorType.Validation => Results.ValidationProblem(
                result.ValidationErrors.ToDictionary(
                    item => item.Key,
                    item => item.Value,
                    StringComparer.OrdinalIgnoreCase),
                detail: result.Message,
                title: "Integration request validation failed",
                extensions: BuildExtensions(result)),
            ServiceErrorType.Conflict => ToProblem(result, StatusCodes.Status409Conflict, "Integration request conflict"),
            ServiceErrorType.TransientFailure => ToProblem(result, StatusCodes.Status503ServiceUnavailable, "Transient integration failure"),
            ServiceErrorType.BusinessFailure => ToProblem(result, StatusCodes.Status422UnprocessableEntity, "Business integration failure"),
            _ => ToProblem(result, StatusCodes.Status500InternalServerError, "Integration request failed")
        };

    private static IResult ToProblem<T>(ServiceResult<T> result, int statusCode, string title)
        where T : class =>
        Results.Problem(
            detail: result.Message,
            statusCode: statusCode,
            title: title,
            extensions: BuildExtensions(result));

    private static Dictionary<string, object?> BuildExtensions<T>(ServiceResult<T> result)
        where T : class
    {
        var extensions = new Dictionary<string, object?>
        {
            ["errorCode"] = result.ErrorCode
        };

        if (result.Value is IntegrationRequest request)
        {
            extensions["requestId"] = request.Id;
            extensions["requestStatus"] = request.Status.ToString();
            extensions["retryable"] = request.Status == IntegrationRequestStatus.RetryScheduled &&
                request.LastFailureWasTransient;

            if (request.NextRetryAvailableUtc is not null)
            {
                extensions["nextRetryAvailableUtc"] = request.NextRetryAvailableUtc;
            }
        }

        return extensions;
    }
}
