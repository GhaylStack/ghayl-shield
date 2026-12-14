using GhaylShield.Modules.Auditing.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using GhaylShield.Framework.Shared.Identity.Authorization;
using GhaylShield.Modules.Shield.Contracts.Authorization;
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

internal static class ListRecordsEndpoint
{
    internal static RouteHandlerBuilder MapListRecordsEndpoint(this IEndpointRouteBuilder group) =>
        group.MapGet("/records", ListAsync).WithName("ListShieldRecords").NoAuditBody().RequirePermission(ShieldPermissions.View);

    private static Task<IResult> ListAsync(ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants participants,
        IUserPermissionService permissions, HttpContext http, CancellationToken ct, int page = 1, bool overdue = false, Guid? unitId = null, string? risk = null,
        Guid? owner = null, string? status = null, string? code = null, bool export = false, int? before = null, bool mine = false,
        string? remediation = null, string? vendorReview = null, string? acceptance = null)
    {
        http.Response.Headers.CacheControl = "no-store";
        return Records.ListAsync(db, user, accessor, participants, permissions, http.User.HasClaim(c => c.Type == ClaimConstants.ActorSubject), ct,
            page, overdue, unitId, risk, owner, status, code, export, before, mine, remediation, vendorReview, acceptance);
    }

}

internal static class UpsertRecordEndpoint
{
    internal static RouteHandlerBuilder MapUpsertRecordEndpoint(this IEndpointRouteBuilder group) =>
        group.MapPost("/records", SaveAsync).WithName("SaveShieldRecord").NoAuditBody().RequirePermission(ShieldPermissions.Manage);

    private static Task<IResult> SaveAsync(Change request, ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants participants, IUserProfileService profiles, HttpContext http, CancellationToken ct) =>
        Records.SaveAsync(request, db, user, accessor, participants, profiles, http.User.HasClaim(c => c.Type == ClaimConstants.ActorSubject), ct);
}
