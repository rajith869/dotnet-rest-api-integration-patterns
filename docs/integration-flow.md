# Integration Flow

## Create

`POST /api/integration-requests` accepts a generic request type, subject reference, optional correlation id, and payload.

Validation checks:

- Request type is supported.
- Subject reference is present.
- Payload is present.
- Required payload key exists for the selected type.

Required payload keys:

| Type | Required payload key |
| --- | --- |
| `DocumentProcessing` | `documentReference` |
| `VehicleValuation` | `vehicleReference` |
| `SalesWorkflow` | `salesReference` |

## Submit

`POST /api/integration-requests/{id}/submit` loads the request, checks its state, validates it for submission, marks it as submitted, and calls `IExternalIntegrationClient`.

Possible outcomes:

- Success: request becomes `Completed`.
- Transient failure: request becomes `RetryScheduled` and receives a `nextRetryAvailableUtc` value.
- Business failure: request becomes `Failed`.

## Retry

`POST /api/integration-requests/{id}/retry` is allowed only when the request is `RetryScheduled`, the last failure was transient, and the retry limit has not been reached.

Each retry creates a `RetryAttempt`. A successful retry marks the request `Completed`. A repeated transient failure keeps the request retryable until the retry limit is reached.

Retry timing is represented on the request as `nextRetryAvailableUtc`. The sample does not schedule background jobs; it keeps retry orchestration explicit through the retry endpoint.

## Audit Events

The workflow writes audit events for important transitions:

- `Created`
- `Submitted`
- `Completed`
- `RetryScheduled`
- `RetryScheduledAgain`
- `RetrySucceeded`
- `BusinessFailure`
- `ValidationFailed`
- `RetryLimitReached`

Audit events can be read through `GET /api/integration-requests/{id}/audit-logs`.
