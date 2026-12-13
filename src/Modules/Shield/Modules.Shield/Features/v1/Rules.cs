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
        if (current is null)
        {
            if (change.Action != "create" || !Valid(change.Text) || !Valid(change.Control) ||
                change.Due is not { Year: >= 1900 } due) return null;
            return new Document(change.Text!.Trim(), change.Control!.Trim(), actor, due, "open",
                [new Decision("create", string.Empty, actor, now)]);
        }

        if (current.History.Count >= 500) return null;
        var note = change.Text?.Trim() ?? string.Empty;
        var status = change.Action switch
        {
            "submit" when actor == current.Owner && (current.Status is "open" or "returned") &&
                Normalize(note) is not null => "pending",
            "approve" when actor != current.Owner && current.Status == "pending" => "approved",
            "return" when actor != current.Owner && current.Status == "pending" && Valid(note) => "returned",
            _ => null
        };
        if (status is null) return null;
        var decision = new Decision(change.Action, status == "approved" ? string.Empty : note, actor, now);
        return current with { Status = status, History = [.. current.History, decision] };
    }
}
