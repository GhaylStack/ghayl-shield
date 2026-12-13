using GhaylShield.Modules.Organizations.Contracts;
using Asp.Versioning;
using GhaylShield.Framework.Persistence;
using GhaylShield.Framework.Shared.Constants;
using GhaylShield.Framework.Shared.Identity.Authorization;
using GhaylShield.Framework.Web.Modules;
using GhaylShield.Modules.Shield.Contracts.Authorization;
using GhaylShield.Modules.Shield.Data;
using GhaylShield.Modules.Shield.Features.v1;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Shield.Tests")]
[assembly: GhaylModule(typeof(GhaylShield.Modules.Shield.ShieldModule), 1800)]

namespace GhaylShield.Modules.Shield;

public sealed class ShieldModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(ShieldPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, ShieldScope>();
        builder.Services.AddHeroDbContext<ShieldDbContext>();
        builder.Services.AddScoped<IDbInitializer, ShieldDbInitializer>();
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No module-specific middleware.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/shield")
            .WithTags("Shield")
            .WithApiVersionSet(versions)
            .RequireAuthorization();

        group.MapGet("/records", RecordsEndpoint.ListAsync).WithName("ListShieldRecords")
            .RequirePermission(ShieldPermissions.View);
        group.MapPost("/records", RecordsEndpoint.SaveAsync).WithName("SaveShieldRecord")
            .RequirePermission(ShieldPermissions.Manage);
    }
}

internal sealed class ShieldScope : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = [ShieldPermissions.View, ShieldPermissions.Manage];
}
