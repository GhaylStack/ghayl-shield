using GhaylShield.Modules.Shield.Contracts.v1;

namespace GhaylShield.Modules.Shield.Features.v1;

internal static class Rules
{
    private static readonly TimeZoneInfo Muscat = TimeZoneInfo.FindSystemTimeZoneById("Asia/Muscat");

    internal static DateOnly Today(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Muscat).DateTime);

    internal static string? Normalize(string? code)
    {
        var value = code?.Trim().ToUpperInvariant();
        return value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? value : null;
    }

    private static bool Valid(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= 160 && !text.Any(char.IsControl);

    internal static Document? Apply(Document? current, Change change, Guid actor, DateTimeOffset now)
    {
        var note = change.Text?.Trim() ?? string.Empty;
        var today = Today(now);
        if (actor == Guid.Empty) return null;
        if (current is null)
        {
            if (change.Action != "create" || change.Version != 0 || !Valid(change.Text) || !Valid(change.Control) ||
                change.Reviewer == Guid.Empty || change.Reviewer == actor || Normalize(change.RiskCode) is not { } risk ||
                change.Due is not { Year: >= 1900 } due) return null;
            return new Document(note, change.Control!.Trim(), actor, due, "open",
                [new Decision("create", risk, actor, now, due, change.Reviewer)], risk, change.Reviewer);
        }

        if (change.Version != current.Revision) return null;
        bool owner = actor == current.Owner;
        bool reviewer = !owner && actor == current.Reviewer && actor != current.Submitter;
        bool future = change.Due > today;
        if (change.Action is "map" or "unmap" or "authorizeSource" or "disableSource" or "collect" or
            "assessVendor" or "clearVendor" or "flagVendor")
            return Assurance.Apply(current, change, actor, now, owner, reviewer, Valid(change.Text) ? note : null);
        var next = change.Action switch
        {
            "assign" when owner && change.Owner != Guid.Empty && change.Reviewer != Guid.Empty &&
                change.Owner != change.Reviewer && change.Reviewer != current.Submitter &&
                change.Reviewer != current.Requester && Valid(note) &&
                !(current.Vendor is { State: "waiting" } vendor && vendor.SubmittedBy == change.Reviewer)
                => current with { Owner = change.Owner, Reviewer = change.Reviewer, Status = "open",
                    Evidence = null, EvidenceRevision = null, Receipt = null, Grant = null, Submitter = null, AwaitingVerification = false },
            "submit" when owner && current.Status is "open" or "returned" && Normalize(note) is not null
                => current with { Status = "pending", Submitter = actor, Evidence = note, Receipt = null, EvidenceRevision = current.Revision + 1,
                    AwaitingVerification = current.TaskDue.HasValue &&
                        ((!current.IndependentPlan && current.ReturnRevision.HasValue) || current.AwaitingVerification) },
            "approve" when reviewer && current.Status == "pending" => current with { Status = "approved", TaskDue = current.IndependentPlan ? current.TaskDue : null,
                    Task = current.IndependentPlan ? current.Task : null, ReturnRevision = null, ReturnReason = null,
                    ReturnDue = null, AwaitingVerification = current.IndependentPlan && current.AwaitingVerification },
            "return" when reviewer && current.Status == "pending" && Valid(note) &&
                (change.Due is null || change.Due >= today) => current with { Status = "returned",
                    TaskDue = current.IndependentPlan ? current.TaskDue : ReturnDeadline(current, change.Due),
                    ReturnDue = ReturnDeadline(current, change.Due),
                    Task = current.IndependentPlan ? current.Task : note, ReturnReason = note,
                    ReturnRevision = current.Revision + 1, AwaitingVerification = current.IndependentPlan && current.AwaitingVerification },
            "renew" when owner && current.Status == "approved" && future
                => current with { Status = "open", Due = change.Due!.Value, Evidence = null, Receipt = null, EvidenceRevision = null, Submitter = null },
            "applicable" or "exclude" when reviewer && Valid(note) => current with { Applicable = change.Action == "applicable", ApplicabilityReason = note },
            "plan" when owner && Valid(note) && current.TaskDue is null && change.Due >= today
                => current with { TaskDue = change.Due, Task = note, IndependentPlan = true },
            "progress" when owner && current.TaskDue.HasValue && Valid(note) => current with { AwaitingVerification = false },
            "complete" when owner && current.TaskDue.HasValue && Valid(note) && !current.AwaitingVerification
                => current with { AwaitingVerification = true },
            "verify" when reviewer && current.TaskDue.HasValue && current.AwaitingVerification && Valid(note)
                => current with { TaskDue = current.IndependentPlan ? current.ReturnDue : null,
                    Task = current.IndependentPlan && current.ReturnDue.HasValue ? current.ReturnReason : null,
                    ReturnDue = current.IndependentPlan ? current.ReturnDue : null,
                    IndependentPlan = false, AwaitingVerification = false },
            "request" when owner && Valid(note) && future && change.Due <= today.AddYears(1) &&
                !(current.RequestedUntil > today) && !(current.AcceptedUntil > today)
                => current with { RequestedUntil = change.Due, Requester = actor },
            "accept" when reviewer && current.Requester != actor && current.RequestedUntil > today && Valid(note)
                => current with { AcceptedUntil = current.RequestedUntil, RequestedUntil = null, Requester = null },
            "decline" when reviewer && current.Requester != actor && current.RequestedUntil.HasValue && Valid(note)
                => current with { RequestedUntil = null, Requester = null },
            _ => null
        };
        if (next is null) return null;
        var date = change.Action switch
        {
            "renew" or "plan" or "request" => change.Due,
            "return" => next.ReturnDue,
            "accept" => current.RequestedUntil,
            _ => null
        };
        var description = change.Action switch
        {
            "assign" => $"{next.Reviewer} {note}",
            "renew" or "approve" => string.Empty,
            _ => note
        };
        var decision = new Decision(change.Action, description,
            actor, now, date, change.Action is "plan" or "return" or "assign" ? next.Owner : null,
            change.Action is "approve" or "return" ? current.EvidenceRevision : null);
        return next with { Revision = current.Revision + 1, History = [.. current.History.TakeLast(19), decision] };
    }

    private static DateOnly ReturnDeadline(Document current, DateOnly? requested)
    {
        var previous = current.ReturnDue ?? (current.IndependentPlan ? null : current.TaskDue);
        return previous is { } due && (requested is null || due < requested) ? due : requested ?? current.Due;
    }
}
