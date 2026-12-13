using System.Text.Json.Serialization;

namespace GhaylShield.Modules.Shield.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    string? Control = null, DateOnly? Due = null);

public sealed record Decision(string Action, string Note, Guid Actor, DateTimeOffset At);

public sealed record Document(string Risk, string Control, Guid Owner, DateOnly Due,
    string Status, IReadOnlyList<Decision> History);
