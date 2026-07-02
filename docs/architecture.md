# Architecture

This project uses three application layers and one test project.

## API Layer

`IntegrationPatterns.Api` exposes minimal REST endpoints and maps service outcomes to HTTP responses. The API owns request/response contracts and JSON formatting. It does not know how persistence, external calls, validation, or retry policy are implemented.

The audit-log read endpoint is intentionally small. It makes audit behavior visible to reviewers while still keeping the repository free of real operational data and deployment infrastructure.

## Core Layer

`IntegrationPatterns.Core` contains domain models, service interfaces, and the workflow service.

Important domain models:

- `IntegrationRequest`
- `IntegrationRequestStatus`
- `IntegrationRequestType`
- `ExternalServiceResponse`
- `IntegrationAuditLog`
- `RetryAttempt`

Important service contracts:

- `IIntegrationRequestService`
- `IExternalIntegrationClient`
- `IIntegrationRepository`
- `IIntegrationAuditLogger`
- `IRetryPolicyService`
- `IValidationService`

`IntegrationRequestService` coordinates validation, persistence, external submission, retry decisions, status updates, and audit logging.

## Infrastructure Layer

`IntegrationPatterns.Infrastructure` provides public-safe sample implementations:

- `InMemoryIntegrationRepository` models a persistence boundary similar to what would later be backed by SQL Server tables.
- `FakeExternalIntegrationClient` simulates success, transient failures, and business failures.
- `InMemoryIntegrationAuditLogger` records audit events.
- `RetryPolicyService` centralizes retry limits and retry delay decisions.
- `DefaultValidationService` validates request type, subject reference, required payload fields, and simulation values.

## Persistence Boundary

The repository is intentionally in-memory so the sample builds without infrastructure. The boundary is shaped so a durable implementation could map to SQL Server-style tables such as:

- `IntegrationRequests`
- `IntegrationAuditLogs`
- `RetryAttempts`

No real database server, connection string, schema, or deployment target is included.

## Technology Scope

The sample uses only .NET, C#, ASP.NET Core minimal APIs, and xUnit. It intentionally avoids unrelated infrastructure so the portfolio signal stays focused on REST APIs, external integration boundaries, validation, retry/error handling, status tracking, audit logging, and maintainable service code.
