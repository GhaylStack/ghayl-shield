using FluentValidation;
using GhaylShield.Framework.Core.Localization;
using GhaylShield.Modules.Identity.Contracts.v1.Users.ResendConfirmationEmail;
using Microsoft.Extensions.Localization;

namespace GhaylShield.Modules.Identity.Features.v1.Users.ResendConfirmationEmail;

public sealed class ResendConfirmationEmailCommandValidator : AbstractValidator<ResendConfirmationEmailCommand>
{
    public ResendConfirmationEmailCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(_ => localizer["Validation.UserIdRequired"]);
    }
}
