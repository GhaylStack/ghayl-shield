using GhaylShield.Modules.Identity.Contracts.Services;
using GhaylShield.Modules.Organizations.Contracts;
using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Core.Context;
using GhaylShield.Framework.Shared.Constants;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Modules.Shield.Contracts.v1;
using GhaylShield.Modules.Shield.Data;
using Microsoft.AspNetCore.Http;

namespace GhaylShield.Modules.Shield.Features.v1;

internal static class RecordsEndpoint
{
    internal static Task<IResult> ListAsync(ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants participants,
        HttpContext http, CancellationToken ct, int page = 1, bool overdue = false, Guid? unitId = null, string? risk = null,
        Guid? owner = null, string? status = null, string? code = null, bool export = false, int? before = null, bool mine = false)
    {
        http.Response.Headers.CacheControl = "no-store";
        return Records.ListAsync(db, user, accessor, participants, IsImpersonated(http), ct,
            page, overdue, unitId, risk, owner, status, code, export, before, mine);
    }

    internal static Task<IResult> SaveAsync(Change request, ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants participants, IUserProfileService profiles, HttpContext http, CancellationToken ct) =>
        Records.SaveAsync(request, db, user, accessor, participants, profiles, IsImpersonated(http), ct);

    private static bool IsImpersonated(HttpContext http) => http.User.HasClaim(c => c.Type == ClaimConstants.ActorSubject);
}
