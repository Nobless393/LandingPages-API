using FluentValidation;
using LandingPages.Application.Feature.Products;

namespace LandingPages.Application.Validators
{
    internal sealed class AddProductCommandValidator : AbstractValidator<AddProductCommand>
    {
        public AddProductCommandValidator()
            => RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(150);
    }
}
