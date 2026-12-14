using FluentValidation;
using GhaylShield.Modules.Catalog.Contracts.v1.Products;
using GhaylShield.Modules.Catalog.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylShield.Modules.Catalog.Features.v1.Products.AdjustProductStock;

public sealed class AdjustProductStockCommandValidator : AbstractValidator<AdjustProductStockCommand>
{
    public AdjustProductStockCommandValidator(IStringLocalizer<CatalogResources> localizer)
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Delta).NotEqual(0).WithMessage(_ => localizer["Validation.DeltaNonZero"]);
    }
}
