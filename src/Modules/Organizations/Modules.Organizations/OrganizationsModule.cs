using GhaylShield.Modules.Reporting.Contracts;
using GhaylShield.Modules.Organizations.Reporting;
using GhaylShield.Modules.Organizations.Features.v1.RevokeScopeGrant;
using GhaylShield.Modules.Organizations.Features.v1.AddScopeGrant;
using GhaylShield.Modules.Organizations.Features.v1.EndMembership;
using GhaylShield.Modules.Organizations.Features.v1.AddMembership;
using GhaylShield.Modules.Organizations.Features.v1.SetUnitActivity;
using GhaylShield.Modules.Organizations.Features.v1.MoveUnit;
using GhaylShield.Modules.Organizations.Features.v1.UpdateUnit;
using GhaylShield.Modules.Organizations.Features.v1.CreateUnit;
using GhaylShield.Modules.Organizations.Features.v1.SaveUnitType;
using GhaylShield.Modules.Organizations.Features.v1.GetUnitHistory;
using GhaylShield.Modules.Organizations.Features.v1.GetScopeGrants;
using GhaylShield.Modules.Organizations.Features.v1.GetMemberships;
using GhaylShield.Modules.Organizations.Features.v1.GetUnit;
using GhaylShield.Modules.Organizations.Features.v1.GetUnitTree;
using GhaylShield.Modules.Organizations.Features.v1.SearchUnits;
using GhaylShield.Modules.Organizations.Features.v1.ListUnitTypes;
using GhaylShield.Modules.Organizations.Features.v1.GetOrganizationCapabilities;
using Asp.Versioning;
using GhaylShield.Framework.Persistence;
using GhaylShield.Framework.Shared.Constants;
using GhaylShield.Framework.Web.Modules;
using GhaylShield.Modules.Organizations.Authorization;
using GhaylShield.Modules.Organizations.Contracts;
using GhaylShield.Modules.Organizations.Contracts.Authorization;
using GhaylShield.Modules.Organizations.Data;
using GhaylShield.Modules.Organizations.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylShield.Modules.Organizations.OrganizationsModule), 900)]

namespace GhaylShield.Modules.Organizations;

public sealed class OrganizationsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDirectoryScope, DirectoryScope>();
        PermissionConstants.Register(OrganizationsPermissions.All);
        builder.Services.AddHeroDbContext<OrganizationsDbContext>();
        builder.Services.AddScoped<IDbInitializer, OrganizationsDbInitializer>();
        builder.Services.AddScoped<OrganizationAccess>();
        builder.Services.AddScoped<IOrganizationAccess>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationDuty>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationParticipants>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<OrganizationWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrganizationsDbContext>("db:organizations");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versionSet = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/organizations")
            .WithTags("Organizations").WithApiVersionSet(versionSet).RequireAuthorization();

        group.MapGetOrganizationCapabilitiesEndpoint();
        group.MapListUnitTypesEndpoint();
        group.MapSearchUnitsEndpoint();
        group.MapGetUnitTreeEndpoint();
        group.MapGetUnitEndpoint();
        group.MapGetMembershipsEndpoint();
        group.MapGetScopeGrantsEndpoint();
        group.MapGetUnitHistoryEndpoint();
        group.MapSetUnitTypeEndpoint();
        group.MapCreateUnitEndpoint();
        group.MapUpdateUnitEndpoint();
        group.MapSetUnitParentEndpoint();
        group.MapSetUnitActivityEndpoint();
        group.MapAddMembershipEndpoint();
        group.MapEndMembershipEndpoint();
        group.MapAddScopeGrantEndpoint();
        group.MapRevokeScopeGrantEndpoint();
    }
}
