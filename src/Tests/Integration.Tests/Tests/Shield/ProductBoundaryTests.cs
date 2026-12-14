using GhaylShield.Modules.Auditing.Contracts;
using GhaylShield.Modules.Auditing.Persistence;
using Integration.Tests.Tests.Auditing;
using static Integration.Tests.Infrastructure.OrganizationScenario;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Modules.Identity.Domain;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using System.Text.Json;

namespace Integration.Tests.Tests.Shield;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class ProductBoundaryTests(GhaylWebApplicationFactory factory, ITestOutputHelper output)
{
    private const string Route = "/api/v1/shield/records";
    private readonly AuthHelper _auth = new(factory);

    [Fact]
    public async Task AnonymousCannotReadOrWrite()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        await AssertDeniedAsync(client, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TenantAndRoleBoundariesPersistAcrossRequests()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        await AssertDeniedAsync(root, HttpStatusCode.Forbidden);
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string tenantId = $"first-{suffix}";
        using var first = await ProvisionAsync(root, tenantId);
        using var second = await ProvisionAsync(root, $"other-{suffix}");
        var unitId = await UnitAsync(first, await TypeAsync(first));
        var hidden = await UnitAsync(first, await TypeAsync(first));
        var otherUnit = await UnitAsync(second, await TypeAsync(second));
        var (basicClient, _) = await MemberAsync(first, tenantId, grant: false);
        using var basic = basicClient;
        var (reviewClient, reviewerId) = await MemberAsync(first, tenantId, grant: true);
        using var reviewer = reviewClient;
        var (secondClient, secondId) = await MemberAsync(second, $"other-{suffix}", grant: true);
        using var otherReviewer = secondClient;
        await GrantAsync(first, unitId, reviewerId);
        await GrantAsync(second, otherUnit, secondId);

        using var created = await first.PostAsJsonAsync(Route, NewRecord("Muscat", unitId, reviewerId));
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        await AssertDeniedAsync(basic, HttpStatusCode.Forbidden);
        using var foreign = JsonDocument.Parse(await second.GetStringAsync(Route));
        foreign.RootElement.GetProperty("items").GetArrayLength().ShouldBe(0);

        using var foreignWrite = await second.PostAsJsonAsync(Route, new { unitId, code = "P1", version = 1, action = "submit", text = "FOREIGN" });
        foreignWrite.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var sameCode = await second.PostAsJsonAsync(Route, NewRecord("Dhofar", otherUnit, secondId));
        sameCode.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var reloaded = await _auth.CreateAuthenticatedClientAsync(
            $"{tenantId}-admin@tenant.com", TestConstants.DefaultPassword, tenantId);
        var own = await reloaded.GetStringAsync(Route);
        own.ShouldContain("Muscat");
        own.ShouldNotContain("Dhofar");
        var other = await second.GetStringAsync(Route);
        other.ShouldContain("Dhofar");
        other.ShouldNotContain("Muscat");
        using var denied = await reviewer.PostAsJsonAsync(Route, NewRecord("Hidden", hidden, reviewerId));
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var absent = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?unitId={hidden}"));
        absent.RootElement.GetProperty("total").GetInt32().ShouldBe(0);
        using var evidence = await first.PostAsJsonAsync(Route,
            new { unitId, code = "P1", version = 1, action = "submit", text = "EV-1" });
        evidence.StatusCode.ShouldBe(HttpStatusCode.OK);
        var approval = new { unitId, code = "P1", version = 2, action = "approve" };
        using var self = await reloaded.PostAsJsonAsync(Route, approval);
        self.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        using var returned = await reviewer.PostAsJsonAsync(Route,
            new { unitId, code = "P1", version = 2, action = "return", text = "Missing date" });
        returned.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var revised = await first.PostAsJsonAsync(Route,
            new { unitId, code = "P1", version = 3, action = "submit", text = "EV-2" });
        revised.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var stale = await reviewer.PostAsJsonAsync(Route, approval);
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var decision = new { unitId, code = "P1", version = 4, action = "approve" };
        var writes = await Task.WhenAll(reviewer.PostAsJsonAsync(Route, decision),
            reviewer.PostAsJsonAsync(Route, new { unitId, code = "P1", version = 4, action = "return", text = "Revise" }));
        writes.Count(x => x.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        writes.Count(x => x.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        var approved = writes[0].StatusCode == HttpStatusCode.OK;
        foreach (var response in writes) response.Dispose();
        using var late = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?overdue=true&risk=r1"));
        late.RootElement.GetProperty("overdueCount").GetInt32().ShouldBe(approved ? 0 : 1);
        using var state = JsonDocument.Parse(await reloaded.GetStringAsync(Route));
        var result = state.RootElement.GetProperty("items")[0].GetProperty("data");
        result.GetProperty("status").GetString().ShouldBe(approved ? "approved" : "returned");
        result.GetProperty("history").GetArrayLength().ShouldBe(5);
        var history = await reviewer.GetStringAsync($"{Route}?code=P1&unitId={unitId}&before=6");
        history.ShouldContain("EV-1");
        history.ShouldContain("EV-2");
        (await second.GetStringAsync($"{Route}?code=P1&unitId={unitId}&before=6")).ShouldBe("[]");
        using var exclusion = await reviewer.PostAsJsonAsync(Route,
            new { unitId, code = "P1", action = "exclude", version = 5, text = "Retired" });
        exclusion.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var linked = await first.PostAsJsonAsync(Route, new { unitId, reviewer = reviewerId, code = "P2",
            riskCode = "R1", version = 0, action = "create", text = "Muscat", control = "Review", due = "2026-06-09" });
        linked.StatusCode.ShouldBe(HttpStatusCode.OK);
        var csv = await reviewer.GetStringAsync($"{Route}?risk=R1&export=true");
        csv.ShouldContain("Retired");
        csv.ShouldContain("P2");
        csv.ShouldNotContain("Dhofar");
        csv.ShouldNotContain("EV-2");
        (await reviewer.GetStringAsync($"{Route}?unitId={hidden}&export=true")).ShouldNotContain("Muscat");
    }

    [Fact]
    public async Task ScopedQueueHistoryAndRevocation()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenant = $"scope-{Guid.NewGuid():N}"[..14];
        using var admin = await ProvisionAsync(root, tenant);
        var type = await TypeAsync(admin);
        var unitId = await UnitAsync(admin, type);
        var otherUnit = await UnitAsync(admin, type);
        var (client, reviewerId) = await MemberAsync(admin, tenant, grant: true);
        using var reviewer = client;
        var grant = await GrantAsync(admin, unitId, reviewerId);
        var (otherClient, otherId) = await MemberAsync(admin, tenant, grant: true);
        using var other = otherClient;
        await GrantAsync(admin, otherUnit, otherId);
        using var hidden = await admin.PostAsJsonAsync(Route, NewRecord("Private", otherUnit, otherId));
        hidden.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var inactive = await admin.PostAsJsonAsync(Route, NewRecord("Forbidden", unitId, otherId));
        inactive.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(4)).DateTime);
        for (int i = 0; i <= 20; i++)
        {
            using var created = await admin.PostAsJsonAsync(Route, new
            {
                unitId, code = $"C{i:D2}", riskCode = "R1", reviewer = reviewerId, version = 0,
                action = "create", text = "Access", control = "Quarterly audit", due = i == 20 ? today.AddDays(-1) : today
            });
            created.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        using var pendingReview = await admin.PostAsJsonAsync(Route,
            new { unitId, code = "C20", action = "submit", text = "PAGE-TWO", version = 1 });
        pendingReview.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var pageTwo = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?page=2"));
        pageTwo.RootElement.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("C20");
        using var queue = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?overdue=true"));
        queue.RootElement.GetProperty("total").GetInt32().ShouldBe(21);
        queue.RootElement.GetProperty("overdueCount").GetInt32().ShouldBe(1);
        queue.RootElement.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("C20");
        var report = await reviewer.GetStringAsync($"{Route}?export=true");
        report.ShouldNotContain("Private");
        report.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(22);

        async Task ChangeAsync(HttpClient user, int version, string action, string text, DateOnly? due = null)
        {
            using var response = await user.PostAsJsonAsync(Route, new { unitId, version, action, text, code = "C00", due });
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        async Task CheckAssignmentsAsync(bool includesPrimary)
        {
            using var mine = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?mine=true"));
            var codes = mine.RootElement.GetProperty("items").EnumerateArray()
                .Select(row => row.GetProperty("code").GetString()).ToArray();
            mine.RootElement.GetProperty("assignedCount").GetInt32().ShouldBe(includesPrimary ? 2 : 1);
            string.Join(",", codes).ShouldBe(includesPrimary ? "C00,C20" : "C20");
        }

        await ChangeAsync(admin, 1, "request", "Temporary exception", today.AddDays(30));
        await CheckAssignmentsAsync(true);
        await ChangeAsync(reviewer, 2, "accept", "Compensating control");
        await ChangeAsync(admin, 3, "plan", "Remove access", today);
        await ChangeAsync(admin, 4, "progress", "In progress");
        await ChangeAsync(admin, 5, "complete", "Removed");
        await CheckAssignmentsAsync(true);
        await ChangeAsync(reviewer, 6, "verify", "Checked");
        await CheckAssignmentsAsync(false);
        await ChangeAsync(admin, 7, "submit", "E1");
        await CheckAssignmentsAsync(true);
        await ChangeAsync(reviewer, 8, "approve", "");
        await ChangeAsync(admin, 9, "renew", "", today.AddDays(10));
        for (int version = 10; version <= 500; version++)
            await ChangeAsync(reviewer, version, version % 2 == 0 ? "exclude" : "applicable", $"Reason {version}");
        var older = await reviewer.GetStringAsync($"{Route}?unitId={unitId}&code=C00&before=21");
        older.ShouldContain("E1");
        older.ShouldContain("Reason 19");
        var durations = new List<double>();
        for (int i = 0; i < 20; i++)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var page = await reviewer.GetStringAsync($"{Route}?risk=R1");
            durations.Add(timer.Elapsed.TotalMilliseconds);
            page.ShouldContain("Reason 500");
            page.ShouldNotContain("Private");
        }
        durations.Sort();
        output.WriteLine($"20 sequential authorized reads, 21 controls, 501 events on C00. p50 {durations[9]:F1} ms, p95 {durations[18]:F1} ms.");
        if (Environment.GetEnvironmentVariable("SHIELD_SCOPED_LOAD") == "1")
            await MeasureScopedReadsAsync(reviewer, other, unitId, otherUnit);
        using var cleared = await reviewer.PostAsJsonAsync(Route, new { unitId, code = "C20", action = "approve", version = 2 });
        cleared.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var afterApproval = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?overdue=true"));
        afterApproval.RootElement.GetProperty("overdueCount").GetInt32().ShouldBe(0);
        using var revoked = await admin.PostAsync($"/api/v1/organizations/units/{unitId}/grants/{grant}/revoke", null);
        revoked.EnsureSuccessStatusCode();
        (await reviewer.GetStringAsync($"{Route}?export=true")).ShouldNotContain("C00");
        (await reviewer.GetStringAsync($"{Route}?remediation=active&export=true")).ShouldNotContain("C00");
        (await reviewer.GetStringAsync($"{Route}?unitId={unitId}&code=C00&before=21")).ShouldBe("[]");
        using var write = await reviewer.PostAsJsonAsync(Route, new { unitId, code = "C00", version = 501, action = "exclude", text = "Denied" });
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ViewOnlyAndImpersonatedManagersCannotMutate()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenant = $"view-{Guid.NewGuid():N}"[..14];
        using var admin = await ProvisionAsync(root, tenant);
        var unitId = await UnitAsync(admin, await TypeAsync(admin));
        var (readerClient, readerId) = await MemberAsync(admin, tenant, grant: true, viewOnly: true);
        using var reader = readerClient;
        await PostIdAsync(admin, $"units/{unitId}/grants", new
        {
            id = unitId, userId = readerId, permission = "Permissions.Shield.Records.View",
            validFromUtc = DateTimeOffset.UtcNow.AddMinutes(-1)
        });
        using var view = await reader.GetAsync(Route);
        view.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var denied = await reader.PostAsJsonAsync(Route, NewRecord("Read-only", unitId, readerId));
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var profile = JsonDocument.Parse(await admin.GetStringAsync($"{TestConstants.IdentityBasePath}/profile"));
        using var start = await root.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/impersonation/start", new
        {
            targetUserId = profile.RootElement.GetProperty("id").GetString(), targetTenantId = tenant,
            reason = "Verify denied Shield mutations", durationMinutes = 15
        });
        start.EnsureSuccessStatusCode();
        using var session = JsonDocument.Parse(await start.Content.ReadAsStringAsync());
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            session.RootElement.GetProperty("accessToken").GetString());
        client.DefaultRequestHeaders.Add("tenant", tenant);
        using var change = await client.PostAsJsonAsync(Route, NewRecord("Impersonated", unitId, readerId));
        change.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var download = await client.GetAsync($"{Route}?export=true");
        download.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ReassignmentAndLinkedRiskStayWithinUnit()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenant = $"roles-{Guid.NewGuid():N}"[..14];
        using var admin = await ProvisionAsync(root, tenant);
        var type = await TypeAsync(admin);
        var unitId = await UnitAsync(admin, type);
        var hidden = await UnitAsync(admin, type);
        var (first, ownerId) = await MemberAsync(admin, tenant, true);
        var (second, reviewerId) = await MemberAsync(admin, tenant, true);
        var (third, managerId) = await MemberAsync(admin, tenant, true);
        var (fourth, otherId) = await MemberAsync(admin, tenant, true);
        using var owner = first;
        using var reviewer = second;
        using var manager = third;
        using var other = fourth;
        foreach (var id in new[] { ownerId, reviewerId, managerId })
            await GrantAsync(admin, unitId, id);
        await GrantAsync(admin, hidden, otherId);

        static async Task PostAsync(HttpClient user, object data, HttpStatusCode expected = HttpStatusCode.OK)
        {
            using var response = await user.PostAsJsonAsync(Route, data);
            response.StatusCode.ShouldBe(expected);
        }
        const HttpStatusCode invalid = HttpStatusCode.UnprocessableEntity;
        await PostAsync(owner, NewRecord("Restricted", unitId, ownerId), invalid);
        var viewOnlyGrant = await PostIdAsync(admin, $"units/{hidden}/grants", new
        {
            id = hidden, userId = managerId, permission = "Permissions.Shield.Records.View",
            validFromUtc = DateTimeOffset.UtcNow.AddMinutes(-1)
        });
        using var scope = JsonDocument.Parse(await manager.GetStringAsync(Route));
        var units = scope.RootElement.GetProperty("units").EnumerateArray()
            .ToDictionary(x => x.GetProperty("id").GetGuid(), x => x.GetProperty("canManage").GetBoolean());
        units[unitId].ShouldBeTrue();
        units[hidden].ShouldBeFalse();
        await PostAsync(manager, NewRecord("Restricted", hidden, otherId), HttpStatusCode.Forbidden);
        using var revoked = await admin.PostAsync($"/api/v1/organizations/units/{hidden}/grants/{viewOnlyGrant}/revoke", null);
        revoked.EnsureSuccessStatusCode();
        var duplicate = await Task.WhenAll(owner.PostAsJsonAsync(Route, NewRecord("Access", unitId, reviewerId)),
            owner.PostAsJsonAsync(Route, NewRecord("Access", unitId, reviewerId)));
        duplicate.Count(x => x.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        duplicate.Count(x => x.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        foreach (var response in duplicate) response.Dispose();
        await PostAsync(admin, NewRecord("Private", hidden, otherId));
        await PostAsync(owner, new { unitId, code = "P2", riskCode = "R1", action = "create", version = 0,
            reviewer = reviewerId, text = "Access", control = "Review", due = "2026-06-09" });
        using var linked = JsonDocument.Parse(await owner.GetStringAsync($"{Route}?risk=R1"));
        linked.RootElement.GetProperty("total").GetInt32().ShouldBe(2);
        foreach (var row in linked.RootElement.GetProperty("items").EnumerateArray())
        {
            row.GetProperty("primaryCode").GetString().ShouldBe("P1");
            row.GetProperty("unitId").GetGuid().ShouldBe(unitId);
        }
        (await other.GetStringAsync($"{Route}?unitId={unitId}&code=P1&before=2")).ShouldBe("[]");
        await PostAsync(other, new { unitId, code = "P1", action = "submit", version = 1, text = "E1" }, HttpStatusCode.Forbidden);
        object Submit(string text, int version = 1) => new { unitId, code = "P1", action = "submit", version, text };
        await PostAsync(manager, Submit("E1"), invalid);
        await PostAsync(owner, Submit("https://example.invalid/private"), invalid);
        await PostAsync(owner, Submit("E1"));
        var decision = new { unitId, code = "P1", version = 2, action = "approve" };
        await PostAsync(manager, decision, invalid);
        await PostAsync(owner, decision, invalid);
        object Assign(Guid owner, Guid reviewer) => new { unitId, code = "P1", version = 2, action = "assign", owner, reviewer, text = "Transfer" };
        await PostAsync(owner, Assign(otherId, reviewerId), invalid);
        await PostAsync(owner, Assign(managerId, ownerId), invalid);
        await PostAsync(owner, Assign(managerId, reviewerId));
        await PostAsync(reviewer, decision, HttpStatusCode.Conflict);
        await PostAsync(owner, Submit("E2", 3), invalid);
        using var opened = JsonDocument.Parse(await manager.GetStringAsync($"{Route}?status=open&owner={managerId}"));
        opened.RootElement.GetProperty("total").GetInt32().ShouldBe(1);
        await PostAsync(manager, Submit("E2", 3));
        await PostAsync(owner, new { unitId, code = "P1", version = 4, action = "approve" }, invalid);
        await PostAsync(reviewer, new { unitId, code = "P1", version = 4, action = "approve" });
        using var visible = JsonDocument.Parse(await other.GetStringAsync($"{Route}?risk=R1"));
        visible.RootElement.GetProperty("total").GetInt32().ShouldBe(1);
        visible.RootElement.GetProperty("items")[0].GetProperty("version").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task ReturnReplayExpiryAndReportAudit()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenant = $"cycle-{Guid.NewGuid():N}"[..14];
        using var owner = await ProvisionAsync(root, tenant);
        var unitId = await UnitAsync(owner, await TypeAsync(owner));
        var (client, reviewerId) = await MemberAsync(owner, tenant, true);
        using var reviewer = client;
        await GrantAsync(owner, unitId, reviewerId);
        using var created = await owner.PostAsJsonAsync(Route, NewRecord("Access https://example.invalid/private", unitId, reviewerId));
        created.EnsureSuccessStatusCode();
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(4)).DateTime);
        var future = today.AddDays(14);
        async Task Send(HttpClient user, int version, string action, string text = "", DateOnly? due = null,
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            using var response = await user.PostAsJsonAsync(Route, new { unitId, code = "P1", version, action, text, due });
            response.StatusCode.ShouldBe(expected);
        }
        async Task<JsonElement> Page(string filter = "")
        {
            using var json = JsonDocument.Parse(await owner.GetStringAsync($"{Route}?unitId={unitId}&{filter}"));
            return json.RootElement.Clone();
        }

        const HttpStatusCode invalid = HttpStatusCode.UnprocessableEntity;
        await Send(owner, 1, "submit", "EV-007");
        await Send(reviewer, 2, "return", "  ", expected: invalid);
        await Send(reviewer, 2, "return", "Missing date");
        await Send(reviewer, 2, "return", "Missing date", expected: HttpStatusCode.Conflict);
        (await Page("overdue=true&mine=true")).GetProperty("items").GetArrayLength().ShouldBe(1);
        (await Page("remediation=late&mine=true")).GetProperty("total").GetInt32().ShouldBe(1);
        (await Page("remediation=week")).GetProperty("total").GetInt32().ShouldBe(0);
        await Send(owner, 3, "submit", "EV-008");
        var pending = (await Page()).GetProperty("items")[0].GetProperty("data");
        pending.GetProperty("returnRevision").GetInt32().ShouldBe(3);
        pending.GetProperty("awaitingVerification").GetBoolean().ShouldBeTrue();
        await Send(reviewer, 4, "approve");
        (await Page()).GetProperty("overdueCount").GetInt32().ShouldBe(0);
        await Send(reviewer, 5, "exclude", "", expected: invalid);
        const string reason = "قرار \"مؤقت\"";
        await Send(reviewer, 5, "exclude", reason);
        var csv = await reviewer.GetStringAsync($"{Route}?unitId={unitId}&status=approved&export=true");
        csv.ShouldContain("قرار \"\"مؤقت\"\"");
        csv.ShouldNotContain("EV-007");
        csv.ShouldNotContain("example.invalid");
        await Send(reviewer, 6, "applicable", "Restored");
        await Send(owner, 7, "request", "Limited", future);
        (await Page("acceptance=active")).GetProperty("total").GetInt32().ShouldBe(0);
        await Send(owner, 8, "accept", "Self", expected: invalid);
        await Send(reviewer, 8, "accept", "Approved", null);
        await Send(owner, 9, "renew", due: future);
        await Send(reviewer, 10, "approve", expected: invalid);
        (await Page()).GetProperty("overdueCount").GetInt32().ShouldBe(0);
        var history = (await Page()).GetProperty("items")[0].GetProperty("data").GetProperty("history");
        history.GetArrayLength().ShouldBe(10);
        history[5].GetProperty("note").GetString().ShouldBe(reason);
        history.EnumerateArray().Count(x => x.GetProperty("action").GetString() == "return").ShouldBe(1);

        history[2].GetProperty("evidenceRevision").GetInt32().ShouldBe(2);
        history[4].GetProperty("evidenceRevision").GetInt32().ShouldBe(4);
        await Send(owner, 10, "submit", "EV-009");
        await Send(reviewer, 11, "approve");
        using var linked = await owner.PostAsJsonAsync(Route, new
        {
            unitId, reviewer = reviewerId, code = "P2", riskCode = "R1", version = 0,
            action = "create", text = "Access https://example.invalid/private", control = "Linked", due = future
        });
        linked.EnsureSuccessStatusCode();
        (await Page("mine=true&overdue=true")).GetProperty("items").GetArrayLength().ShouldBe(0);

        (await Page("acceptance=active")).GetProperty("total").GetInt32().ShouldBe(1);
        (await Page("acceptance=month")).GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("P1");
        (await Page("acceptance=expired")).GetProperty("total").GetInt32().ShouldBe(0);
        (await Page("acceptance=active&code=P2")).GetProperty("total").GetInt32().ShouldBe(0);
        using var invalidFilter = await owner.GetAsync($"{Route}?acceptance=unknown");
        invalidFilter.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var upcoming = await reviewer.GetStringAsync($"{Route}?unitId={unitId}&acceptance=month&export=true");
        upcoming.ShouldContain("P1");
        upcoming.ShouldNotContain("P2");

        // Age only the synthetic risk projection on the disposable test database.
        var connectionString = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<
            GhaylShield.Framework.Shared.Persistence.DatabaseOptions>>().Value.ConnectionString;
        await using var connection = new Npgsql.NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var audit = new Npgsql.NpgsqlCommand("""
            SELECT count(*) FROM shield."Downloads"
            WHERE "TenantId" = $1 AND "Actor" = $2 AND "Rows" = 1
              AND "Filters"::jsonb->>'status' = 'approved'
            """, connection);
        audit.Parameters.AddWithValue(tenant);
        audit.Parameters.AddWithValue(reviewerId);
        (await audit.ExecuteScalarAsync()).ShouldBe(1L);
        audit.CommandText = """
            SELECT count(*) FROM shield."Downloads"
            WHERE "TenantId" = $1 AND "Actor" = $2 AND "Rows" = 1
              AND "Filters"::jsonb->>'acceptance' = 'month'
            """;
        (await audit.ExecuteScalarAsync()).ShouldBe(1L);
        await using var expire = new Npgsql.NpgsqlCommand("""
            UPDATE shield."Risks" SET "AcceptedUntil" = $1
            WHERE "TenantId" = $2 AND "UnitId" = $3 AND "RiskCode" = 'R1' AND "AcceptedUntil" = $4
            """, connection);
        expire.Parameters.AddWithValue(today);
        expire.Parameters.AddWithValue(tenant);
        expire.Parameters.AddWithValue(unitId);
        expire.Parameters.AddWithValue(future);
        (await expire.ExecuteNonQueryAsync()).ShouldBe(1);
        (await Page("overdue=true")).GetProperty("items").GetArrayLength().ShouldBe(1);
        (await Page("acceptance=expired&mine=true")).GetProperty("total").GetInt32().ShouldBe(1);
        (await Page("acceptance=month")).GetProperty("total").GetInt32().ShouldBe(0);
        var assigned = await Page("mine=true&overdue=true");
        assigned.GetProperty("overdueCount").GetInt32().ShouldBe(1);
        assigned.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("P1");
        var expired = await owner.GetStringAsync($"{Route}?mine=true&overdue=true&export=true");
        expired.ShouldContain("P1");
        expired.ShouldNotContain("P2");
        await Send(owner, 12, "request", "Extended controls", future);
        await Send(reviewer, 13, "accept", "Reassessed");
        (await Page("overdue=true")).GetProperty("overdueCount").GetInt32().ShouldBe(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReturnAndPlanKeepSeparateDeadlinesThroughBothCompletionOrders(bool verifyPlanFirst)
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenant = $"plans-{Guid.NewGuid():N}"[..14];
        using var owner = await ProvisionAsync(root, tenant);
        var unitId = await UnitAsync(owner, await TypeAsync(owner));
        var (client, reviewerId) = await MemberAsync(owner, tenant, true);
        using var reviewer = client;
        await GrantAsync(owner, unitId, reviewerId);
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(4)).DateTime);
        var plan = verifyPlanFirst ? today : today.AddDays(5);
        var correction = verifyPlanFirst ? today.AddDays(5) : today;
        using var created = await owner.PostAsJsonAsync(Route, new
        {
            unitId, reviewer = reviewerId, code = "C1", riskCode = "R1", version = 0,
            action = "create", text = "Access", control = "Review", due = today.AddDays(-1)
        });
        created.EnsureSuccessStatusCode();
        int version = 1;
        async Task Send(HttpClient actor, string action, string text, DateOnly? due = null)
        {
            using var result = await actor.PostAsJsonAsync(Route, new { unitId, code = "C1", version, action, text, due });
            result.StatusCode.ShouldBe(HttpStatusCode.OK);
            version++;
        }

        await Send(owner, "plan", "Rotate keys", plan);
        await Send(owner, "complete", "Done");
        await Send(owner, "submit", "EV-007");
        await Send(reviewer, "return", "Missing date", correction);
        var filter = $"{Route}?unitId={unitId}&risk=R1&mine=true&overdue=true";
        using var invalidFilter = await owner.GetAsync(filter + "&remediation=other");
        invalidFilter.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        // A late review and an upcoming action can coexist on the same control.
        using var week = JsonDocument.Parse(await owner.GetStringAsync(filter + "&remediation=week"));
        week.RootElement.GetProperty("total").GetInt32().ShouldBe(1);
        (await owner.GetStringAsync(filter + "&remediation=late&export=true")).ShouldNotContain("Rotate keys");
        var csv = await owner.GetStringAsync(filter + "&export=true");
        (await owner.GetStringAsync(filter + "&remediation=week&export=true")).ShouldBe(csv);
        csv.ShouldContain(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"\"Rotate keys\",\"{plan:yyyy-MM-dd}\""));
        csv.ShouldContain(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"\"5\",\"{correction:yyyy-MM-dd}\",\"Missing date\""));
        csv.ShouldNotContain("EV-007");
        if (verifyPlanFirst) await Send(reviewer, "verify", "Checked");
        await Send(owner, "submit", "EV-008");
        using var pending = JsonDocument.Parse(await owner.GetStringAsync(filter));
        var row = pending.RootElement.GetProperty("items")[0].GetProperty("data");
        row.GetProperty("returnDue").GetString().ShouldBe(correction.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        row.GetProperty("task").GetString().ShouldBe(verifyPlanFirst ? "Missing date" : "Rotate keys");
        await Send(reviewer, "approve", "");
        using var approved = JsonDocument.Parse(await owner.GetStringAsync(Route));
        approved.RootElement.GetProperty("overdueCount").GetInt32().ShouldBe(0);
        approved.RootElement.GetProperty("assignedCount").GetInt32().ShouldBe(verifyPlanFirst ? 0 : 1);
        if (!verifyPlanFirst)
        {
            var report = await owner.GetStringAsync($"{Route}?mine=true&export=true");
            report.ShouldContain("Rotate keys");
            report.ShouldNotContain("Missing date");
            await Send(reviewer, "verify", "Confirmed");
        }
        using var cleared = JsonDocument.Parse(await owner.GetStringAsync($"{Route}?mine=true"));
        cleared.RootElement.GetProperty("total").GetInt32().ShouldBe(0);
        using var resolved = JsonDocument.Parse(await owner.GetStringAsync($"{Route}?remediation=active"));
        resolved.RootElement.GetProperty("total").GetInt32().ShouldBe(0);
        using var history = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?unitId={unitId}&code=C1&before=9"));
        history.RootElement.GetArrayLength().ShouldBe(8);
        history.RootElement[4].GetProperty("evidenceRevision").GetInt32().ShouldBe(4);
        history.RootElement.EnumerateArray().Single(x => x.GetProperty("action").GetString() == "approve")
            .GetProperty("evidenceRevision").GetInt32().ShouldBe(verifyPlanFirst ? 7 : 6);
    }

    [Fact]
    public async Task VendorReviewQueueFiltersBeforePagingAndExportAcrossAuthorizedUnits()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenant = $"vendor-{Guid.NewGuid():N}"[..14];
        using var owner = await ProvisionAsync(root, tenant);
        var type = await TypeAsync(owner);
        var unit = await UnitAsync(owner, type);
        var elsewhere = await UnitAsync(owner, type);
        var (client, reviewerId) = await MemberAsync(owner, tenant, true);
        using var reviewer = client;
        var grant = await GrantAsync(owner, unit, reviewerId);
        var (other, outsiderId) = await MemberAsync(owner, tenant, true);
        using var outsider = other;
        await GrantAsync(owner, elsewhere, outsiderId);

        async Task<JsonElement> Queue(string query)
        {
            using var document = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?vendorReview={query}"));
            return document.RootElement.Clone();
        }
        var today = (await Queue("waiting")).GetProperty("today").Deserialize<DateOnly>();
        async Task Assess(Guid unitId, Guid assigned, string code, int days)
        {
            using var created = await owner.PostAsJsonAsync(Route, new
            {
                unitId, reviewer = assigned, riskCode = "R1", code, version = 0,
                action = "create", text = "Supplier", control = "Quarterly", due = today.AddDays(30)
            });
            created.EnsureSuccessStatusCode();
            using var review = await owner.PostAsJsonAsync(Route, new
            {
                unitId, code, version = 1, action = "assessVendor", text = "Review",
                vendor = "SUP-5", exposure = "limited", reference = "EV-42", due = today.AddDays(days)
            });
            review.EnsureSuccessStatusCode();
        }
        for (int i = 0; i < 21; i++)
            await Assess(unit, reviewerId, $"C{i:D2}", i == 20 ? 7 : 8);
        await Assess(elsewhere, outsiderId, "PRIVATE", 7);
        var second = await Queue("waiting&page=2");
        second.GetProperty("total").GetInt32().ShouldBe(21);
        second.GetProperty("items").GetArrayLength().ShouldBe(1);
        var week = await Queue("week&mine=true");
        week.GetProperty("total").GetInt32().ShouldBe(1);
        week.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("C20");
        (await Queue("week&remediation=active")).GetProperty("total").GetInt32().ShouldBe(0);
        (await Queue("late")).GetProperty("total").GetInt32().ShouldBe(0);
        (await reviewer.GetAsync($"{Route}?vendorReview=other")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await reviewer.GetAsync($"{Route}?vendorReview=waiting&page=100001")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var csv = await reviewer.GetStringAsync($"{Route}?vendorReview=week&export=true");
        csv.ShouldContain("C20");
        csv.ShouldNotContain("C19");
        csv.ShouldNotContain("PRIVATE");

        // Age the current assessment only on this disposable tenant. Its history stays unchanged.
        var connectionString = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<
            GhaylShield.Framework.Shared.Persistence.DatabaseOptions>>().Value.ConnectionString;
        await using var connection = new Npgsql.NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var expire = new Npgsql.NpgsqlCommand("""
            UPDATE shield."Records" SET "Payload" = jsonb_set("Payload", '{vendor,reviewBy}', to_jsonb($1::date))
            WHERE "TenantId" = $2 AND "UnitId" = $3 AND "Code" = 'C20'
            """, connection);
        expire.Parameters.AddWithValue(today);
        expire.Parameters.AddWithValue(tenant);
        expire.Parameters.AddWithValue(unit);
        (await expire.ExecuteNonQueryAsync()).ShouldBe(1);
        (await Queue("week")).GetProperty("total").GetInt32().ShouldBe(0);
        (await Queue("late")).GetProperty("total").GetInt32().ShouldBe(1);
        using var flag = await reviewer.PostAsJsonAsync(Route, new
        {
            unitId = unit, code = "C20", version = 2, action = "flagVendor", text = "Expired"
        });
        flag.EnsureSuccessStatusCode();
        (await Queue("late")).GetProperty("total").GetInt32().ShouldBe(0);
        (await Queue("waiting")).GetProperty("total").GetInt32().ShouldBe(20);
        (await owner.PostAsync($"/api/v1/organizations/units/{unit}/grants/{grant}/revoke", null)).EnsureSuccessStatusCode();
        (await Queue("waiting")).GetProperty("total").GetInt32().ShouldBe(0);
        (await reviewer.GetStringAsync($"{Route}?vendorReview=waiting&export=true")).ShouldNotContain("C01");
    }

    [Fact]
    public async Task AuthorizedImportVendorAndLicensedMapStayScopedAndAudited()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenant = $"ext-{Guid.NewGuid():N}"[..14];
        using var owner = await ProvisionAsync(root, tenant);
        var type = await TypeAsync(owner);
        var unitId = await UnitAsync(owner, type);
        var elsewhere = await UnitAsync(owner, type);
        var (client, reviewerId) = await MemberAsync(owner, tenant, true);
        using var reviewer = client;
        var reviewerGrant = await GrantAsync(owner, unitId, reviewerId);
        var (other, outsiderId) = await MemberAsync(owner, tenant, true);
        using var outsider = other;
        await GrantAsync(owner, elsewhere, outsiderId);
        using var create = await owner.PostAsJsonAsync(Route, NewRecord("Review", unitId, reviewerId));
        create.EnsureSuccessStatusCode();
        var until = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
        var version = 1;
        async Task Send(HttpClient user, string action, HttpStatusCode expected = HttpStatusCode.OK,
            bool confirmed = true, string? manifest = null)
        {
            using var response = await user.PostAsJsonAsync(Route, new
            {
                unitId, code = "P1", version, action, text = "Reviewed", framework = "ORG", edition = "V2",
                requirement = "REQ-1", source = "QA", authorization = "GRANT-7", confirmed,
                vendor = "SUP-5", exposure = "sensitive", reference = "REQUEST-4", due = until, manifest
            });
            response.StatusCode.ShouldBe(expected);
            if (expected == HttpStatusCode.OK) version++;
        }

        const HttpStatusCode invalid = HttpStatusCode.UnprocessableEntity;
        await Send(owner, "map", invalid);
        await Send(reviewer, "map", invalid, confirmed: false);
        await Send(reviewer, "map");
        await Send(reviewer, "map", invalid);
        await Send(owner, "assessVendor");
        await Send(owner, "clearVendor", invalid);
        using var mine = JsonDocument.Parse(await reviewer.GetStringAsync($"{Route}?mine=true"));
        mine.RootElement.GetProperty("assignedCount").GetInt32().ShouldBe(1);
        await Send(reviewer, "clearVendor");
        await Send(owner, "authorizeSource", invalid);
        await Send(reviewer, "authorizeSource");
        static byte[] Report(Guid unit) => JsonSerializer.SerializeToUtf8Bytes(new
        {
            source = "QA", unitId = unit, control = "P1", reference = "EV-55", capturedAt = DateTimeOffset.UtcNow,
            passed = 3, total = 4
        });
        await Send(owner, "collect", invalid, manifest: Convert.ToBase64String(Report(elsewhere)));
        var bytes = Report(unitId);
        var payload = Convert.ToBase64String(bytes);
        await Send(outsider, "collect", HttpStatusCode.Forbidden, manifest: payload);
        var importStarted = DateTime.UtcNow;
        await Send(owner, "collect", manifest: payload);
        await AssertImportAuditAsync(tenant, importStarted);
        await Send(owner, "approve", invalid);
        await Send(reviewer, "return");
        await Send(reviewer, "disableSource");
        await Send(owner, "collect", invalid, manifest: Convert.ToBase64String(Report(unitId)));
        await Send(reviewer, "unmap");
        var query = $"{Route}?unitId={unitId}&code=P1";
        using var saved = JsonDocument.Parse(await owner.GetStringAsync(query));
        var row = saved.RootElement.GetProperty("items")[0].GetProperty("data");
        row.GetProperty("vendor").GetProperty("state").GetString().ShouldBe("cleared");
        row.GetProperty("mappings").GetArrayLength().ShouldBe(0);
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        row.GetProperty("receipt").GetProperty("sha256").GetString().ShouldBe(hash);
        var audit = await reviewer.GetStringAsync(query + "&before=10");
        audit.ShouldContain("GRANT-7");
        audit.ShouldContain(hash);
        audit.ShouldNotContain(payload);
        (await outsider.GetStringAsync(query + "&before=10")).ShouldBe("[]");
        var csv = await owner.GetStringAsync(query + "&export=true");
        csv.ShouldNotContain(hash);
        csv.ShouldNotContain("SUP-5");
        csv.ShouldNotContain("GRANT-7");
        await Send(reviewer, "authorizeSource");
        using var revoke = await owner.PostAsync($"/api/v1/organizations/units/{unitId}/grants/{reviewerGrant}/revoke", null);
        revoke.EnsureSuccessStatusCode();
        await Send(owner, "collect", HttpStatusCode.Forbidden, manifest: Convert.ToBase64String(Report(unitId)));
    }

    // No later requests are issued until the successful import has reached the asynchronous audit sink.
    private async Task AssertImportAuditAsync(string tenantId, DateTime since)
    {
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var db = services.GetRequiredService<AuditDbContext>();
        for (var attempt = 0; attempt < AuditTestHelper.DefaultPollAttempts; attempt++)
        {
            var events = await db.AuditRecords.AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.EventType == (int)AuditEventType.Activity && x.OccurredAtUtc >= since)
                .Select(x => x.PayloadJson).ToListAsync();
            foreach (var entry in events)
            {
                using var document = JsonDocument.Parse(entry);
                var activity = document.RootElement;
                if (activity.GetProperty("name").GetString() != Route || activity.GetProperty("statusCode").GetInt32() != 200)
                    continue;
                activity.TryGetProperty("requestPreview", out _).ShouldBeFalse();
                activity.TryGetProperty("responsePreview", out _).ShouldBeFalse();
                return;
            }
            await Task.Delay(AuditTestHelper.PollInterval);
        }
        throw new TimeoutException("No successful Shield import HTTP activity was persisted.");
    }

    private async Task MeasureScopedReadsAsync(HttpClient reviewer, HttpClient other, Guid unit, Guid otherUnit)
    {
        var wall = System.Diagnostics.Stopwatch.StartNew();
        async Task<List<double>> ReadAsync(HttpClient client, Guid expected, string filter, int total, int size)
        {
            var samples = new List<double>();
            do
            {
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                var body = await client.GetStringAsync($"{Route}?{filter}");
                samples.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                using var response = JsonDocument.Parse(body);
                var page = response.RootElement;
                page.GetProperty("total").GetInt32().ShouldBe(total);
                var rows = page.GetProperty("items");
                rows.GetArrayLength().ShouldBe(size);
                foreach (var row in rows.EnumerateArray())
                    row.GetProperty("unitId").GetGuid().ShouldBe(expected);
            } while (wall.Elapsed < TimeSpan.FromSeconds(60));
            return samples;
        }

        var streams = await Task.WhenAll(
            ReadAsync(reviewer, unit, "risk=R1", 21, 20),
            ReadAsync(reviewer, unit, "page=2", 21, 1),
            ReadAsync(reviewer, unit, "overdue=true", 21, 1),
            ReadAsync(other, otherUnit, "risk=R1", 1, 1));
        wall.Stop();
        var elapsed = wall.Elapsed.TotalSeconds;
        var times = streams.SelectMany(stream => stream).Order().ToArray();
        double Percentile(double fraction) => times[(int)Math.Ceiling(times.Length * fraction) - 1];
        output.WriteLine($"Scoped load {elapsed:F2}s counts {string.Join(",", streams.Select(x => x.Count))} total {times.Length} rps {times.Length / elapsed:F2} p50 {Percentile(.5):F1} p95 {Percentile(.95):F1} p99 {Percentile(.99):F1} max {times[^1]:F1} ms");
    }

    private static async Task<Guid> GrantAsync(HttpClient admin, Guid id, Guid userId)
    {
        async Task<Guid> Grant(string action) =>
            await PostIdAsync(admin, $"units/{id}/grants", new
            {
                id, userId, permission = $"Permissions.Shield.Records.{action}", validFromUtc = DateTimeOffset.UtcNow.AddMinutes(-1)
            });
        var view = await Grant("View");
        await Grant("Manage");
        return view;
    }

    private static object NewRecord(string label, Guid unitId = default, Guid reviewer = default) => new
    {
        unitId, reviewer, riskCode = "R1", code = "P1", version = 0, action = "create", text = label, control = "Quarterly review", due = "2026-06-09"
    };

    private static async Task AssertDeniedAsync(HttpClient client, HttpStatusCode status)
    {
        using var read = await client.GetAsync(Route);
        read.StatusCode.ShouldBe(status);
        using var write = await client.PostAsJsonAsync(Route, NewRecord("Restricted"));
        write.StatusCode.ShouldBe(status);
    }

    private async Task<(HttpClient Client, Guid Id)> MemberAsync(HttpClient admin, string tenantId, bool grant, bool viewOnly = false)
    {
        string name = "member" + Guid.NewGuid().ToString("N")[..10];
        string email = $"{name}@example.com";
        using var registration = await admin.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/register",
            new
            {
                firstName = name, lastName = "Member", userName = name, email,
                password = TestConstants.DefaultPassword, confirmPassword = TestConstants.DefaultPassword
            });
        registration.EnsureSuccessStatusCode();
        using var scope = factory.Services.CreateScope();
        var tenant = await scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(tenant);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<GhaylUser>>();
        var member = await users.FindByEmailAsync(email);
        member!.EmailConfirmed = true;
        (await users.UpdateAsync(member)).Succeeded.ShouldBeTrue();
        if (grant)
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<GhaylRole>>();
            var role = new GhaylRole($"review-{name}");
            (await roles.CreateAsync(role)).Succeeded.ShouldBeTrue();
            foreach (var action in new[] { "View", "Manage" })
            {
                if (viewOnly && action == "Manage") continue;
                var claim = new System.Security.Claims.Claim(
                    GhaylShield.Framework.Shared.Constants.ClaimConstants.Permission, $"Permissions.Shield.Records.{action}");
                (await roles.AddClaimAsync(role, claim)).Succeeded.ShouldBeTrue();
            }
            (await users.AddToRoleAsync(member, role.Name!)).Succeeded.ShouldBeTrue();
        }
        return (await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId), Guid.Parse(member.Id));
    }

    private async Task<HttpClient> ProvisionAsync(HttpClient root, string tenantId)
    {
        string email = $"{tenantId}-admin@tenant.com";
        using var result = await root.PostAsJsonAsync(TestConstants.TenantsBasePath, new
        {
            id = tenantId, name = $"Tenant {tenantId}", connectionString = (string?)null,
            adminEmail = email, adminPassword = TestConstants.DefaultPassword, issuer = $"{tenantId}.issuer"
        });
        result.StatusCode.ShouldBe(HttpStatusCode.Created);
        await TenantProvisioningWait.WaitForProvisioningAsync(root, tenantId);
        return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId);
    }
}
