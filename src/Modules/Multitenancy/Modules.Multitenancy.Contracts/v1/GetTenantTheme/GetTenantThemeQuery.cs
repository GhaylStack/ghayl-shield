using GhaylShield.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Multitenancy.Contracts.v1.GetTenantTheme;

public sealed record GetTenantThemeQuery : IQuery<TenantThemeDto>;