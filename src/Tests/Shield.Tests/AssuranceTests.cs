using System.Text;
using System.Text.Json;
using GhaylShield.Modules.Shield.Contracts.v1;
using GhaylShield.Modules.Shield.Features.v1;
using Xunit;

namespace Shield.Tests;

public sealed class AssuranceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Reviewer = Guid.NewGuid();
    private static readonly Guid Unit = Guid.NewGuid();
    private static Document Start() => Rules.Apply(null,
        new Change("C1", 0, "create", "Risk", "Control", Rules.Today(Now), Unit, "R1", Reviewer), Owner, Now)!;

    [Fact]
    public void ImportRejectsExpiredGrantsUntrustedDataAndReplay()
    {
        var authorize = new Change("C1", 1, "authorizeSource", Due: Rules.Today(Now).AddDays(1),
            Source: "QA", Authorization: "REF", Confirmed: true);
        Assert.Null(Rules.Apply(Start(), authorize with { Confirmed = false }, Reviewer, Now));
        var granted = Rules.Apply(Start(), authorize, Reviewer, Now)!;
        static Change Import(string json) => new("C1", 2, "collect", UnitId: Unit,
            Manifest: Convert.ToBase64String(Encoding.UTF8.GetBytes(json)));
        var json = JsonSerializer.Serialize(new
        {
            source = "QA", unitId = Unit, control = "C1", reference = "R1", capturedAt = Now, passed = 1, total = 2
        });
        var action = Import(json);
        Assert.Null(Rules.Apply(granted, action, Owner, Now.AddDays(1)));
        Assert.Null(Rules.Apply(granted, action, Reviewer, Now));
        Assert.Null(Rules.Apply(granted, action with { Manifest = "invalid" }, Owner, Now));
        Assert.Null(Rules.Apply(granted, Import(new string('a', 4097)), Owner, Now));
        foreach (var invalid in new[]
        {
            json.Replace("QA", "OTHER", StringComparison.Ordinal),
            json.Replace("C1", "C2", StringComparison.Ordinal),
            json.Replace("2026-06-10", "2026-06-09", StringComparison.Ordinal),
            json.Replace("2026-06-10", "2026-06-11", StringComparison.Ordinal),
            json.Replace("\"total\":2", "\"total\":0", StringComparison.Ordinal),
            json.Replace("{", "{\"total\":3,", StringComparison.Ordinal),
            json.Replace("{", "{\"url\":\"https://invalid.example/\",", StringComparison.Ordinal)
        }) Assert.Null(Rules.Apply(granted, Import(invalid), Owner, Now));
        var submitted = Rules.Apply(granted, action, Owner, Now)!;
        Assert.Equal("pending", submitted.Status);
        Assert.Equal(3, submitted.Receipt!.Revision);
        Assert.Equal(1, submitted.Receipt.Passed);
        var returned = Rules.Apply(submitted, new Change("C1", 3, "return", "Revise"), Reviewer, Now)!;
        Assert.Null(Rules.Apply(returned, action with { Version = 4 }, Owner, Now));
    }

    [Fact]
    public void VendorAssessmentCannotBeClearedBySubmitterOrAfterExpiry()
    {
        var proposal = new Change("C1", 1, "assessVendor", "Limited access", Due: Rules.Today(Now).AddDays(1),
            Vendor: "V1", Reference: "E1", Exposure: "limited");
        Assert.Null(Rules.Apply(Start(), proposal with { Exposure = "other" }, Owner, Now));
        var waiting = Rules.Apply(Start(), proposal, Owner, Now)!;
        Assert.Null(Rules.Apply(waiting, new Change("C1", 2, "assign", "Rotate", Owner: Guid.NewGuid(), Reviewer: Owner), Owner, Now));
        var clear = new Change("C1", 2, "clearVendor", "Checked");
        Assert.Null(Rules.Apply(waiting, clear, Owner, Now));
        Assert.Null(Rules.Apply(waiting, clear, Reviewer, Now.AddDays(1)));
        var flagged = Rules.Apply(waiting, clear with { Action = "flagVendor" }, Reviewer, Now.AddDays(1))!;
        Assert.Equal("flagged", flagged.Vendor!.State);
        Assert.Equal("open", flagged.Status);
        Assert.Null(flagged.AcceptedUntil);
    }
}
