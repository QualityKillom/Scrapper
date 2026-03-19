namespace Contracts.CategoryDtos.Validations;

public class CreateCategoryRequestValidation : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidation()
    {
        RuleFor(ccrv => ccrv.Name)
            .NotEmpty()
            .WithMessage("Name не может быть пустым")
            .MaximumLength(100).WithMessage("Name не больше 100 символов");
    }
}