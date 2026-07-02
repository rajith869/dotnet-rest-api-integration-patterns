# Retry and Error Handling

This sample separates retryable failures from non-retryable failures.

## Retryable Failures

Transient failures represent temporary external conditions, such as simulated service unavailability. They are returned by the fake client when the request payload contains:

```json
{
  "simulate": "transient"
}
```

or:

```json
{
  "simulate": "transient-once"
}
```

`transient-once` fails during submit and succeeds during retry, which is useful for demos and tests.

## Non-Retryable Failures

Business failures represent a request the external system understands but rejects for a business-rule reason. They are returned when the request payload contains:

```json
{
  "simulate": "business-error"
}
```

Business failures mark the request as `Failed` and are not eligible for retry.

## HTTP Error Mapping

| Condition | HTTP status | Notes |
| --- | --- | --- |
| Missing request | `404` | Request id was not found. |
| Validation failure | `400` | Payload or state is invalid. |
| Invalid state | `409` | Request cannot perform the requested action. |
| Transient external failure | `503` | Request is usually retryable. |
| Business external failure | `422` | Request failed for a non-retryable business reason. |

## Retry Policy

`IRetryPolicyService` exposes the maximum retry count and delay calculation. The sample implementation allows three retry attempts and uses short example delays.

When a transient failure occurs, the request is marked `RetryScheduled` and receives `nextRetryAvailableUtc`. This makes retry timing visible without adding a background scheduler or queue.

The retry endpoint is intentionally explicit:

```http
POST /api/integration-requests/{id}/retry
```

If the request is not retryable, the API returns `409 Conflict`. If the retry succeeds, the request becomes `Completed`. If repeated transient failures reach the retry limit, the request becomes `Failed`.
