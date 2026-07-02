using IntegrationPatterns.Core.Commands;
using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Services;

public interface IValidationService
{
    IntegrationValidationResult ValidateForCreate(CreateIntegrationRequestCommand command);

    IntegrationValidationResult ValidateForSubmission(IntegrationRequest request);
}

