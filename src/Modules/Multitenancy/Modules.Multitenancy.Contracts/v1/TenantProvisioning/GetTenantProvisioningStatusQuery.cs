using GhaylShield.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record GetTenantProvisioningStatusQuery(string TenantId) : IQuery<TenantProvisioningStatusDto>;