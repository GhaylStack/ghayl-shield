using System.Text.Json.Serialization;

namespace GhaylShield.Modules.Shield.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    string? Control = null, DateOnly? Due = null, Guid UnitId = default,
    string? RiskCode = null, Guid Reviewer = default, Guid Owner = default);

public sealed record Decision(string Action, string Note, Guid Actor, DateTimeOffset At,
    DateOnly? Due = null, Guid? AssignedTo = null, int? EvidenceRevision = null);

public sealed record Document(string Risk, string Control, Guid Owner, DateOnly Due,
    string Status, IReadOnlyList<Decision> History, string RiskCode, Guid Reviewer,
    bool? Applicable = null, DateOnly? TaskDue = null, DateOnly? RequestedUntil = null,
    DateOnly? AcceptedUntil = null, int Revision = 1, Guid? Submitter = null, string? Evidence = null,
    string? ApplicabilityReason = null, string? Task = null, bool AwaitingVerification = false,
    Guid? Requester = null, int? ReturnRevision = null, bool IndependentPlan = false, string? ReturnReason = null,
    DateOnly? ReturnDue = null, int? EvidenceRevision = null);
