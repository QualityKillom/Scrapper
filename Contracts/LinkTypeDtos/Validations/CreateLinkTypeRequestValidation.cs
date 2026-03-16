namespace Contracts.LinkTypeDtos.Validations;

public class CreateLinkTypeRequestValidation : AbstractValidator<CreateLinkRequest>
{
    public CreateLinkTypeRequestValidation()
    {
             RuleFor(cltrv => cltrv.ShopId)
                 .NotEmpty()
                 .WithMessage("ShopId не может быть пустым");
             RuleFor(cltrv => cltrv.CategoryId)
                 .NotEmpty()
                 .WithMessage("CategoryId не может быть пустым");
             RuleFor(cltrv => cltrv.LinkTypeId)
                 .NotEmpty()
                 .WithMessage("LinkTypeId не может быть пустым");
             RuleFor(cltrv => cltrv.Url)
                 .NotEmpty()
                 .WithMessage("Url не может быть пустым");
    }
}