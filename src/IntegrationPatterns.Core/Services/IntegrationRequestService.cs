using IntegrationPatterns.Core.Commands;
using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public sealed class IntegrationRequestService : IIntegrationRequestService
{
    private const string ValidationFailedCode = "VALIDATION_FAILED";
    private const string RequestNotFoundCode = "INTEGRATION_REQUEST_NOT_FOUND";
    private const string InvalidStateCode = "INVALID_REQUEST_STATE";
    private const string RetryLimitReachedCode = "RETRY_LIMIT_REACHED";

    private readonly IIntegrationRepository _repository;
    private readonly IExternalIntegrationClient _externalIntegrationClient;
    private readonly IIntegrationAuditLogger _auditLogger;
    private readonly IRetryPolicyService _retryPolicyService;
    private readonly IValidationService _validationService;

    public IntegrationRequestService(
        IIntegrationRepository repository,
        IExternalIntegrationClient externalIntegrationClient,
        IIntegrationAuditLogger auditLogger,
        IRetryPolicyService retryPolicyService,
        IValidationService validationService)
    {
        _repository = repository;
        _externalIntegrationClient = externalIntegrationClient;
        _auditLogger = auditLogger;
        _retryPolicyService = retryPolicyService;
        _validationService = validationService;
    }

    public async Task<ServiceResult<IntegrationRequest>> CreateAsync(
        CreateIntegrationRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = _validationService.ValidateForCreate(command);
        if (!validation.IsValid)
        {
            return ServiceResult<IntegrationRequest>.ValidationFailure(
                validation.Errors,
                ValidationFailedCode,
                "The integration request did not pass validation.");
        }

        var request = IntegrationRequest.Create(
            command.Type!.Value,
            command.SubjectReference!.Trim(),
            NormalizeOptional(command.CorrelationId),
            command.Payload!);

        await _repository.AddAsync(request, cancellationToken);
        await WriteAuditAsync(
            request.Id,
            "Created",
            "Integration request was created.",
            null,
            cancellationToken);

        return ServiceResult<IntegrationRequest>.Success(request);
    }

    public async Task<ServiceResult<IntegrationRequest>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var request = await _repository.GetByIdAsync(id, cancellationToken);
        return request is null
            ? ServiceResult<IntegrationRequest>.NotFound(
                RequestNotFoundCode,
                $"Integration request '{id}' was not found.")
            : ServiceResult<IntegrationRequest>.Success(request);
    }

    public Task<IReadOnlyCollection<IntegrationRequest>> ListAsync(
        CancellationToken cancellationToken = default) =>
        _repository.ListAsync(cancellationToken);

    public async Task<ServiceResult<IntegrationRequest>> SubmitAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var request = await _repository.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return ServiceResult<IntegrationRequest>.NotFound(
                RequestNotFoundCode,
                $"Integration request '{id}' was not found.");
        }

        if (request.Status == IntegrationRequestStatus.Completed)
        {
            return ServiceResult<IntegrationRequest>.Conflict(
                InvalidStateCode,
                "Completed integration requests cannot be submitted again.",
                request);
        }

        if (request.Status == IntegrationRequestStatus.RetryScheduled)
        {
            return ServiceResult<IntegrationRequest>.Conflict(
                InvalidStateCode,
                "This integration request is waiting for retry. Use the retry endpoint.",
                request);
        }

        var validation = _validationService.ValidateForSubmission(request);
        if (!validation.IsValid)
        {
            var now = DateTimeOffset.UtcNow;
            request.MarkValidationFailed(
                ValidationFailedCode,
                "The integration request did not pass submission validation.",
                now);
            await _repository.UpdateAsync(request, cancellationToken);
            await WriteAuditAsync(
                request.Id,
                "ValidationFailed",
                "Submission validation failed.",
                ValidationFailedCode,
                cancellationToken);

            return ServiceResult<IntegrationRequest>.ValidationFailure(
                validation.Errors,
                ValidationFailedCode,
                "The integration request did not pass submission validation.",
                request);
        }

        request.MarkSubmitted(DateTimeOffset.UtcNow);
        await _repository.UpdateAsync(request, cancellationToken);
        await WriteAuditAsync(
            request.Id,
            "Submitted",
            "Integration request was submitted to the external integration client.",
            null,
            cancellationToken);

        var response = await _externalIntegrationClient.SubmitAsync(request, cancellationToken);
        return await ApplyExternalResponseAsync(request, response, false, cancellationToken);
    }

    public async Task<ServiceResult<IntegrationRequest>> RetryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var request = await _repository.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return ServiceResult<IntegrationRequest>.NotFound(
                RequestNotFoundCode,
                $"Integration request '{id}' was not found.");
        }

        if (!_retryPolicyService.CanRetry(request))
        {
            return ServiceResult<IntegrationRequest>.Conflict(
                InvalidStateCode,
                "This integration request is not currently eligible for retry.",
                request);
        }

        var response = await _externalIntegrationClient.SubmitAsync(request, cancellationToken);
        return await ApplyExternalResponseAsync(request, response, true, cancellationToken);
    }

    private async Task<ServiceResult<IntegrationRequest>> ApplyExternalResponseAsync(
        IntegrationRequest request,
        ExternalServiceResponse response,
        bool isRetry,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        if (isRetry)
        {
            var retryAttempt = RetryAttempt.FromResponse(
                request.RetryAttempts.Count + 1,
                response,
                now);
            request.RecordRetryAttempt(retryAttempt, now);
        }

        if (response.IsSuccess)
        {
            request.MarkCompleted(response.ExternalReference, now);
            await _repository.UpdateAsync(request, cancellationToken);
            await WriteAuditAsync(
                request.Id,
                isRetry ? "RetrySucceeded" : "Completed",
                "External integration completed successfully.",
                null,
                cancellationToken);

            return ServiceResult<IntegrationRequest>.Success(request);
        }

        if (response.IsTransientFailure)
        {
            var nextAttemptNumber = request.RetryAttempts.Count + 1;
            var nextRetryAvailableUtc = now.Add(_retryPolicyService.GetRetryDelay(nextAttemptNumber));

            request.MarkRetryScheduled(
                response.ErrorCode ?? "TRANSIENT_FAILURE",
                response.ErrorMessage ?? "The external integration failed with a transient error.",
                now,
                nextRetryAvailableUtc);

            if (!_retryPolicyService.CanRetry(request))
            {
                request.MarkFailed(
                    RetryLimitReachedCode,
                    "Retry limit reached after transient external integration failures.",
                    true,
                    now);
                await _repository.UpdateAsync(request, cancellationToken);
                await WriteAuditAsync(
                    request.Id,
                    "RetryLimitReached",
                    "The retry limit was reached.",
                    RetryLimitReachedCode,
                    cancellationToken);

                return ServiceResult<IntegrationRequest>.TransientFailure(
                    RetryLimitReachedCode,
                    "Retry limit reached after transient external integration failures.",
                    request);
            }

            await _repository.UpdateAsync(request, cancellationToken);
            await WriteAuditAsync(
                request.Id,
                isRetry ? "RetryScheduledAgain" : "RetryScheduled",
                "A transient external integration failure was recorded.",
                response.ErrorCode,
                cancellationToken);

            return ServiceResult<IntegrationRequest>.TransientFailure(
                response.ErrorCode ?? "TRANSIENT_FAILURE",
                response.ErrorMessage ?? "The external integration failed with a transient error.",
                request);
        }

        request.MarkFailed(
            response.ErrorCode ?? "BUSINESS_FAILURE",
            response.ErrorMessage ?? "The external integration failed with a business error.",
            false,
            now);
        await _repository.UpdateAsync(request, cancellationToken);
        await WriteAuditAsync(
            request.Id,
            "BusinessFailure",
            "A non-retryable external integration failure was recorded.",
            response.ErrorCode,
            cancellationToken);

        return ServiceResult<IntegrationRequest>.BusinessFailure(
            response.ErrorCode ?? "BUSINESS_FAILURE",
            response.ErrorMessage ?? "The external integration failed with a business error.",
            request);
    }

    private Task WriteAuditAsync(
        Guid requestId,
        string action,
        string message,
        string? detailCode,
        CancellationToken cancellationToken) =>
        _auditLogger.LogAsync(
            IntegrationAuditLog.Create(requestId, action, message, detailCode),
            cancellationToken);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
