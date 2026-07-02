using System.Text.Json.Serialization;
using IntegrationPatterns.Api;
using IntegrationPatterns.Api.Contracts;
using IntegrationPatterns.Core.Services;
using IntegrationPatterns.Infrastructure.Audit;
using IntegrationPatterns.Infrastructure.External;
using IntegrationPatterns.Infrastructure.Persistence;
using IntegrationPatterns.Infrastructure.Policies;
using IntegrationPatterns.Infrastructure.Validation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IIntegrationRepository, InMemoryIntegrationRepository>();
builder.Services.AddSingleton<IIntegrationAuditLogger, InMemoryIntegrationAuditLogger>();
builder.Services.AddSingleton<IExternalIntegrationClient, FakeExternalIntegrationClient>();
builder.Services.AddSingleton<IRetryPolicyService, RetryPolicyService>();
builder.Services.AddSingleton<IValidationService, DefaultValidationService>();
builder.Services.AddScoped<IIntegrationRequestService, IntegrationRequestService>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => Results.Ok(new
{
    name = "dotnet-rest-api-integration-patterns",
    description = "Public-safe sample REST API for external integration request workflows."
}));

app.MapPost("/api/integration-requests", async (
    CreateIntegrationRequestRequest request,
    IIntegrationRequestService service,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    var result = await service.CreateAsync(request.ToCommand(), cancellationToken);
    if (!result.IsSuccess)
    {
        return ApiResultMapper.ToErrorResult(result);
    }

    logger.LogInformation("Created integration request {IntegrationRequestId}.", result.Value!.Id);
    return Results.Created(
        $"/api/integration-requests/{result.Value.Id}",
        IntegrationRequestResponse.FromDomain(result.Value));
});

app.MapGet("/api/integration-requests/{id:guid}", async (
    Guid id,
    IIntegrationRequestService service,
    CancellationToken cancellationToken) =>
{
    var result = await service.GetByIdAsync(id, cancellationToken);
    return result.IsSuccess
        ? Results.Ok(IntegrationRequestResponse.FromDomain(result.Value!))
        : ApiResultMapper.ToErrorResult(result);
});

app.MapGet("/api/integration-requests/{id:guid}/audit-logs", async (
    Guid id,
    IIntegrationRequestService service,
    IIntegrationAuditLogger auditLogger,
    CancellationToken cancellationToken) =>
{
    var requestResult = await service.GetByIdAsync(id, cancellationToken);
    if (!requestResult.IsSuccess)
    {
        return ApiResultMapper.ToErrorResult(requestResult);
    }

    var auditLogs = await auditLogger.ListAsync(id, cancellationToken);
    return Results.Ok(auditLogs.Select(IntegrationAuditLogResponse.FromDomain));
});

app.MapGet("/api/integration-requests", async (
    IIntegrationRequestService service,
    CancellationToken cancellationToken) =>
{
    var requests = await service.ListAsync(cancellationToken);
    return Results.Ok(requests.Select(IntegrationRequestResponse.FromDomain));
});

app.MapPost("/api/integration-requests/{id:guid}/submit", async (
    Guid id,
    IIntegrationRequestService service,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    var result = await service.SubmitAsync(id, cancellationToken);
    if (!result.IsSuccess)
    {
        logger.LogWarning(
            "Submit failed for integration request {IntegrationRequestId} with {ErrorCode}.",
            id,
            result.ErrorCode);
        return ApiResultMapper.ToErrorResult(result);
    }

    logger.LogInformation("Submitted integration request {IntegrationRequestId}.", id);
    return Results.Ok(IntegrationRequestResponse.FromDomain(result.Value!));
});

app.MapPost("/api/integration-requests/{id:guid}/retry", async (
    Guid id,
    IIntegrationRequestService service,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    var result = await service.RetryAsync(id, cancellationToken);
    if (!result.IsSuccess)
    {
        logger.LogWarning(
            "Retry failed for integration request {IntegrationRequestId} with {ErrorCode}.",
            id,
            result.ErrorCode);
        return ApiResultMapper.ToErrorResult(result);
    }

    logger.LogInformation("Retry completed for integration request {IntegrationRequestId}.", id);
    return Results.Ok(IntegrationRequestResponse.FromDomain(result.Value!));
});

app.Run();
