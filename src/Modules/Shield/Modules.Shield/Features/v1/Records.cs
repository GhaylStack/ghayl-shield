using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Core.Context;
using GhaylShield.Framework.Shared.Constants;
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

    internal static async Task<IResult> ListAsync(ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, CancellationToken ct, int page = 1)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        if (!Allowed(tenant, user.GetTenant(), user.GetUserId())) return Results.Forbid();
        if (page is < 1 or > 100000) return Results.BadRequest();
        var rows = await db.Entries.AsNoTracking().Where(x => x.TenantId == tenant)
            .OrderBy(x => x.Code).Skip((page - 1) * 20).Take(21).ToListAsync(ct).ConfigureAwait(false);
        return Results.Ok(new
        {
            more = rows.Count > 20,
            today = Rules.Today(TimeProvider.System.GetUtcNow()),
            items = rows.Take(20).Select(x => new { x.Code, x.Version, data = Read(x) }).ToArray()
        });
    }

    internal static async Task<IResult> SaveAsync(Change request, ShieldDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, HttpContext http, CancellationToken ct)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor) || http.User.HasClaim(c => c.Type == ClaimConstants.ActorSubject))
            return Results.Forbid();
        var code = Rules.Normalize(request.Code);
        if (code is null || request.Version < 0) return Results.BadRequest();

        var row = await db.Entries.SingleOrDefaultAsync(x => x.TenantId == tenant && x.Code == code, ct)
            .ConfigureAwait(false);
        if ((row?.Version ?? 0) != request.Version) return Results.Conflict();
        var next = Rules.Apply(row is null ? null : Read(row), request, actor, TimeProvider.System.GetUtcNow());
        if (next is null) return Results.UnprocessableEntity();
        var payload = JsonSerializer.Serialize(next, JsonSerializerOptions.Web);
        if (row is null)
        {
            db.Entries.Add(new Entry { TenantId = tenant!, Code = code, Version = 1, Payload = payload });
        }
        else
        {
            row.Payload = payload;
            row.Version++;
        }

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
}
