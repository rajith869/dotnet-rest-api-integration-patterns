# dotnet-rest-api-integration-patterns

Public-safe portfolio project for a Senior .NET Backend Engineer. The repository demonstrates REST API development and external integration patterns using .NET, C#, clean service boundaries, validation, retry handling, logging, audit tracking, and SQL Server-style persistence boundaries.

The domain is intentionally generic: external integration workflow examples for document, valuation, and sales-style backend operations. No real company, client, vendor, product, endpoint, credential, deployment target, or business-sensitive workflow is included.

## Reviewer Highlights

- Start with `IntegrationRequestService` to see the API-to-service-to-infrastructure workflow.
- Look at `IExternalIntegrationClient` and `FakeExternalIntegrationClient` for the external integration boundary.
- Review `RetryPolicyService`, `RetryAttempt`, and `NextRetryAvailableUtc` for retry behavior.
- Review `IIntegrationAuditLogger` and the audit-log endpoint for operational traceability.
- Run `dotnet test` to see the success, validation, transient failure, retry, business failure, and audit paths.

## Why External Integration Patterns Matter

Enterprise backend services often coordinate requests across systems that can be slow, temporarily unavailable, or strict about business validation. Good integration code separates API contracts from domain workflows, hides external clients behind interfaces, records what happened, and makes failures clear enough for support teams to diagnose.

This sample keeps those concerns visible without using production-specific details.

## What This Demonstrates

- REST API design.
- External service integration abstraction.
- Retry handling.
- Validation.
- Status tracking.
- Audit logging.
- Production-minded backend reliability patterns.
- Public-safe simulation of enterprise integration work.

## Repository Structure

```text
src/
  IntegrationPatterns.Api/             Minimal REST API endpoints and HTTP response mapping
  IntegrationPatterns.Core/            Domain models, service contracts, and workflow orchestration
  IntegrationPatterns.Infrastructure/  In-memory persistence, fake external client, validation, audit logging, retry policy
tests/
  IntegrationPatterns.Tests/           Unit tests for success and failure paths
docs/
  architecture.md
  integration-flow.md
  retry-and-error-handling.md
  public-safety-notes.md
```

## API Endpoint Overview

| Method | Route | Purpose |
| --- | --- | --- |
| `POST` | `/api/integration-requests` | Create a generic integration request. |
| `GET` | `/api/integration-requests/{id}` | Retrieve one request by id. |
| `GET` | `/api/integration-requests` | List requests. |
| `POST` | `/api/integration-requests/{id}/submit` | Submit the request to the fake external integration client. |
| `POST` | `/api/integration-requests/{id}/retry` | Retry a request after a transient external failure. |
| `GET` | `/api/integration-requests/{id}/audit-logs` | Read audit events for one request. |

## Integration Types

- `DocumentProcessing`
- `VehicleValuation`
- `SalesWorkflow`

These are generic public-safe examples only.

## Request Lifecycle

1. A client creates an integration request.
2. The application validates the request type, subject reference, and payload.
3. The request is stored through `IIntegrationRepository`.
4. The request is submitted through `IExternalIntegrationClient`.
5. A successful response marks the request as `Completed`.
6. A transient failure marks the request as `RetryScheduled`.
7. A business failure marks the request as `Failed`.
8. Audit logs are written for key workflow transitions.

## Retry and Error Handling

Transient failures are simulated with payload value `"simulate": "transient"` or `"simulate": "transient-once"`. The retry policy allows up to three retry attempts, records each retry as a `RetryAttempt`, and sets `nextRetryAvailableUtc` on retryable responses.

Business failures are simulated with `"simulate": "business-error"` and are treated as non-retryable validation or business-rule style failures.

HTTP responses use problem details for not found, validation, conflict, transient, and business failure paths.

## Audit Logging

`IIntegrationAuditLogger` records workflow events such as creation, submission, retry scheduling, retry success, business failure, validation failure, and retry limit reached. The sample implementation stores audit logs in memory so the behavior stays simple and public-safe.

## Sample Requests and Responses

Create a document processing request:

```http
POST /api/integration-requests
Content-Type: application/json

{
  "type": "DocumentProcessing",
  "subjectReference": "DOCUMENT-SUBJECT-001",
  "correlationId": "PUBLIC-SAMPLE-CORRELATION",
  "payload": {
    "documentReference": "DOC-001"
  }
}
```

Successful create response:

```json
{
  "id": "11111111-1111-1111-1111-111111111111",
  "type": "DocumentProcessing",
  "status": "Created",
  "subjectReference": "DOCUMENT-SUBJECT-001",
  "correlationId": "PUBLIC-SAMPLE-CORRELATION",
  "payload": {
    "documentReference": "DOC-001"
  },
  "externalReference": null,
  "lastErrorCode": null,
  "lastErrorMessage": null,
  "createdUtc": "2026-01-01T10:00:00+00:00",
  "updatedUtc": "2026-01-01T10:00:00+00:00",
  "submittedUtc": null,
  "completedUtc": null,
  "nextRetryAvailableUtc": null,
  "retryAttempts": []
}
```

Submit a request:

```http
POST /api/integration-requests/11111111-1111-1111-1111-111111111111/submit
```

Simulate a transient failure:

```json
{
  "type": "VehicleValuation",
  "subjectReference": "VALUATION-SUBJECT-001",
  "payload": {
    "vehicleReference": "VEHICLE-001",
    "simulate": "transient-once"
  }
}
```

Example transient failure problem response:

```json
{
  "title": "Transient integration failure",
  "status": 503,
  "detail": "The simulated external service is temporarily unavailable.",
  "errorCode": "TRANSIENT_EXTERNAL_SERVICE_UNAVAILABLE",
  "requestId": "11111111-1111-1111-1111-111111111111",
  "requestStatus": "RetryScheduled",
  "retryable": true,
  "nextRetryAvailableUtc": "2026-01-01T10:00:05+00:00"
}
```

Retry the request:

```http
POST /api/integration-requests/11111111-1111-1111-1111-111111111111/retry
```

Read audit logs for the request:

```http
GET /api/integration-requests/11111111-1111-1111-1111-111111111111/audit-logs
```

Example audit response:

```json
[
  {
    "id": "22222222-2222-2222-2222-222222222222",
    "integrationRequestId": "11111111-1111-1111-1111-111111111111",
    "action": "Created",
    "message": "Integration request was created.",
    "occurredUtc": "2026-01-01T10:00:00+00:00",
    "detailCode": null
  }
]
```

Example validation failure response:

```json
{
  "title": "Integration request validation failed",
  "status": 400,
  "detail": "The integration request did not pass validation.",
  "errors": {
    "payload.vehicleReference": [
      "Payload must include 'vehicleReference'."
    ]
  },
  "errorCode": "VALIDATION_FAILED"
}
```

## Public-Safety Note

This repository is intentionally synthetic. Names, references, request payloads, response examples, and external integration behavior are generic public-safe samples. The project should not be represented as production code from an employer.

## What This Intentionally Does Not Cover

- This project does not include real production integrations.
- This project does not include confidential business logic.
- This project does not include real external vendor names or endpoints.
- This project does not include Docker, Kubernetes, Kafka, Redis, Microservices, or Azure DevOps.
- This project is a simplified public-safe portfolio sample.

## How This Maps to Enterprise Backend Work

This sample mirrors common backend engineering responsibilities: designing REST endpoints, validating inputs, separating service boundaries, encapsulating external systems behind interfaces, tracking status, handling retryable and non-retryable failures, writing audit events, and making operational outcomes visible to support teams.

The implementation is deliberately small, but the boundaries mirror patterns commonly used with durable SQL Server persistence, structured logging, and real external clients.

## Build and Test

```powershell
dotnet restore
dotnet build
dotnet test
```

Run the API:

```powershell
dotnet run --project src/IntegrationPatterns.Api
```
