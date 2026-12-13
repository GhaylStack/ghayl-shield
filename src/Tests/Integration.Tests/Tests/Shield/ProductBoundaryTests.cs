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
public sealed class ProductBoundaryTests(GhaylWebApplicationFactory factory)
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

    private static async Task GrantAsync(HttpClient admin, Guid id, Guid userId)
    {
        foreach (var action in new[] { "View", "Manage" })
            await PostIdAsync(admin, $"units/{id}/grants", new
            {
                id, userId, permission = $"Permissions.Shield.Records.{action}", validFromUtc = DateTimeOffset.UtcNow.AddMinutes(-1)
            });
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

    private async Task<(HttpClient Client, Guid Id)> MemberAsync(HttpClient admin, string tenantId, bool grant)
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
