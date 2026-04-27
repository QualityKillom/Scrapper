namespace Contracts.SettingDtos.Validations;

public class CreateSettingRequestValidation : AbstractValidator<CreateSettingRequest>
{
    public CreateSettingRequestValidation()
    {
        RuleFor(csrv => csrv.Pattern)
            .NotEmpty()
            .WithMessage("Pattern не может быть пустым");
    }
}