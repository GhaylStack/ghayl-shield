using System.Text.Json.Serialization;

namespace GhaylShield.Modules.Shield.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    string? Control = null, DateOnly? Due = null, Guid UnitId = default,
    string? RiskCode = null, Guid Reviewer = default, Guid Owner = default,
    string? Framework = null, string? Edition = null, string? Requirement = null,
    string? Source = null, string? Authorization = null, bool Confirmed = false,
    string? Vendor = null, string? Exposure = null, string? Reference = null, string? Manifest = null);

public sealed record FrameworkLink(string Framework, string Edition, string Requirement, string Source,
    string License, Guid RecordedBy, DateTimeOffset RecordedAt);

public sealed record SourceGrant(string Source, string Authorization, DateOnly Until, Guid AuthorizedBy, DateTimeOffset AuthorizedAt);

public sealed record EvidenceReceipt(SourceGrant Grant, string Reference, DateTimeOffset CapturedAt, int Passed,
    int Total, string Sha256, int Revision);

public sealed record VendorReview(string Vendor, string Exposure, string Reference, string Assessment, Guid SubmittedBy,
    int Revision, DateOnly ReviewBy, string State = "waiting", string? Reason = null, Guid? ReviewedBy = null);

public sealed record Decision(string Action, string Note, Guid Actor, DateTimeOffset At,
    DateOnly? Due = null, Guid? AssignedTo = null, int? EvidenceRevision = null,
    FrameworkLink? Mapping = null, SourceGrant? Grant = null, EvidenceReceipt? Receipt = null, VendorReview? Vendor = null);

public sealed record Document(string Risk, string Control, Guid Owner, DateOnly Due,
    string Status, IReadOnlyList<Decision> History, string RiskCode, Guid Reviewer,
    bool? Applicable = null, DateOnly? TaskDue = null, DateOnly? RequestedUntil = null,
    DateOnly? AcceptedUntil = null, int Revision = 1, Guid? Submitter = null, string? Evidence = null,
    string? ApplicabilityReason = null, string? Task = null, bool AwaitingVerification = false,
    Guid? Requester = null, int? ReturnRevision = null, bool IndependentPlan = false, string? ReturnReason = null,
    DateOnly? ReturnDue = null, int? EvidenceRevision = null, IReadOnlyList<FrameworkLink>? Mappings = null,
    SourceGrant? Grant = null, EvidenceReceipt? Receipt = null, VendorReview? Vendor = null);
