using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Modules.Multitenancy.Contracts.Authorization;
using GhaylShield.Modules.Multitenancy.Contracts;
using GhaylShield.Modules.Multitenancy.Contracts.v1.UpdateTenantTheme;
using Mediator;

namespace GhaylShield.Modules.Multitenancy.Features.v1.UpdateTenantTheme;

public sealed class UpdateTenantThemeCommandHandler(
    ITenantThemeService themeService,
    IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor)
    : ICommandHandler<UpdateTenantThemeCommand>
{
    public async ValueTask<Unit> Handle(UpdateTenantThemeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = tenantAccessor.MultiTenantContext?.TenantInfo?.Id
            ?? throw new InvalidOperationException("No tenant context available");

        await themeService.UpdateThemeAsync(tenantId, command.Theme, cancellationToken);

        return Unit.Value;
    }
}