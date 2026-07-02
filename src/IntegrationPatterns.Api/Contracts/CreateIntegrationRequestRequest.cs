using IntegrationPatterns.Core.Commands;
using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Api.Contracts;

public sealed record CreateIntegrationRequestRequest(
    IntegrationRequestType? Type,
    string? SubjectReference,
    string? CorrelationId,
    Dictionary<string, string>? Payload)
{
    public CreateIntegrationRequestCommand ToCommand() =>
        new(Type, SubjectReference, CorrelationId, Payload);
}

