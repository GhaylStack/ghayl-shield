import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { installShellMocks } from "../helpers/shell-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";

for (const manage of [false, true]) {
  test("mocked product permissions, manage=" + manage, async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    const grants = ["Permissions.Shield.Records.View"];
    if (manage) grants.push("Permissions.Shield.Records.Manage");
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", grants);
    await mockJsonResponse(page, "**/api/v1/shield/records**", {
      items: [], units: [{ id: "u", name: "Audit", canManage: true }], total: 0, overdueCount: 0, more: false, today: "2026-06-10",
    });
    await page.goto("/shield");
    await expect(page.getByText("No records on this page.")).toBeVisible();
    await expect(page.locator('details input[name="code"]')).toHaveCount(manage ? 1 : 0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
}

for (const ar of [false, true]) {
  test("remediation, vendor and acceptance filters carry through paging and CSV " + (ar ? "ar" : "en"), async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Shield.Records.View"]);
    await page.route("**/api/v1/shield/records**", route => {
      const query = new URL(route.request().url()).searchParams;
      if (query.has("export")) return route.fulfill({ contentType: "text/csv", body: "Control ID\r\nC21" });
      return route.fulfill({ json: {
        items: [], units: [{ id: "u", name: "Audit", canManage: false }], total: 21, overdueCount: 0, assignedCount: 0, today: "2026-06-10",
        more: query.get("remediation") === "week" && query.get("page") === "1",
      } });
    });
    await page.goto("/shield?culture=" + (ar ? "ar-OM" : "en-US"));
    const filter = page.getByLabel(ar ? "موعد الإجراء التصحيحي" : "Corrective action deadline");
    await expect(filter).toBeVisible();
    const vendors = page.getByLabel(ar ? "موعد مراجعة المورّد" : "Vendor review deadline");
    const download = page.getByRole("button", { name: /CSV/ });
    await expect(download).toBeEnabled();
    const acceptance = page.getByLabel(ar ? "انتهاء قبول الخطر" : "Risk acceptance expiry");
    await acceptance.selectOption("month");
    await expect(download).toBeDisabled();
    await vendors.selectOption("waiting");
    await expect(download).toBeDisabled();
    await expect(page.getByText(ar ? /طبّق المرشحات المعدّلة/ : /Apply the changed filters/)).toBeVisible();
    const apply = page.locator("section > form button[type=submit]");
    const request = () => page.waitForRequest(req => req.url().includes("/shield/records?"));
    await page.locator("section > form select[name=unitId]").selectOption("u");
    await page.locator("section > form input[name=risk]").fill("R1");
    await filter.selectOption("week");
    const first = request();
    await apply.press("Enter");
    expect(new URL((await first).url()).searchParams.get("remediation")).toBe("week");
    const second = request();
    await page.locator("section > div button").last().click();
    const params = new URL((await second).url()).searchParams;
    expect(params.get("page")).toBe("2");
    expect(params.get("remediation")).toBe("week");
    expect(params.get("vendorReview")).toBe("waiting");
    expect(params.get("acceptance")).toBe("month");
    await expect(download).toBeEnabled();
    await vendors.selectOption("late");
    await expect(download).toBeDisabled();
    await vendors.selectOption("waiting");
    await expect(download).toBeEnabled();
    const exported = request();
    await download.click();
    const report = new URL((await exported).url()).searchParams;
    expect(report.get("export")).toBe("true");
    expect(report.get("remediation")).toBe("week");
    expect(report.get("vendorReview")).toBe("waiting");
    expect(report.get("acceptance")).toBe("month");
    expect(report.get("risk")).toBe("R1");
    expect(report.get("unitId")).toBe("u");
    expect(report.has("page")).toBe(false);
    for (const mode of ["expired", "active", ""]) {
      await acceptance.selectOption(mode);
      const refreshed = request();
      await apply.press("Enter");
      const query = new URL((await refreshed).url()).searchParams;
      expect(query.get("page")).toBe("1");
      expect(query.get("acceptance")).toBe(mode || null);
    }
    for (const mode of ["late", "active", ""]) {
      await filter.selectOption(mode);
      const refreshed = request();
      await apply.press("Enter");
      const query = new URL((await refreshed).url()).searchParams;
      expect(query.get("page")).toBe("1");
      expect(query.get("remediation")).toBe(mode || null);
    }
    for (const mode of ["late", "week", ""]) {
      await vendors.selectOption(mode);
      const refreshed = request();
      await apply.press("Enter");
      const query = new URL((await refreshed).url()).searchParams;
      expect(query.get("page")).toBe("1");
      expect(query.get("vendorReview")).toBe(mode || null);
      expect(query.has("remediation")).toBe(false);
      expect(query.has("overdue")).toBe(false);
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  });
}

test("management is limited to units with both grants", async ({ page }) => {
  await seedAuthedSession(page, TEST_USER);
  await installShellMocks(page);
  await mockJsonResponse(page, "**/api/v1/identity/permissions**",
    ["Permissions.Shield.Records.View", "Permissions.Shield.Records.Manage"]);
  await mockJsonResponse(page, "**/api/v1/shield/records**", {
    units: [{ id: "u1", name: "Internal", canManage: true }, { id: "u2", name: "Partner", canManage: false }],
    total: 1, overdueCount: 1, more: false, today: "2026-06-10",
    items: [{ code: "AC-1", primaryCode: "AC-1", unitId: "u2", version: 1, data: {
      riskCode: "R1", risk: "Access", control: "Audit", owner: TEST_USER.sub, reviewer: "other",
      status: "approved", due: "2026-07-01", acceptedUntil: "2026-06-10", history: [],
    } }],
  });
  await page.goto("/shield?culture=en-US");
  await expect(page.locator("section > form select[name=unitId] option")).toHaveCount(3);
  await expect(page.locator("details select[name=unitId] option")).toHaveCount(2);
  await expect(page.locator("details select[name=unitId] option[value=u2]")).toHaveCount(0);
  await expect(page.locator("article p strong")).toBeVisible();
  await expect(page.locator("article form")).toHaveCount(0);
});

for (const culture of ["ar-OM", "en-US"]) {
  test("expired acceptance request stays visible for decline " + culture, async ({ page }) => {
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**",
      ["Permissions.Shield.Records.View", "Permissions.Shield.Records.Manage"]);
    await mockJsonResponse(page, "**/api/v1/shield/records**", {
      units: [{ id: "u", name: "Audit", canManage: true }],
      total: 1, assignedCount: 1, overdueCount: 0, more: false, today: "2026-06-10",
      items: [{ code: "AC-1", primaryCode: "AC-1", unitId: "u", version: 3, data: {
        riskCode: "R1", risk: "Access", control: "Review", owner: "owner", reviewer: TEST_USER.sub,
        status: "approved", due: "2026-07-01", requestedUntil: "2026-06-10", history: [],
      } }],
    });
    await page.goto("/shield?culture=" + culture);
    const ar = culture === "ar-OM";
    const notice = ar ? "انتهت مهلة طلب قبول الخطر في" : "Risk acceptance request expired on";
    await expect(page.locator("article p").filter({ hasText: notice })).toContainText("2026-06-10");
    const options = page.locator("article summary");
    await expect(options.filter({ hasText: ar ? "رفض قبول الخطر" : "Decline risk acceptance" })).toBeVisible();
    await expect(options.filter({ hasText: ar ? "قبول الخطر مؤقتًا" : "Accept risk temporarily" })).toHaveCount(0);
  });
}

for (const culture of ["ar-OM", "en-US"]) for (const theme of ["dark", "light"]) {
  for (const width of [375, 768, 1280]) {
    test(`reviewer keyboard decision ${culture} ${theme} ${width}`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.addInitScript(value => localStorage.setItem("GhaylShield.theme", value), theme);
      await seedAuthedSession(page, TEST_USER);
      await installShellMocks(page);
      await mockJsonResponse(page, "**/api/v1/identity/permissions**",
        ["Permissions.Shield.Records.View", "Permissions.Shield.Records.Manage"]);
      const actor = "91238061-c492-4d5e-b70e-12a0d44585e1";
      const unitId = "22b3654d-4411-412c-93d4-d400a419cab8";
      const row = { code: "AC-1", primaryCode: "AC-1", unitId, version: 2, data: {
        riskCode: "R1", risk: "صلاحيات زائدة", control: "Access review", owner: actor, reviewer: TEST_USER.sub,
        due: "2026-06-09", evidence: "EV-007", status: "pending",
        task: "Rotate keys", taskDue: "2026-06-25", independentPlan: true,
        returnReason: "Missing date", returnRevision: 3, returnDue: "2026-06-12",
        history: ["create", "submit"].map(action => ({ action, actor, note: "EV-007", at: "2026-06-08T09:00:00Z" })),
      } };
      await page.route("**/api/v1/shield/records**", route => route.request().method() === "POST"
        ? route.fulfill({ status: 409, json: {} })
        : route.fulfill({ json: { items: [row], today: "2026-06-10", total: 1, overdueCount: 1,
          units: [{ id: unitId, name: "Audit", canManage: true, arabicName: "التدقيق" }], more: false } }));
      await page.goto("/shield?culture=" + culture);
      const ar = culture === "ar-OM";
      await expect(page.locator("html")).toHaveAttribute("dir", ar ? "rtl" : "ltr");
      await expect(page.locator("article").getByText("EV-007", { exact: true }).first()).toBeVisible();
      await expect(page.locator("article p").filter({ hasText: "Rotate keys" })).toContainText("2026-06-25");
      await expect(page.locator("article p").filter({ hasText: "Missing date" })).toContainText("2026-06-12");
      expect(await page.locator("html").evaluate(el => el.classList.contains("dark"))).toBe(theme === "dark");
      const approval = ar ? "اعتماد الدليل" : "Approve evidence";
      const summary = page.locator("article summary").filter({ hasText: approval });
      await summary.focus();
      await page.keyboard.press("Enter");
      const button = page.getByRole("button", { name: approval, exact: true });
      await expect(button).toBeVisible();
      await page.keyboard.press("Tab");
      await expect(button).toBeFocused();
      await page.evaluate(() => document.fonts.ready);
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
      const post = page.waitForRequest(req => req.method() === "POST" && req.url().endsWith("/shield/records"));
      await page.keyboard.press("Enter");
      expect((await post).postDataJSON()).toEqual({ code: "AC-1", version: 2, unitId, action: "approve" });
      await expect(page.getByText(ar ? /الرمز مكرّر/ : /Duplicate code/)).toBeVisible();
    });
  }
}
