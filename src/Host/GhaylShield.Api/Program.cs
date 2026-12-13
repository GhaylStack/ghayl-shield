using GhaylShield.Api;
using GhaylShield.Framework.Eventing;
using GhaylShield.Framework.Web;
using GhaylShield.Framework.Web.Modules;
using GhaylShield.Modules.Auditing;
using GhaylShield.Modules.Identity;
using GhaylShield.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using GhaylShield.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using GhaylShield.Modules.Multitenancy;
using GhaylShield.Modules.Multitenancy.Contracts.v1.GetTenantStatus;
using GhaylShield.Modules.Webhooks;
using GhaylShield.Modules.Billing;
using GhaylShield.Modules.Catalog;
using GhaylShield.Modules.Organizations;
using GhaylShield.Modules.Workflows;
using GhaylShield.Modules.Reporting;
using GhaylShield.Modules.Tickets;
using GhaylShield.Modules.Multitenancy.Features.v1.GetTenantStatus;
using System.Reflection;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
DevelopmentSettings.AddLocalOverride(builder);

// Serialize enums as string names (reads still accept names or integers). [Flags] enums (AuditTag, BodyCapture)
// opt back to numeric via their own NumericEnumConverter since comma-joined flag strings break bitwise consumers. Frontends mirror this as string unions.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

if (builder.Environment.IsProduction())
{
    static void Require(IConfiguration config, string key)
    {
        if (string.IsNullOrWhiteSpace(config[key]))
        {
            throw new InvalidOperationException($"Missing required configuration '{key}' in Production.");
        }
    }

    var config = builder.Configuration;
    Require(config, "DatabaseOptions:ConnectionString");
    Require(config, "CachingOptions:Redis");
    Require(config, "JwtOptions:SigningKey");

    // Password-reset / confirmation links are built from this; without it those flows can only 500.
    // Absolute http(s) only: on Unix, Uri.TryCreate also accepts "/path" as a file:// URI.
    if (!Uri.TryCreate(config["FrontendOptions:DefaultOrigin"], UriKind.Absolute, out Uri? defaultOrigin)
        || (defaultOrigin.Scheme != Uri.UriSchemeHttp && defaultOrigin.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "Missing required configuration 'FrontendOptions:DefaultOrigin' in Production: set it to your dashboard URL, e.g. \"https://app.example.com\".");
    }
}

builder.Services.AddMediator(o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.Assemblies = [
        typeof(GenerateTokenCommand),
        typeof(GenerateTokenCommandHandler),
        typeof(GetTenantStatusQuery),
        typeof(GetTenantStatusQueryHandler),
        typeof(GhaylShield.Modules.Auditing.Contracts.AuditEnvelope),
        typeof(GhaylShield.Modules.Auditing.Persistence.AuditDbContext),
        typeof(GhaylShield.Modules.Webhooks.Contracts.v1.CreateWebhookSubscription.CreateWebhookSubscriptionCommand),
        typeof(GhaylShield.Modules.Webhooks.WebhooksModule),
        typeof(GhaylShield.Modules.Billing.Contracts.BillingContractsMarker),
        typeof(GhaylShield.Modules.Billing.BillingModule),
        typeof(GhaylShield.Modules.Shield.Contracts.ShieldContractsMarker),
        typeof(GhaylShield.Modules.Catalog.Contracts.CatalogContractsMarker),
        typeof(GhaylShield.Modules.Organizations.Contracts.OrganizationsContractsMarker),
        typeof(GhaylShield.Modules.Workflows.Contracts.WorkflowsContractsMarker),
        typeof(GhaylShield.Modules.Reporting.Contracts.ReportingContractsMarker),
        typeof(GhaylShield.Modules.Shield.ShieldModule),
        typeof(GhaylShield.Modules.Catalog.CatalogModule),
        typeof(GhaylShield.Modules.Organizations.OrganizationsModule),
        typeof(GhaylShield.Modules.Workflows.WorkflowsModule),
        typeof(GhaylShield.Modules.Reporting.ReportingModule),
        typeof(GhaylShield.Modules.Tickets.Contracts.TicketsContractsMarker),
        typeof(GhaylShield.Modules.Tickets.TicketsModule),
        typeof(GhaylShield.Modules.Files.Contracts.v1.Commands.RequestUploadUrlCommand),
        typeof(GhaylShield.Modules.Files.FilesModule),
        typeof(GhaylShield.Modules.Chat.Contracts.v1.Commands.CreateChannelCommand),
        typeof(GhaylShield.Modules.Chat.ChatModule),
        typeof(GhaylShield.Modules.Notifications.Contracts.v1.Commands.MarkNotificationReadCommand),
        typeof(GhaylShield.Modules.Notifications.NotificationsModule)];
});

var moduleAssemblies = new Assembly[]
{
    typeof(IdentityModule).Assembly,
    typeof(MultitenancyModule).Assembly,
    typeof(AuditingModule).Assembly,
    typeof(GhaylShield.Modules.Files.FilesModule).Assembly,
    typeof(WebhooksModule).Assembly,
    typeof(BillingModule).Assembly,
    typeof(GhaylShield.Modules.Shield.ShieldModule).Assembly,
    typeof(CatalogModule).Assembly,
    typeof(OrganizationsModule).Assembly,
    typeof(WorkflowsModule).Assembly,
    typeof(ReportingModule).Assembly,
    typeof(TicketsModule).Assembly,
    typeof(GhaylShield.Modules.Chat.ChatModule).Assembly,
    typeof(GhaylShield.Modules.Notifications.NotificationsModule).Assembly,
};

builder.AddHeroPlatform(o =>
{
    o.EnableCaching = true;
    o.EnableMailing = true;
    o.EnableJobs = true;
    o.EnableQuotas = true;
    o.EnableSse = true;
    o.EnableRealtime = true;
});

// The transactional outbox is framework infrastructure with exactly one owner
// (EventingDbContext), so the host registers it once for every module (issue #1349).
builder.Services.AddEventingCore(builder.Configuration);

builder.AddModules(moduleAssemblies);

// Self-heal deployments carrying retired per-module `{module}-outbox-dispatcher` Hangfire recurring jobs
// (the outbox is now dispatched by OutboxDispatcherHostedService). No-op once the storage is clean.
builder.Services.AddHostedService<GhaylShield.Api.OrphanedOutboxRecurringJobCleanupService>();

// Demo data is provisioned by the DbMigrator's `seed-demo` verb, not the API — the API never mutates data on startup.
// See src/Host/GhaylShield.DbMigrator/README.md.

var app = builder.Build();

app.UseHeroMultiTenantDatabases();
app.UseHeroPlatform(p =>
{
    p.MapModules = true;
    p.ServeStaticFiles = true;
    p.UseQuotas = true;
    p.MapSseEndpoints = true;
    p.MapRealtime = true;
});

app.MapGet("/", () => Results.Ok(new { message = "hello world!" }))
   .WithTags("GhaylShield")
   .AllowAnonymous();
await app.RunAsync();
