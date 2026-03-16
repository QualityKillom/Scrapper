namespace Contracts.ShopDtos.Validations;

public class CreateShopRequestValidation : AbstractValidator<CreateShopRequest>
{
    public CreateShopRequestValidation()
    {
        RuleFor(csrv => csrv.Name)
            .NotEmpty()
            .WithMessage("Name не может быть пустым");
        RuleFor(csrv => csrv.Domain)
            .NotEmpty()
            .WithMessage("Domain не может быть пустым");
    }
}