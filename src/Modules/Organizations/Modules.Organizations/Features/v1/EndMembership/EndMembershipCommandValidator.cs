using FluentValidation;
using GhaylShield.Modules.Organizations.Contracts.v1;
using GhaylShield.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylShield.Modules.Organizations.Features.v1.EndMembership;

public sealed class EndMembershipCommandValidator : AbstractValidator<EndMembershipCommand>
{
    public EndMembershipCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
        RuleFor(x => x.RecordId).NotEmpty().WithName(localizer["Organizations.Field.RecordId"]);
    }
}
