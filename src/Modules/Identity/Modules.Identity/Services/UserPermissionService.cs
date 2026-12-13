using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Caching;
using GhaylShield.Framework.Core.Exceptions;
using GhaylShield.Framework.Shared.Constants;
using GhaylShield.Framework.Shared.Identity.Claims;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Modules.Identity.Caching;
using GhaylShield.Modules.Identity.Contracts.Services;
using GhaylShield.Modules.Identity.Data;
using GhaylShield.Modules.Identity.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace GhaylShield.Modules.Identity.Services;

internal sealed class UserPermissionService(
    HybridCache cache,
    IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor,
    IHttpContextAccessor httpContextAccessor,
    IServiceScopeFactory scopeFactory) : IUserPermissionService
{
    // Hoisted to avoid per-call allocations. Small payload (< 4 KB after base64), so compression
    // CPU beats the marginal network savings — disable it for this hot path.
    private static readonly HybridCacheEntryOptions EntryOptions = new()
    {
        Expiration = TimeSpan.FromHours(1),
        LocalCacheExpiration = TimeSpan.FromMinutes(2),
        Flags = HybridCacheEntryFlags.DisableCompression,
    };

    private static readonly string[] Tags = [CacheKeys.Tags.Permissions];

    public async Task<List<string>?> GetPermissionsAsync(string userId, CancellationToken cancellationToken)
    {
        var set = await GetOrLoadAsync(userId, cancellationToken).ConfigureAwait(false);

        // Copy to a new List<string> to preserve the public contract; ~50 ns is negligible vs the
        // JSON deserialization we'd otherwise pay per L1 hit without the [ImmutableObject] optimization.
        return [.. set.Values];
    }

    public async Task<bool> HasPermissionAsync(string userId, string permission, CancellationToken cancellationToken = default)
    {
        // Fast path: use the cached PermissionSet directly to avoid materializing a List<string>
        // just to check a single permission. Shares the cache entry with GetPermissionsAsync.
        var set = await GetOrLoadAsync(userId, cancellationToken).ConfigureAwait(false);
        return set.Contains(permission);
    }

    private string ResolvedTenantId => tenantAccessor.MultiTenantContext.TenantInfo?.Id
        ?? throw new UnauthorizedException();

    private static string Key(string tenantId, string userId) =>
        CacheKeys.UserPermissions($"{tenantId.Length}:{tenantId}:{userId}");

    // Mutations target the resolved tenant even when the operator belongs to root.
    public Task InvalidatePermissionCacheAsync(string userId, CancellationToken cancellationToken)
        => cache.RemoveAsync(Key(ResolvedTenantId, userId), cancellationToken).AsTask();

    private ValueTask<PermissionSet> GetOrLoadAsync(string userId, CancellationToken cancellationToken)
    {
        // A root operator may target another tenant by header. Authorize the caller under
        // their claim tenant, but keep lookups for other users in the resolved tenant.
        var caller = httpContextAccessor.HttpContext?.User;
        var tenantId = caller?.Identity?.IsAuthenticated == true &&
            string.Equals(caller.GetUserId(), userId, StringComparison.Ordinal) &&
            caller.GetTenant() is { Length: > 0 } claimTenant ? claimTenant : ResolvedTenantId;
        return cache.GetOrCreateAsync(
            Key(tenantId, userId),
            new FactoryState(tenantId, scopeFactory, userId),
            LoadPermissionsAsync,
            options: EntryOptions,
            tags: Tags,
            cancellationToken: cancellationToken);
    }

    private static async ValueTask<PermissionSet> LoadPermissionsAsync(FactoryState s, CancellationToken ct)
    {
        // HybridCache may complete a shared fill after the initiating request is disposed.
        await using var scope = s.ScopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var homeTenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>()
            .GetAsync(s.HomeTenantId).ConfigureAwait(false)
            ?? throw new UnauthorizedException();
        var setter = services.GetRequiredService<IMultiTenantContextSetter>();
        var previous = services.GetRequiredService<IMultiTenantContextAccessor<AppTenantInfo>>().MultiTenantContext;
        try
        {
            setter.MultiTenantContext = new MultiTenantContext<AppTenantInfo>(homeTenant);
            return await LoadInCurrentTenantAsync(
                services.GetRequiredService<UserManager<GhaylUser>>(),
                services.GetRequiredService<RoleManager<GhaylRole>>(),
                services.GetRequiredService<IdentityDbContext>(),
                s.UserId,
                ct).ConfigureAwait(false);
        }
        finally
        {
            setter.MultiTenantContext = previous;
        }
    }

    private static async Task<PermissionSet> LoadInCurrentTenantAsync(
        UserManager<GhaylUser> userManager,
        RoleManager<GhaylRole> roleManager,
        IdentityDbContext db,
        string userId,
        CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(userId).ConfigureAwait(false);
        _ = user ?? throw new UnauthorizedException();

        var userRoles = await userManager.GetRolesAsync(user).ConfigureAwait(false);

        var directRoleIds = await roleManager.Roles
            .Where(r => userRoles.Contains(r.Name!))
            .Select(r => r.Id)
            .ToListAsync(ct).ConfigureAwait(false);

        // Group-derived roles confer permissions too — the JWT already unions them
        // (IdentityService.AddRoleClaimsAsync) and every group mutation invalidates this
        // cache entry, so the effective set must include roles reachable via UserGroups.
        var groupRoleIds = await db.GroupRoles
            .Where(gr => db.UserGroups
                .Where(ug => ug.UserId == userId)
                .Select(ug => ug.GroupId)
                .Contains(gr.GroupId))
            .Select(gr => gr.RoleId)
            .Distinct()
            .ToListAsync(ct).ConfigureAwait(false);

        var roleIds = directRoleIds.Union(groupRoleIds, StringComparer.Ordinal).ToList();

        if (roleIds.Count == 0)
        {
            return PermissionSet.Empty;
        }

        // Single query across all role IDs — cheaper than the old N+1 loop.
        var perms = await db.RoleClaims
            .Where(rc => roleIds.Contains(rc.RoleId) && rc.ClaimType == ClaimConstants.Permission)
            .Select(rc => rc.ClaimValue!)
            .Distinct()
            .ToListAsync(ct).ConfigureAwait(false);

        return perms.Count == 0
            ? PermissionSet.Empty
            : new PermissionSet([.. perms]);
    }

    // Struct state flows through HybridCache's TState parameter — avoids closure allocation.
    private readonly record struct FactoryState(
        string HomeTenantId,
        IServiceScopeFactory ScopeFactory,
        string UserId);
}
