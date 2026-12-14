using GhaylShield.Framework.Core.Exceptions;
using GhaylShield.Modules.Organizations.Contracts;
using GhaylShield.Modules.Workflows.Contracts;
using GhaylShield.Modules.Workflows.Contracts.v1;
using Mediator;

namespace GhaylShield.Modules.Workflows.Features.v1.ListWorkflowUnits;

public sealed class ListWorkflowUnitsQueryHandler(IOrganizationParticipants organizations) : IQueryHandler<ListWorkflowUnitsQuery, IReadOnlyList<WorkflowUnitDto>>
{
    public async ValueTask<IReadOnlyList<WorkflowUnitDto>> Handle(ListWorkflowUnitsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Permission is not (WorkflowPermissions.ManageDefinitions or WorkflowPermissions.Delegate))
            throw new ForbiddenException();
        var units = await organizations.ListActiveUnitsAsync(query.Permission, cancellationToken).ConfigureAwait(false);
        return units.Select(u => new WorkflowUnitDto(u.Id, u.Name, u.ArabicName)).ToList();
    }
}
