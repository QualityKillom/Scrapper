namespace Contracts.ComponentDtos.Validations;

public class CreateComponentRequestValidation : AbstractValidator<CreateComponentRequest>
{
    public CreateComponentRequestValidation()
    {
        RuleFor(ccrv => ccrv.ShopId)
            .NotEmpty()
            .WithMessage("ShopId не может быть пустым");
        RuleFor(ccrv => ccrv.CategoryId)
            .NotEmpty()
            .WithMessage("CategoryId не может быть пустым");
        RuleFor(ccrv => ccrv.LinkTypeId)
            .NotEmpty()
            .WithMessage("ShopId не может быть пустым");
        
        RuleFor(ccrv => ccrv.Name)
            .NotEmpty()
            .WithMessage("Name не может быть пустым")
            .MaximumLength(100).WithMessage("Name не больше 100 символов");
    }
}