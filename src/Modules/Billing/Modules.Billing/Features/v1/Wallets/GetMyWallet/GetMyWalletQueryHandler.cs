using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Core.Exceptions;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Modules.Billing.Contracts.Dtos;
using GhaylShield.Modules.Billing.Contracts.v1.Wallets;
using GhaylShield.Modules.Billing.Mappings;
using GhaylShield.Modules.Billing.Services;
using Mediator;
using Microsoft.Extensions.Options;

namespace GhaylShield.Modules.Billing.Features.v1.Wallets.GetMyWallet;

public sealed class GetMyWalletQueryHandler(
    IBillingService billingService,
    IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor,
    IOptions<BillingCurrencyOptions> currencyOptions)
    : IQueryHandler<GetMyWalletQuery, WalletDto>
{
    public async ValueTask<WalletDto> Handle(GetMyWalletQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // BillingDbContext is not tenant-filtered; resolve caller's own tenant and scope strictly to it.
        var tenantId = tenantAccessor.MultiTenantContext?.TenantInfo?.Id
            ?? throw new UnauthorizedException("Tenant context is required.").Localized("Error.TenantContextRequired");

        var wallet = await billingService.GetOrCreateWalletAsync(tenantId, currencyOptions.Value.DefaultCurrency, cancellationToken).ConfigureAwait(false);
        return wallet.ToDto();
    }
}
