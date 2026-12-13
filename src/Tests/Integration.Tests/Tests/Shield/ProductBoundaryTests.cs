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
        await ChangeAsync(admin, 1, "request", "Temporary exception", today.AddDays(30));
        (await reviewer.GetStringAsync($"{Route}?mine=true")).ShouldContain("C00");
        await ChangeAsync(reviewer, 2, "accept", "Compensating control");
        await ChangeAsync(admin, 3, "plan", "Remove access", today);
        await ChangeAsync(admin, 4, "progress", "In progress");
        await ChangeAsync(admin, 5, "complete", "Removed");
        (await reviewer.GetStringAsync($"{Route}?mine=true")).ShouldContain("C00");
        await ChangeAsync(reviewer, 6, "verify", "Checked");
        (await reviewer.GetStringAsync($"{Route}?mine=true")).ShouldNotContain("C00");
        await ChangeAsync(admin, 7, "submit", "E1");
        (await reviewer.GetStringAsync($"{Route}?mine=true")).ShouldContain("C00");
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
        using var revoked = await admin.PostAsync($"/api/v1/organizations/units/{unitId}/grants/{grant}/revoke", null);
        revoked.EnsureSuccessStatusCode();
        (await reviewer.GetStringAsync($"{Route}?export=true")).ShouldNotContain("C00");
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
