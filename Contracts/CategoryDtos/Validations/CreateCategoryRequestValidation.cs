namespace Contracts.CategoryDtos.Validations;

public class CreateCategoryRequestValidation : AbstractValidator<CreateShopRequest>
{
    public CreateCategoryRequestValidation()
    {
        RuleFor(ccrv => ccrv.Name)
            .NotEmpty()
            .WithMessage("Name не может быть пустым")
            .MaximumLength(100).WithMessage("Name не больше 100 символов");

        RuleFor(ccrv => ccrv.Domain)
            .NotEmpty().WithMessage("Domain не может быть пустым")
            .Must(d => Uri.TryCreate(d, UriKind.Absolute, out _))
            .WithMessage("Невалидный URL");
    }
}