using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using GhaylShield.Modules.Shield.Contracts.v1;
using static GhaylShield.Modules.Shield.Features.v1.Rules;

namespace GhaylShield.Modules.Shield.Features.v1;

internal static class Assurance
{
    // The importer consumes one bounded result, never a URL, remote credential or arbitrary attachment.
    private sealed record CheckReport(string Source, Guid UnitId, string Control, string Reference, DateTimeOffset CapturedAt,
        int Passed, int Total);

    private static readonly JsonSerializerOptions Strict = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 2
    };

    internal static Document? Apply(Document current, Change request, Guid actor, DateTimeOffset now,
        bool owner, bool reviewer, string? note)
    {
        var today = Today(now);
        var revision = current.Revision + 1;
        var links = current.Mappings ?? [];
        Document Record(Document updated, Decision decision) => updated with
        {
            Revision = revision, History = [.. current.History.TakeLast(19), decision]
        };
        switch (request.Action)
        {
            case "map" when reviewer && request.Confirmed && links.Count < 12:
                if (Normalize(request.Framework) is not { } framework || Normalize(request.Edition) is not { } edition ||
                    Normalize(request.Requirement) is not { } requirement || Normalize(request.Source) is not { } source ||
                    Normalize(request.Authorization) is not { } license ||
                    links.Any(x => x.Framework == framework && x.Edition == edition && x.Requirement == requirement)) return null;
                var mapping = new FrameworkLink(framework, edition, requirement, source, license, actor, now);
                return Record(current with { Mappings = [.. links, mapping] },
                    new Decision(request.Action, string.Empty, actor, now, Mapping: mapping));

            case "unmap" when reviewer && note is not null:
                var removed = links.SingleOrDefault(x => x.Framework == Normalize(request.Framework) &&
                    x.Edition == Normalize(request.Edition) && x.Requirement == Normalize(request.Requirement));
                if (removed is null) return null;
                return Record(current with { Mappings = links.Where(x => x != removed).ToArray() },
                    new Decision(request.Action, note, actor, now, Mapping: removed));

            case "authorizeSource" when reviewer && request.Confirmed && request.Due > today:
                if (Normalize(request.Source) is not { } name || Normalize(request.Authorization) is not { } permission ||
                    current.Grant?.Until > today) return null;
                var grant = new SourceGrant(name, permission, request.Due.Value, actor, now);
                return Record(current with { Grant = grant },
                    new Decision(request.Action, string.Empty, actor, now, grant.Until, Grant: grant));

            case "disableSource" when reviewer && current.Grant is not null && note is not null:
                return Record(current with { Grant = null },
                    new Decision(request.Action, note, actor, now, Grant: current.Grant));

            case "collect" when owner && current.Status is "open" or "returned" &&
                current.Grant is { } active && active.Until > today && active.AuthorizedBy == current.Reviewer:
                var receipt = Import(request, active, now, revision);
                if (receipt is null || receipt.Sha256 == current.Receipt?.Sha256) return null;
                // Reuse submission rules, including linkage to returns and independent plans.
                var submitted = Rules.Apply(current, request with { Action = "submit", Text = receipt.Reference }, actor, now);
                if (submitted is null) return null;
                return Record(submitted with { Receipt = receipt },
                    new Decision(request.Action, receipt.Reference, actor, now, Receipt: receipt));

            case "assessVendor" when owner && current.Vendor?.State != "waiting" && note is not null && request.Due > today:
                if (Normalize(request.Vendor) is not { } vendor || Normalize(request.Reference) is not { } reference ||
                    request.Exposure is not ("limited" or "sensitive" or "privileged")) return null;
                var assessment = new VendorReview(vendor, request.Exposure, reference, note, actor, revision, request.Due.Value);
                return Record(current with { Vendor = assessment },
                    new Decision(request.Action, note, actor, now, assessment.ReviewBy, current.Reviewer, Vendor: assessment));

            case "clearVendor" or "flagVendor" when reviewer && note is not null &&
                current.Vendor is { State: "waiting" } pending && pending.SubmittedBy != actor:
                if (request.Action == "clearVendor" && pending.ReviewBy <= today) return null;
                var reviewed = pending with
                {
                    State = request.Action == "clearVendor" ? "cleared" : "flagged", Reason = note, ReviewedBy = actor
                };
                return Record(current with { Vendor = reviewed },
                    new Decision(request.Action, note, actor, now, reviewed.ReviewBy, Vendor: reviewed));

            default:
                return null;
        }
    }

    private static EvidenceReceipt? Import(Change request, SourceGrant grant, DateTimeOffset now, int revision)
    {
        if (request.Manifest is not { Length: > 0 and <= 5464 } encoded) return null;
        Span<byte> bytes = stackalloc byte[4096];
        if (!Convert.TryFromBase64String(encoded, bytes, out int length)) return null;
        var content = bytes[..length];
        try
        {
            var report = JsonSerializer.Deserialize<CheckReport>(content, Strict);
            if (report is null || report.Source != grant.Source || report.UnitId != request.UnitId ||
                report.UnitId == Guid.Empty || report.Control != Normalize(request.Code) ||
                Normalize(report.Reference) is not { } reference || report.Reference != reference ||
                report.CapturedAt > now || report.CapturedAt < grant.AuthorizedAt ||
                report.Total is < 1 or > 1000000 || report.Passed < 0 || report.Passed > report.Total) return null;
            return new EvidenceReceipt(grant, reference, report.CapturedAt, report.Passed, report.Total,
                Convert.ToHexString(SHA256.HashData(content)), revision);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
