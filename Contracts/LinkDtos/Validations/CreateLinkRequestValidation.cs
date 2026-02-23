namespace Contracts.LinkDtos.Validations;

public class CreateLinkRequestValidation : AbstractValidator<CreateLinkRequest>
{
    public CreateLinkRequestValidation()
    {
        RuleFor(clrv => clrv.ShopId)
            .NotEmpty()
            .WithMessage("ShopId не может быть пустым");
        RuleFor(clrv => clrv.CategoryId)
            .NotEmpty()
            .WithMessage("CategoryId не может быть пустым");
        RuleFor(clrv => clrv.LinkTypeId)
            .NotEmpty()
            .WithMessage("LinkTypeId не может быть пустым");
        RuleFor(clrv => clrv.Url)
            .NotEmpty()
            .WithMessage("Url не может быть пустым");
    }
}