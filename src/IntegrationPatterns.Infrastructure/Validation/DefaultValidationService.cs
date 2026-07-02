using IntegrationPatterns.Core.Commands;
using IntegrationPatterns.Core.Domain;
using IntegrationPatterns.Core.Services;

namespace IntegrationPatterns.Infrastructure.Validation;

public sealed class DefaultValidationService : IValidationService
{
    private static readonly HashSet<string> SupportedSimulationValues =
    [
        "success",
        "transient",
        "transient-once",
        "business-error"
    ];

    public IntegrationValidationResult ValidateForCreate(CreateIntegrationRequestCommand command)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (command.Type is null)
        {
            AddError(errors, "type", "Type is required.");
        }
        else if (!Enum.IsDefined(typeof(IntegrationRequestType), command.Type.Value))
        {
            AddError(errors, "type", "Type must be a supported integration request type.");
        }

        if (string.IsNullOrWhiteSpace(command.SubjectReference))
        {
            AddError(errors, "subjectReference", "Subject reference is required.");
        }
        else if (command.SubjectReference.Length > 128)
        {
            AddError(errors, "subjectReference", "Subject reference must be 128 characters or fewer.");
        }

        if (command.Payload is null || command.Payload.Count == 0)
        {
            AddError(errors, "payload", "Payload is required.");
        }
        else
        {
            ValidatePayload(command.Type, command.Payload, errors);
        }

        return BuildResult(errors);
    }

    public IntegrationValidationResult ValidateForSubmission(IntegrationRequest request)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (request.Status == IntegrationRequestStatus.Completed)
        {
            AddError(errors, "status", "Completed requests cannot be submitted again.");
        }

        if (request.Status == IntegrationRequestStatus.Failed)
        {
            AddError(errors, "status", "Failed requests cannot be submitted again.");
        }

        ValidatePayload(request.Type, request.Payload, errors);

        return BuildResult(errors);
    }

    private static void ValidatePayload(
        IntegrationRequestType? requestType,
        IReadOnlyDictionary<string, string> payload,
        Dictionary<string, List<string>> errors)
    {
        if (requestType is not null)
        {
            var requiredKey = GetRequiredPayloadKey(requestType.Value);
            if (!HasPayloadValue(payload, requiredKey))
            {
                AddError(errors, $"payload.{requiredKey}", $"Payload must include '{requiredKey}'.");
            }
        }

        var simulateValue = TryGetPayloadValue(payload, "simulate");
        if (!string.IsNullOrWhiteSpace(simulateValue) &&
            !SupportedSimulationValues.Contains(simulateValue.Trim().ToLowerInvariant()))
        {
            AddError(
                errors,
                "payload.simulate",
                "Simulation value must be success, transient, transient-once, or business-error.");
        }
    }

    private static string GetRequiredPayloadKey(IntegrationRequestType requestType) =>
        requestType switch
        {
            IntegrationRequestType.DocumentProcessing => "documentReference",
            IntegrationRequestType.VehicleValuation => "vehicleReference",
            IntegrationRequestType.SalesWorkflow => "salesReference",
            _ => "reference"
        };

    private static bool HasPayloadValue(IReadOnlyDictionary<string, string> payload, string key)
    {
        var value = TryGetPayloadValue(payload, key);
        return !string.IsNullOrWhiteSpace(value);
    }

    private static string? TryGetPayloadValue(IReadOnlyDictionary<string, string> payload, string key)
    {
        foreach (var item in payload)
        {
            if (string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return item.Value;
            }
        }

        return null;
    }

    private static void AddError(
        Dictionary<string, List<string>> errors,
        string key,
        string message)
    {
        if (!errors.TryGetValue(key, out var messages))
        {
            messages = [];
            errors[key] = messages;
        }

        messages.Add(message);
    }

    private static IntegrationValidationResult BuildResult(Dictionary<string, List<string>> errors)
    {
        if (errors.Count == 0)
        {
            return IntegrationValidationResult.Success();
        }

        var normalized = errors.ToDictionary(
            item => item.Key,
            item => item.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);

        return IntegrationValidationResult.Failure(normalized);
    }
}

