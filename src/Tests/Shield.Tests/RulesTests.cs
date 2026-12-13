using GhaylShield.Modules.Shield.Contracts.v1;
using GhaylShield.Modules.Shield.Features.v1;
using Xunit;

namespace Shield.Tests;

public sealed class RulesTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 6, 9, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 10);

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
        var start = Rules.Apply(null, new Change("C1", 0, "create", "Access", "Review", Today), Actor, Now)!;
        var submit = new Change("C1", 1, "submit", "E1");
        Assert.Null(Rules.Apply(start, submit, reviewer, Now));
        Assert.Null(Rules.Apply(start, submit with { Text = "https://example.test" }, Actor, Now));
        var pending = Rules.Apply(start, submit, Actor, Now)!;
        var approve = new Change("C1", 2, "approve");
        Assert.Null(Rules.Apply(pending, approve, Actor, Now));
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
}
