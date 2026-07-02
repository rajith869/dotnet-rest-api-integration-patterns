using IntegrationPatterns.Core.Commands;
using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;
using IntegrationPatterns.Infrastructure.Audit;
using IntegrationPatterns.Infrastructure.External;
using IntegrationPatterns.Infrastructure.Persistence;
using IntegrationPatterns.Infrastructure.Policies;
using IntegrationPatterns.Infrastructure.Validation;
using Xunit;

namespace IntegrationPatterns.Tests;

public sealed class IntegrationRequestServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_CreatesRequestAndWritesAuditLog()
    {
        var service = CreateService(out _, out var auditLogger);

        var result = await service.CreateAsync(CreateCommand(
            IntegrationRequestType.DocumentProcessing,
            "DOCUMENT-SUBJECT-001",
            new Dictionary<string, string>
            {
                ["documentReference"] = "DOC-001"
            }));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(IntegrationRequestStatus.Created, result.Value.Status);

        var auditLogs = await auditLogger.ListAsync(result.Value.Id);
        Assert.Contains(auditLogs, log => log.Action == "Created");
    }

    [Fact]
    public async Task CreateAsync_WithMissingRequiredPayload_ReturnsValidationFailure()
    {
        var service = CreateService(out _, out _);

        var result = await service.CreateAsync(CreateCommand(
            IntegrationRequestType.VehicleValuation,
            "VALUATION-SUBJECT-001",
            new Dictionary<string, string>()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.Validation, result.ErrorType);
        Assert.Contains("payload", result.ValidationErrors.Keys.Single());
    }

    [Fact]
    public async Task SubmitAsync_WithSuccessfulExternalResponse_CompletesRequest()
    {
        var service = CreateService(out _, out var auditLogger);
        var createResult = await service.CreateAsync(CreateCommand(
            IntegrationRequestType.SalesWorkflow,
            "SALES-SUBJECT-001",
            new Dictionary<string, string>
            {
                ["salesReference"] = "SALE-001"
            }));

        var submitResult = await service.SubmitAsync(createResult.Value!.Id);

        Assert.True(submitResult.IsSuccess);
        Assert.Equal(IntegrationRequestStatus.Completed, submitResult.Value!.Status);
        Assert.NotNull(submitResult.Value.ExternalReference);

        var auditLogs = await auditLogger.ListAsync(createResult.Value.Id);
        Assert.Contains(auditLogs, log => log.Action == "Completed");
    }

    [Fact]
    public async Task SubmitAsync_WithTransientFailure_SchedulesRetryAndWritesAuditLog()
    {
        var service = CreateService(out _, out var auditLogger);
        var createResult = await service.CreateAsync(CreateCommand(
            IntegrationRequestType.DocumentProcessing,
            "DOCUMENT-SUBJECT-002",
            new Dictionary<string, string>
            {
                ["documentReference"] = "DOC-002",
                ["simulate"] = "transient"
            }));

        var submitResult = await service.SubmitAsync(createResult.Value!.Id);

        Assert.False(submitResult.IsSuccess);
        Assert.Equal(ServiceErrorType.TransientFailure, submitResult.ErrorType);
        Assert.Equal(IntegrationRequestStatus.RetryScheduled, submitResult.Value!.Status);
        Assert.True(submitResult.Value.LastFailureWasTransient);
        Assert.NotNull(submitResult.Value.NextRetryAvailableUtc);

        var auditLogs = await auditLogger.ListAsync(createResult.Value.Id);
        Assert.Contains(auditLogs, log => log.Action == "RetryScheduled");
    }

    [Fact]
    public async Task RetryAsync_AfterTransientOnceFailure_CompletesRequestAndRecordsRetryAttempt()
    {
        var service = CreateService(out _, out var auditLogger);
        var createResult = await service.CreateAsync(CreateCommand(
            IntegrationRequestType.VehicleValuation,
            "VALUATION-SUBJECT-002",
            new Dictionary<string, string>
            {
                ["vehicleReference"] = "VEHICLE-002",
                ["simulate"] = "transient-once"
            }));

        var submitResult = await service.SubmitAsync(createResult.Value!.Id);
        var retryResult = await service.RetryAsync(createResult.Value.Id);

        Assert.False(submitResult.IsSuccess);
        Assert.True(retryResult.IsSuccess);
        Assert.Equal(IntegrationRequestStatus.Completed, retryResult.Value!.Status);
        Assert.Single(retryResult.Value.RetryAttempts);
        Assert.True(retryResult.Value.RetryAttempts[0].Succeeded);
        Assert.Null(retryResult.Value.NextRetryAvailableUtc);

        var auditLogs = await auditLogger.ListAsync(createResult.Value.Id);
        Assert.Contains(auditLogs, log => log.Action == "RetrySucceeded");
    }

    [Fact]
    public async Task SubmitAsync_WithBusinessFailure_MarksRequestFailed()
    {
        var service = CreateService(out _, out _);
        var createResult = await service.CreateAsync(CreateCommand(
            IntegrationRequestType.SalesWorkflow,
            "SALES-SUBJECT-002",
            new Dictionary<string, string>
            {
                ["salesReference"] = "SALE-002",
                ["simulate"] = "business-error"
            }));

        var submitResult = await service.SubmitAsync(createResult.Value!.Id);

        Assert.False(submitResult.IsSuccess);
        Assert.Equal(ServiceErrorType.BusinessFailure, submitResult.ErrorType);
        Assert.Equal(IntegrationRequestStatus.Failed, submitResult.Value!.Status);
        Assert.False(submitResult.Value.LastFailureWasTransient);
    }

    private static IntegrationRequestService CreateService(
        out InMemoryIntegrationRepository repository,
        out InMemoryIntegrationAuditLogger auditLogger,
        IExternalIntegrationClient? externalIntegrationClient = null)
    {
        repository = new InMemoryIntegrationRepository();
        auditLogger = new InMemoryIntegrationAuditLogger();

        return new IntegrationRequestService(
            repository,
            externalIntegrationClient ?? new FakeExternalIntegrationClient(),
            auditLogger,
            new RetryPolicyService(),
            new DefaultValidationService());
    }

    private static CreateIntegrationRequestCommand CreateCommand(
        IntegrationRequestType requestType,
        string subjectReference,
        IReadOnlyDictionary<string, string> payload) =>
        new(requestType, subjectReference, "PUBLIC-SAMPLE-CORRELATION", payload);
}
