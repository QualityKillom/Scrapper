namespace Contracts.LinkTypeDtos.Validations;

public class CreateLinkTypeRequestValidation : AbstractValidator<CreateLinkTypeRequest>
{
    public CreateLinkTypeRequestValidation()
    {
        RuleFor(cltrv => cltrv.Type)
            .NotEmpty()
            .WithMessage("Type не может быть пустым")
            .MaximumLength(100).WithMessage("Type не больше 100 символов");
    }
}