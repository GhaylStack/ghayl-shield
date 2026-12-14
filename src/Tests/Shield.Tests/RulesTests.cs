using GhaylShield.Modules.Shield.Contracts.v1;
using GhaylShield.Modules.Shield.Data;
using GhaylShield.Modules.Shield.Features.v1;
using Xunit;

namespace Shield.Tests;

public sealed class RulesTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 6, 9, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 10);

    [Fact]
    public void WaitingVendorWindowUsesTheMuscatClearanceCutoff()
    {
        Assert.Equal(Today, Rules.Today(Now));
        Assert.Equal(Today.AddDays(-1), Rules.Today(Now.AddTicks(-1)));
        Assert.Equal((DateOnly.MinValue, Today), Records.VendorWindow("late", Today));
        Assert.Equal((Today.AddDays(1), Today.AddDays(7)), Records.VendorWindow("week", Today));
        Assert.Equal((DateOnly.MinValue, DateOnly.MaxValue), Records.VendorWindow("waiting", Today));
        Assert.Null(Records.VendorWindow("cleared", Today));
        Assert.Null(Records.VendorWindow("", Today));
    }

    [Fact]
    public void AcceptanceUsesPrimaryControlsAndTheStartOfTheExpiryDate()
    {
        var unit = Guid.NewGuid();
        Entry Item(string code, int? days, string? primary = null) => new()
        {
            UnitId = unit, TenantId = "acme", Code = code, RiskCode = primary ?? code, Status = "approved", Payload = "{}",
            Risk = new Risk { TenantId = "acme", UnitId = unit, RiskCode = primary ?? code, Title = "Test",
                PrimaryCode = primary ?? code, AcceptedUntil = days is int offset ? Today.AddDays(offset) : null }
        };
        var rows = new[] { Item("NOW", 0), Item("LINK", 0, "NOW"), Item("NONE", null),
            Item("FIRST", 1), Item("LAST", 30), Item("FUTURE", 31) }.AsQueryable();
        Assert.Same(rows, Records.FilterAcceptance(rows, null, Today));
        Assert.Null(Records.FilterAcceptance(rows, "unknown", Today));
        Assert.Equal("NOW", Records.FilterAcceptance(rows, "expired", Today)!.Single().Code);
        Assert.Equal(["FIRST", "LAST"], Records.FilterAcceptance(rows, "month", Today)!.Select(x => x.Code).ToArray());
        Assert.Equal(3, Records.FilterAcceptance(rows, "active", Today)!.Count());
    }

    [Fact]
    public void RemediationUsesOnlyScopedActionDatesAndOrdersBeforePaging()
    {
        var unit = Guid.NewGuid();
        Entry Item(string code, int? days, string tenant = "acme") => new()
        {
            UnitId = unit, TenantId = tenant, Code = code, RiskCode = "R1", Status = "approved",
            Payload = "{}", TaskDue = days is int offset ? Today.AddDays(offset) : null
        };
        var reviewOnly = Item("REVIEW", null);
        reviewOnly.ReviewDue = Today.AddDays(-1);
        var foreign = Item("PRIVATE", -2, "other");
        var rows = Enumerable.Range(0, 20).Select(i => Item($"C{i:D2}", 6))
            .Concat([reviewOnly, foreign, Item("PAST", -1), Item("A", 7), Item("Z", 0)]).AsQueryable()
            .Where(x => x.TenantId == "acme" && x.UnitId == unit);
        Assert.Same(rows, Records.FilterRemediation(rows, null, Today));
        Assert.Null(Records.FilterRemediation(rows, "unknown", Today));
        Assert.Equal(23, Records.FilterRemediation(rows, "active", Today)!.Count());
        Assert.Equal("PAST", Records.FilterRemediation(rows, "late", Today)!.Single().Code);
        var week = Records.OrderRecords(Records.FilterRemediation(rows, "week", Today)!, true);
        Assert.Equal(21, week.Count());
        Assert.Equal("Z", week.First().Code);
        Assert.Equal("C19", week.Skip(20).Single().Code);
        Assert.Equal("A", Records.OrderRecords(rows, false).First().Code);
    }

    [Fact]
    public void ScopeAndDate()
    {
        Assert.True(Records.Allowed("acme", "acme", Actor));
        Assert.False(Records.Allowed("acme", "globex", Actor));
        Assert.False(Records.Allowed("root", "root", Actor));
        Assert.False(Records.Allowed(null, null, Actor));
        Assert.False(Records.Allowed("acme", "acme", Guid.Empty));
        Assert.Equal(Today, Rules.Today(Now));
        Assert.Equal(Today.AddDays(-1), Rules.Today(Now.AddMinutes(-1)));
        Assert.Equal("LT-007", Rules.Normalize(" lt-007 "));
        Assert.Null(Rules.Normalize("a/b"));
    }

    [Fact]
    public void ReviewerMustBeIndependentAndReturnRequiresReason()
    {
        var reviewer = Guid.NewGuid();
        var start = Rules.Apply(null, new Change("C1", 0, "create", "Access", "Review", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now)!;
        var submit = new Change("C1", 1, "submit", "E1");
        Assert.Null(Rules.Apply(start, submit, reviewer, Now));
        Assert.Null(Rules.Apply(start, submit with { Text = "https://example.test" }, Actor, Now));
        var pending = Rules.Apply(start, submit, Actor, Now)!;
        var approve = new Change("C1", 2, "approve");
        Assert.Null(Rules.Apply(pending, approve, Actor, Now));
        Assert.Null(Rules.Apply(pending, approve, Guid.NewGuid(), Now));
        Assert.Null(Rules.Apply(pending, approve with { Action = "return" }, reviewer, Now));
        var back = Rules.Apply(pending, new Change("C1", 2, "return", "Missing date"), reviewer, Now)!;
        Assert.Null(Rules.Apply(back, approve, reviewer, Now));
        var revised = Rules.Apply(back, new Change("C1", 3, "submit", "E2"), Actor, Now)!;
        var done = Rules.Apply(revised, approve with { Version = 4 }, reviewer, Now)!;
        Assert.Equal("approved", done.Status);
        Assert.Equal("E1", done.History[1].Note);
        Assert.Equal("E2", done.History[3].Note);
        Assert.Equal(reviewer, done.History[4].Actor);
    }

    [Fact]
    public void TreatmentAndAcceptanceHaveSeparateOwnersAndDeadlines()
    {
        var reviewer = Guid.NewGuid();
        var create = new Change("C1", 0, "create", "Access", "Review", Today, RiskCode: "r1", Reviewer: reviewer);
        Assert.Null(Rules.Apply(null, create with { Reviewer = Actor }, Actor, Now));
        var start = Rules.Apply(null, create, Actor, Now)!;
        Assert.Equal("R1", start.RiskCode);
        var request = new Change("C1", 1, "request", "Exception", Due: Today.AddDays(5));
        Assert.Null(Rules.Apply(start, request with { Due = Today.AddYears(2) }, Actor, Now));
        var waiting = Rules.Apply(start, request, Actor, Now)!;
        var accept = new Change("C1", 2, "accept", "Limited exposure");
        Assert.Null(Rules.Apply(waiting, accept, Actor, Now));
        Assert.Null(Rules.Apply(waiting, accept, reviewer, Now.AddDays(5)));
        var accepted = Rules.Apply(waiting, accept, reviewer, Now)!;
        Assert.Equal(request.Due, accepted.AcceptedUntil);
        Assert.Equal("open", accepted.Status);
        var plan = new Change("C1", 3, "plan", "Rotate keys", Due: Today);
        Assert.Null(Rules.Apply(accepted, plan, reviewer, Now));
        var planned = Rules.Apply(accepted, plan, Actor, Now)!;
        Assert.Equal(Actor, planned.History[^1].AssignedTo);
        var done = Rules.Apply(planned, new Change("C1", 4, "complete", "Rotated"), Actor, Now)!;
        Assert.Equal(Today, done.TaskDue);
        Assert.Null(Rules.Apply(done, new Change("C1", 5, "verify", "OK"), Actor, Now));
        Assert.Null(Rules.Apply(done, new Change("C1", 5, "verify", "OK"), reviewer, Now)!.TaskDue);
        Assert.Null(Rules.Apply(done, new Change("C1", 5, "exclude"), reviewer, Now));
        Assert.False(Rules.Apply(done, new Change("C1", 5, "exclude", "Retired"), reviewer, Now)!.Applicable);
    }

    [Fact]
    public void RenewalPreservesEvidenceAndRejectsReplayedDecisions()
    {
        var reviewer = Guid.NewGuid();
        var start = Rules.Apply(null, new Change("C1", 0, "create", "A", "B", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now);
        var pending = Rules.Apply(start, new Change("C1", 1, "submit", "E1"), Actor, Now);
        var approval = new Change("C1", 2, "approve");
        var approved = Rules.Apply(pending, approval, reviewer, Now);
        var renewed = Rules.Apply(approved, new Change("C1", 3, "renew", Due: Today.AddDays(4)), Actor, Now)!;
        Assert.Equal("open", renewed.Status);
        Assert.Equal("E1", renewed.History[1].Note);
        var resubmitted = Rules.Apply(renewed, new Change("C1", 4, "submit", "E2"), Actor, Now);
        Assert.Null(Rules.Apply(resubmitted, approval, reviewer, Now));
        Assert.Equal("approved", Rules.Apply(resubmitted, approval with { Version = 5 }, reviewer, Now)!.Status);
    }

    [Fact]
    public void ReassignmentCannotPromoteSubmitterToReviewer()
    {
        var reviewer = Guid.NewGuid();
        var start = Rules.Apply(null, new Change("C1", 0, "create", "Access", "Review", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now);
        var pending = Rules.Apply(start, new Change("C1", 1, "submit", "E1"), Actor, Now);
        var assign = new Change("C1", 2, "assign", "Rotation", Owner: Guid.NewGuid(), Reviewer: Actor);
        Assert.Null(Rules.Apply(pending, assign, Actor, Now));
        var reopened = Rules.Apply(pending, assign with { Reviewer = reviewer }, Actor, Now)!;
        Assert.Equal("open", reopened.Status);
        Assert.Null(Rules.Apply(reopened, new Change("C1", 3, "approve"), reviewer, Now));
        Assert.Equal(assign.Owner, reopened.History[^1].AssignedTo);
    }

    [Fact]
    public void DecisionReferencesSubmissionAcrossLongRunningRemediation()
    {
        var reviewer = Guid.NewGuid();
        var start = Rules.Apply(null, new Change("C1", 0, "create", "Risk", "Control", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now);
        var pending = Rules.Apply(start, new Change("C1", 1, "submit", "E1"), Actor, Now);
        var current = Rules.Apply(pending, new Change("C1", 2, "plan", "Repair", Due: Today), Actor, Now);
        for (int version = 3; version < 25; version++)
            current = Rules.Apply(current, new Change("C1", version, "progress", "Progress"), Actor, Now);
        var approved = Rules.Apply(current, new Change("C1", 25, "approve"), reviewer, Now)!;
        Assert.Equal(2, approved.History[^1].EvidenceRevision);
        Assert.DoesNotContain(approved.History, x => x.Action == "submit");
        var renewed = Rules.Apply(approved, new Change("C1", 26, "renew", Due: Today.AddDays(1)), Actor, Now)!;
        Assert.Null(renewed.EvidenceRevision);
    }

    [Fact]
    public void RevisionContinuesBeyondFiveHundredWithBoundedLatestPage()
    {
        var reviewer = Guid.NewGuid();
        var state = Rules.Apply(null, new Change("C1", 0, "create", "Access", "Review", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now)!;
        for (int i = 1; i <= 500; i++)
            state = Rules.Apply(state, new Change("C1", i, "applicable", "Reviewed"), reviewer, Now)!;
        Assert.Equal(501, state.Revision);
        Assert.Equal(20, state.History.Count);
    }

    [Theory]
    [InlineData("=1+1", "\"'=1+1\"")]
    [InlineData("  @x", "\"'  @x\"")]
    [InlineData("غيل,\"أ\"", "\"غيل,\"\"أ\"\"\"")]
    [InlineData("see HTTPS://example.invalid/a?token=sample", "\"[redacted]\"")]
    [InlineData("رابط www.example.invalid", "\"[redacted]\"")]
    [InlineData(@"\\server\private", "\"[redacted]\"")]
    public void ExportEscapesText(string input, string expected) => Assert.Equal(expected, Report.Cell(input));

    [Fact]
    public void PlanVerificationAndReturnKeepTheirOwnDeadlines()
    {
        var reviewer = Guid.NewGuid();
        var planDue = Today.AddDays(8);
        var state = Rules.Apply(null, new Change("C1", 0, "create", "Risk", "Control", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 1, "plan", "Rotate keys", Due: planDue), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 2, "complete", "Rotated"), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 3, "submit", "E1"), Actor, Now);
        var returned = Rules.Apply(state, new Change("C1", 4, "return", "Missing date", Due: Today), reviewer, Now)!;
        Assert.True(returned.AwaitingVerification);
        Assert.Equal(planDue, returned.TaskDue);
        Assert.Equal(Today, returned.History[^1].Due);

        var revised = Rules.Apply(returned, new Change("C1", 5, "submit", "E2"), Actor, Now);
        var approved = Rules.Apply(revised, new Change("C1", 6, "approve"), reviewer, Now)!;
        Assert.True(approved.AwaitingVerification);
        Assert.Equal(planDue, approved.TaskDue);
        Assert.Null(approved.ReturnDue);

        var verified = Rules.Apply(returned, new Change("C1", 5, "verify", "Checked keys"), reviewer, Now)!;
        Assert.Equal("Missing date", verified.Task);
        Assert.Equal(Today, verified.TaskDue);
        Assert.False(verified.AwaitingVerification);
        var completed = Rules.Apply(verified, new Change("C1", 6, "complete", "Updated"), Actor, Now);
        var checkedReturn = Rules.Apply(completed, new Change("C1", 7, "verify", "Checked date"), reviewer, Now)!;
        Assert.Null(checkedReturn.TaskDue);
        Assert.Null(checkedReturn.ReturnDue);
        var resubmitted = Rules.Apply(checkedReturn, new Change("C1", 8, "submit", "E2"), Actor, Now)!;
        Assert.False(resubmitted.AwaitingVerification);
    }

    [Fact]
    public void EvidenceApprovalDoesNotCompleteAnIndependentPlan()
    {
        var reviewer = Guid.NewGuid();
        var state = Rules.Apply(null, new Change("C1", 0, "create", "Access", "Review", Today, RiskCode: "R1", Reviewer: reviewer), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 1, "plan", "Rotate keys", Due: Today), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 2, "submit", "E1"), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 3, "return", "Missing date", Due: Today.AddDays(3)), reviewer, Now);
        Assert.Equal("Missing date", state!.ReturnReason);
        state = Rules.Apply(state, new Change("C1", 4, "submit", "E2"), Actor, Now);
        state = Rules.Apply(state, new Change("C1", 5, "approve"), reviewer, Now);
        Assert.Equal("Rotate keys", state!.Task);
        Assert.Equal(Today, state.TaskDue);
        Assert.False(state.AwaitingVerification);
        Assert.Null(state.ReturnReason);
    }
}
