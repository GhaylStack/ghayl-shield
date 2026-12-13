using Asp.Versioning;
using GhaylShield.Framework.Persistence;
using GhaylShield.Framework.Shared.Constants;
using GhaylShield.Framework.Web.Modules;
using GhaylShield.Modules.Files.Contracts;
using GhaylShield.Modules.Organizations.Contracts;
using GhaylShield.Modules.Workflows.Contracts;
using GhaylShield.Modules.Workflows.Data;
using GhaylShield.Modules.Workflows.Features;
using GhaylShield.Modules.Workflows.Features.v1.SaveWorkflowVersion;
using GhaylShield.Modules.Workflows.Features.v1.ActivateWorkflowVersion;
using GhaylShield.Modules.Workflows.Features.v1.CreateWorkflowRequest;
using GhaylShield.Modules.Workflows.Features.v1.ActOnWorkflow;
using GhaylShield.Modules.Workflows.Features.v1.GrantWorkflowDelegation;
using GhaylShield.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;
using GhaylShield.Modules.Workflows.Features.v1.AttachWorkflowFile;
using GhaylShield.Modules.Workflows.Features.v1.ListWorkflowDefinitions;
using GhaylShield.Modules.Workflows.Features.v1.ListMyWorkflowRequests;
using GhaylShield.Modules.Workflows.Features.v1.ListWorkflowUnits;
using GhaylShield.Modules.Workflows.Features.v1.ListWorkflowTasks;
using GhaylShield.Modules.Workflows.Features.v1.GetWorkflowRequest;
using GhaylShield.Modules.Workflows.Features.v1.ListWorkflowDelegations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylShield.Modules.Workflows.WorkflowsModule), 910)]

namespace GhaylShield.Modules.Workflows;

public sealed class WorkflowsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(WorkflowPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, WorkflowScopePermissions>();
        builder.Services.AddScoped<IFileAccessPolicy, WorkflowFilePolicy>();
        builder.Services.AddHeroDbContext<WorkflowsDbContext>();
        builder.Services.AddScoped<IDbInitializer, WorkflowsDbInitializer>();
        builder.Services.AddScoped<WorkflowAccess>();
        builder.Services.AddScoped<WorkflowWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<WorkflowsDbContext>("db:workflows");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/workflows")
            .WithTags("Workflows").WithApiVersionSet(versions).RequireAuthorization();
        group.MapCreateWorkflowVersionEndpoint();
        group.MapSetActiveWorkflowVersionEndpoint();
        group.MapCreateWorkflowRequestEndpoint();
        group.MapSetWorkflowDecisionEndpoint();
        group.MapCreateWorkflowDelegationEndpoint();
        group.MapDeleteWorkflowDelegationEndpoint();
        group.MapAddWorkflowFileEndpoint();
        group.MapListWorkflowDefinitionsEndpoint();
        group.MapListMyWorkflowRequestsEndpoint();
        group.MapListWorkflowTasksEndpoint();
        group.MapListWorkflowUnitsEndpoint();
        group.MapGetWorkflowRequestEndpoint();
        group.MapListWorkflowDelegationsEndpoint();
    }
}

internal sealed class WorkflowScopePermissions : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = WorkflowPermissions.All.Select(p => p.Name).ToArray();
}
