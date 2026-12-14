using System.Globalization;
using GhaylShield.Modules.Identity.Contracts.Services;
using GhaylShield.Modules.Organizations.Contracts;
using GhaylShield.Modules.Shield.Contracts.Authorization;
using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Core.Context;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Modules.Shield.Contracts.v1;
using GhaylShield.Modules.Shield.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GhaylShield.Modules.Shield.Features.v1;

internal static class Records
{
    internal static bool Allowed(string? tenant, string? claim, Guid actor) =>
        actor != Guid.Empty && !string.IsNullOrWhiteSpace(tenant) &&
        string.Equals(tenant, claim, StringComparison.Ordinal) &&
        !string.Equals(tenant, "root", StringComparison.OrdinalIgnoreCase);

    private static Document Read(Entry entry) =>
        JsonSerializer.Deserialize<Document>(entry.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidDataException();

    // TaskDue projects the earliest unresolved plan or return deadline, independently of review and acceptance.
    internal static IQueryable<Entry>? FilterRemediation(IQueryable<Entry> scoped, string? mode, DateOnly today)
    {
        var end = today.AddDays(7);
        return mode switch
        {
            null => scoped,
            "active" => scoped.Where(x => x.TaskDue != null),
            "late" => scoped.Where(x => x.TaskDue < today),
            "week" => scoped.Where(x => x.TaskDue >= today && x.TaskDue < end),
            _ => null
        };
    }

    // A waiting review can no longer be cleared on its ReviewBy date. The next seven
    // days therefore start tomorrow, unlike remediation deadlines which include today.
    internal static (DateOnly Start, DateOnly End)? VendorWindow(string mode, DateOnly today) => mode switch
    {
        "waiting" => (DateOnly.MinValue, DateOnly.MaxValue),
        "late" => (DateOnly.MinValue, today),
        "week" => (today.AddDays(1), today.AddDays(7)),
        _ => null
    };

    // One decision belongs to the risk, even if several controls share it.
    internal static IQueryable<Entry>? FilterAcceptance(IQueryable<Entry> scoped, string? mode, DateOnly today)
    {
        var primary = scoped.Where(x => x.Code == x.Risk.PrimaryCode);
        var end = today.AddDays(30);
        return mode switch
        {
            null => scoped,
            "expired" => primary.Where(x => x.Risk.AcceptedUntil <= today),
            "month" => primary.Where(x => x.Risk.AcceptedUntil > today && x.Risk.AcceptedUntil <= end),
            "active" => primary.Where(x => x.Risk.AcceptedUntil > today),
            _ => null
        };
    }

    internal static IOrderedQueryable<Entry> OrderRecords(IQueryable<Entry> scoped, bool byDeadline) =>
        byDeadline
            ? scoped.OrderBy(x => x.TaskDue).ThenBy(x => x.Code).ThenBy(x => x.UnitId)
            : scoped.OrderBy(x => x.Code).ThenBy(x => x.UnitId);

    internal static async Task<IResult> ListAsync(ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants participants,
        IUserPermissionService permissions, bool impersonated, CancellationToken ct, int page = 1, bool overdue = false, Guid? unitId = null, string? risk = null,
        Guid? owner = null, string? status = null, string? code = null, bool export = false, int? before = null, bool mine = false,
        string? remediation = null, string? vendorReview = null, string? acceptance = null)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        if (!Allowed(tenant, user.GetTenant(), user.GetUserId())) return Results.Forbid();
        if (page is < 1 or > 100000) return Results.BadRequest();
        var units = await participants.ListActiveUnitsAsync(ShieldPermissions.View, ct).ConfigureAwait(false);
        var ids = units.Select(u => u.Id).ToArray();
        var today = Rules.Today(TimeProvider.System.GetUtcNow());
        var query = db.Entries.AsNoTracking().Where(x => x.TenantId == tenant && ids.Contains(x.UnitId));
        var actor = user.GetUserId();
        var reviewer = JsonSerializer.Serialize(new { reviewer = actor });
        var assigned = query.Where(x => (x.Owner == actor && (x.TaskDue != null || x.Status == "open" || x.Status == "returned" ||
            (x.Code == x.Risk.PrimaryCode && x.Risk.AcceptedUntil <= today))) ||
            (EF.Functions.JsonContains(x.Payload, reviewer) &&
                (x.Status == "pending" || EF.Functions.JsonContains(x.Payload, """{"awaitingVerification":true}""") ||
                    EF.Functions.JsonContains(x.Payload, """{"vendor":{"state":"waiting"}}""") ||
                    (EF.Functions.JsonExists(x.Payload, "requestedUntil") &&
                        !EF.Functions.JsonContains(x.Payload, """{"requestedUntil":null}""")))));
        var assignedCount = await assigned.CountAsync(ct).ConfigureAwait(false);
        if (mine) query = assigned;
        if (unitId.HasValue) query = query.Where(x => x.UnitId == unitId.Value);
        if (risk is not null)
        {
            if (Rules.Normalize(risk) is not { } key) return Results.BadRequest();
            query = query.Where(x => x.RiskCode == key);
        }
        if (owner.HasValue) query = query.Where(x => x.Owner == owner.Value);
        if (status is not null)
        {
            if (status is not ("open" or "pending" or "approved" or "returned")) return Results.BadRequest();
            query = query.Where(x => x.Status == status);
        }
        if (code is not null)
        {
            if (Rules.Normalize(code) is not { } control) return Results.BadRequest();
            query = query.Where(x => x.Code == control);
        }
        if (FilterRemediation(query, remediation, today) is not { } filtered) return Results.BadRequest();
        if ((before.HasValue && acceptance is not null) ||
            FilterAcceptance(filtered, acceptance, today) is not { } accepted) return Results.BadRequest();
        query = accepted;
        if (vendorReview is not null)
        {
            if (before.HasValue || VendorWindow(vendorReview, today) is not { } window) return Results.BadRequest();
            // Only the current assessment participates. DateOnly is stored as ISO yyyy-MM-dd
            // in the JSONB payload. Keep filtering, totals, exports and paging in PostgreSQL.
            var start = window.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var end = window.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var matches = db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value" FROM shield."Records"
                WHERE "TenantId" = {tenant} AND "UnitId" = ANY({ids})
                  AND "Payload"->'vendor'->>'state' = 'waiting'
                  AND ("Payload"->'vendor'->>'reviewBy') COLLATE "C" BETWEEN {start} AND {end}
                """);
            query = query.Where(x => matches.Contains(x.Id));
        }
        if (before.HasValue)
        {
            if (!unitId.HasValue || code is null || before <= 0 || export) return Results.BadRequest();
            var events = await db.Activities.AsNoTracking()
                .Where(x => x.TenantId == tenant && query.Any(r => r.Id == x.EntryId) && x.Revision < before.Value)
                .OrderByDescending(x => x.Revision).Take(20).ToListAsync(ct).ConfigureAwait(false);
            return Results.Ok(events.AsEnumerable().Reverse().Select(x =>
                JsonSerializer.Deserialize<Decision>(x.Payload, JsonSerializerOptions.Web)).ToArray());
        }
        query = query.Include(x => x.Risk);
        var late = query.Where(x => x.ReviewDue < today || x.TaskDue < today ||
            (x.Code == x.Risk.PrimaryCode && x.Risk.AcceptedUntil <= today));
        var results = overdue ? late : query;
        var ordered = acceptance is null
            ? OrderRecords(results, remediation is not null)
            : results.OrderBy(x => x.Risk.AcceptedUntil).ThenBy(x => x.Code).ThenBy(x => x.UnitId);
        if (export)
        {
            if (impersonated) return Results.Forbid();
            var records = await ordered.Take(2001).ToListAsync(ct).ConfigureAwait(false);
            if (records.Count > 2000) return Results.UnprocessableEntity();
            db.Downloads.Add(new Download
            {
                TenantId = tenant!, Actor = user.GetUserId(), At = TimeProvider.System.GetUtcNow(), Rows = records.Count,
                Filters = JsonSerializer.Serialize(new { overdue, mine, unitId, risk, owner, status, code, remediation, vendorReview, acceptance })
            });
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.File(Report.Render(records), "text/csv; charset=utf-8", "shield.csv");
        }
        var overdueCount = await late.CountAsync(ct).ConfigureAwait(false);
        var total = await query.CountAsync(ct).ConfigureAwait(false);
        var rows = await ordered.Skip((page - 1) * 20).Take(21).ToListAsync(ct).ConfigureAwait(false);
        var writable = new HashSet<Guid>();
        if (!impersonated && await permissions.HasPermissionAsync(actor.ToString(), ShieldPermissions.Manage, ct).ConfigureAwait(false))
        {
            var managed = await participants.ListActiveUnitsAsync(ShieldPermissions.Manage, ct).ConfigureAwait(false);
            writable.UnionWith(managed.Select(u => u.Id));
        }
        return Results.Ok(new
        {
            units = units.Select(u => new { u.Id, u.Name, u.ArabicName, canManage = writable.Contains(u.Id) }),
            total, overdueCount, assignedCount,
            more = rows.Count > 20,
            today,
            items = rows.Take(20).Select(x => new { x.UnitId, x.Code, x.Version, primaryCode = x.Risk.PrimaryCode, data = Read(x) with { AcceptedUntil = x.Risk.AcceptedUntil } }).ToArray()
        });
    }

    internal static async Task<IResult> SaveAsync(Change request, ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants participants, IUserProfileService profiles, bool impersonated, CancellationToken ct)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor) || impersonated)
            return Results.Forbid();
        var code = Rules.Normalize(request.Code);
        if (code is null || request.Version < 0) return Results.BadRequest();

        var unit = request.UnitId;
        if (!await participants.IsActiveUnitAsync(unit, ct).ConfigureAwait(false) ||
            !await CanManageAsync(profiles, participants, actor, unit, ct).ConfigureAwait(false))
            return Results.Forbid();
        var row = await db.Entries.Include(x => x.Risk).SingleOrDefaultAsync(x => x.TenantId == tenant && x.UnitId == unit && x.Code == code, ct)
            .ConfigureAwait(false);
        if ((row?.Version ?? 0) != request.Version) return Results.Conflict();
        // Acceptance belongs to the shared risk, including when a new request follows expiry.
        var current = row is null ? null : Read(row) with { AcceptedUntil = row.Risk.AcceptedUntil };
        var next = Rules.Apply(current, request, actor, TimeProvider.System.GetUtcNow());
        if (next is null) return Results.UnprocessableEntity();
        if (request.Action == "collect" &&
            !await CanManageAsync(profiles, participants, next.Reviewer, unit, ct).ConfigureAwait(false))
            return Results.Forbid();
        if (row is not null && request.Action is "request" or "accept" or "decline" && row.Risk.PrimaryCode != code)
            return Results.UnprocessableEntity();
        if ((row is null || request.Action == "assign") &&
            (!await CanManageAsync(profiles, participants, next.Reviewer, unit, ct).ConfigureAwait(false) ||
             !await CanManageAsync(profiles, participants, next.Owner, unit, ct).ConfigureAwait(false)))
            return Results.UnprocessableEntity();
        var payload = JsonSerializer.Serialize(next, JsonSerializerOptions.Web);
        if (row is null)
        {
            var risk = await db.Risks.SingleOrDefaultAsync(x => x.TenantId == tenant && x.UnitId == unit &&
                x.RiskCode == next.RiskCode, ct).ConfigureAwait(false);
            if (risk is not null && risk.Title != next.Risk) return Results.Conflict();
            risk ??= new Risk { TenantId = tenant!, UnitId = unit, RiskCode = next.RiskCode, Title = next.Risk, PrimaryCode = code };
            row = new Entry { TenantId = tenant!, UnitId = unit, Code = code, RiskCode = next.RiskCode,
                Payload = payload, Status = next.Status, Risk = risk };
            db.Entries.Add(row);
        }
        if (request.Action == "accept") row.Risk.AcceptedUntil = next.AcceptedUntil;
        row.Owner = next.Owner;
        row.Status = next.Status;
        db.Activities.Add(new Activity
        {
            TenantId = tenant!, EntryId = row.Id, Revision = next.Revision,
            Payload = JsonSerializer.Serialize(next.History[^1], JsonSerializerOptions.Web)
        });
        row.Payload = payload;
        row.Version++;
        row.ReviewDue = next.Status == "approved" ? null : next.Due;
        row.TaskDue = next.TaskDue is null || next.ReturnDue < next.TaskDue ? next.ReturnDue : next.TaskDue;

        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { code, version = request.Version + 1 });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict();
        }
    }

    private static async Task<bool> CanManageAsync(IUserProfileService profiles, IOrganizationParticipants participants, Guid subject, Guid unit, CancellationToken ct) =>
        (await profiles.GetAsync(subject.ToString(), ct).ConfigureAwait(false)).IsActive &&
        await participants.HasScopeAsync(subject, unit, ShieldPermissions.View, ct).ConfigureAwait(false) &&
        await participants.HasScopeAsync(subject, unit, ShieldPermissions.Manage, ct).ConfigureAwait(false);
}
