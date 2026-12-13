using GhaylShield.Framework.Web.Idempotency;
using GhaylShield.Framework.Shared.Identity.Authorization;
using GhaylShield.Modules.Workflows.Contracts;
using GhaylShield.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylShield.Modules.Workflows.Features.v1.GrantWorkflowDelegation;

public static class CreateWorkflowDelegationEndpoint
{
    internal static RouteHandlerBuilder MapCreateWorkflowDelegationEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/delegations", async (GrantWorkflowDelegationCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("CreateWorkflowDelegation").RequirePermission(WorkflowPermissions.Delegate)
            .WithIdempotency();
}
