using GhaylShield.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record RetryTenantProvisioningCommand(string TenantId) : ICommand<TenantProvisioningStatusDto>;