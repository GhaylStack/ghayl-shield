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
        using var basic = await MemberAsync(first, tenantId, grant: false);

        using var created = await first.PostAsJsonAsync(Route, NewRecord("Muscat"));
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        await AssertDeniedAsync(basic, HttpStatusCode.Forbidden);
        using var foreign = JsonDocument.Parse(await second.GetStringAsync(Route));
        foreign.RootElement.GetProperty("items").GetArrayLength().ShouldBe(0);

        using var foreignWrite = await second.PostAsJsonAsync(Route, new { code = "P1", version = 1, action = "submit", text = "FOREIGN" });
        foreignWrite.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var sameCode = await second.PostAsJsonAsync(Route, NewRecord("Dhofar"));
        sameCode.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var reloaded = await _auth.CreateAuthenticatedClientAsync(
            $"{tenantId}-admin@tenant.com", TestConstants.DefaultPassword, tenantId);
        var own = await reloaded.GetStringAsync(Route);
        own.ShouldContain("Muscat");
        own.ShouldNotContain("Dhofar");
        var other = await second.GetStringAsync(Route);
        other.ShouldContain("Dhofar");
        other.ShouldNotContain("Muscat");
        using var reviewer = await MemberAsync(first, tenantId, grant: true);
        using var evidence = await first.PostAsJsonAsync(Route,
            new { code = "P1", version = 1, action = "submit", text = "EV-1" });
        evidence.StatusCode.ShouldBe(HttpStatusCode.OK);
        var approval = new { code = "P1", version = 2, action = "approve" };
        using var self = await reloaded.PostAsJsonAsync(Route, approval);
        self.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        using var returned = await reviewer.PostAsJsonAsync(Route,
            new { code = "P1", version = 2, action = "return", text = "Missing date" });
        returned.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var revised = await first.PostAsJsonAsync(Route,
            new { code = "P1", version = 3, action = "submit", text = "EV-2" });
        revised.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var stale = await reviewer.PostAsJsonAsync(Route, approval);
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var accepted = await reviewer.PostAsJsonAsync(Route,
            new { code = "P1", version = 4, action = "approve" });
        accepted.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var state = JsonDocument.Parse(await reloaded.GetStringAsync(Route));
        var result = state.RootElement.GetProperty("items")[0].GetProperty("data");
        result.GetProperty("status").GetString().ShouldBe("approved");
        result.GetProperty("history").GetArrayLength().ShouldBe(5);
    }

    private static object NewRecord(string label) => new
    {
        code = "P1", version = 0, action = "create", text = label, control = "Quarterly review", due = "2026-06-09"
    };

    private static async Task AssertDeniedAsync(HttpClient client, HttpStatusCode status)
    {
        using var read = await client.GetAsync(Route);
        read.StatusCode.ShouldBe(status);
        using var write = await client.PostAsJsonAsync(Route, NewRecord("Restricted"));
        write.StatusCode.ShouldBe(status);
    }

    private async Task<HttpClient> MemberAsync(HttpClient admin, string tenantId, bool grant)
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
        return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId);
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
