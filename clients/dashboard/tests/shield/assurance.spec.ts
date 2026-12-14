import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { installShellMocks } from "../helpers/shell-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";

for (const ar of [false, true]) for (const owner of [false, true]) {
  test(`assurance controls ${ar ? "ar" : "en"} ${owner ? "owner" : "reviewer"}`, async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**",
      ["Permissions.Shield.Records.View", "Permissions.Shield.Records.Manage"]);
    const unitId = "22b3654d-4411-412c-93d4-d400a419cab8";
    const grant = { source: "QA", authorization: "REF", authorizedAt: "2026-06-09T12:00:00Z", until: "2026-06-12" };
    const item = { unitId, code: "C1", primaryCode: "C1", version: 8, data: {
      owner: owner ? TEST_USER.sub : "other", reviewer: owner ? "other" : TEST_USER.sub,
      riskCode: "R1", control: "Review", risk: "Access", history: [], status: "returned", due: "2026-06-11",
      vendor: { vendor: "SUP-5", revision: 4, reference: "REF-1", assessment: "Service", state: "waiting",
        exposure: "sensitive", reviewBy: "2026-06-14" },
      mappings: [{ framework: "ORG", edition: "V2", requirement: "REQ-1", source: "LD", license: "LIC-5" }],
      grant, receipt: { grant, reference: "EV-1", revision: 6, passed: 2, total: 4,
        capturedAt: "2026-06-10T08:00:00Z", sha256: "B".repeat(64) },
    } };
    await page.route("**/api/v1/shield/records**", route => route.request().method() === "POST"
      ? route.fulfill({ status: 200, json: { version: 9, code: "C1" } })
      : route.fulfill({ json: { units: [{ id: unitId, name: "Unit", canManage: true }], today: "2026-06-10",
        items: [item], more: false, total: 1, overdueCount: 0, assignedCount: 1 } }));
    await page.goto("/shield?culture=" + (ar ? "ar-OM" : "en-US"));
    const article = page.locator("article");
    await expect(article).toContainText("LIC-5");
    await expect(article).toContainText("SUP-5");
    await expect(article).toContainText("B".repeat(64));
    const summaries = article.locator("summary");
    await expect(summaries.filter({ hasText: ar ? "قبول المورّد" : "Clear vendor" })).toHaveCount(owner ? 0 : 1);
    await expect(article.locator("input[type=file]")).toHaveCount(owner ? 1 : 0);
    const name = owner ? (ar ? "استيراد تقرير الفحص" : "Import check report")
      : (ar ? "ربط متطلب مرخّص" : "Link licensed requirement");
    await summaries.filter({ hasText: name }).press("Enter");
    const form = article.locator("details[open] form");
    const payload = Buffer.from(JSON.stringify({ unitId, source: "QA", control: "C1", reference: "EV-2",
      capturedAt: "2026-06-10T10:00:00Z", passed: 4, total: 4 }));
    if (owner) {
      const upload = form.locator("input[type=file]");
      await upload.setInputFiles({ name: "large.json", mimeType: "application/json", buffer: Buffer.alloc(4097) });
      expect(await upload.evaluate(input => (input as HTMLInputElement).validity.customError)).toBe(true);
      await upload.setInputFiles({ name: "check.json", mimeType: "application/json", buffer: payload });
      await expect(form.locator("input[name=manifest]")).toHaveValue(payload.toString("base64"));
    } else {
      for (const field of ["framework", "edition", "requirement", "source", "authorization"])
        await form.locator(`input[name=${field}]`).fill("ABC");
      await form.locator("input[name=confirmed]").check();
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    const posted = page.waitForRequest(req => req.method() === "POST" && req.url().endsWith("/shield/records"));
    await form.locator("button").press("Enter");
    expect((await posted).postDataJSON()).toMatchObject({ unitId, version: 8, code: "C1",
      ...(owner ? { action: "collect", manifest: payload.toString("base64") }
        : { action: "map", confirmed: true, authorization: "ABC" }) });
  });
}

for (const ar of [false, true]) {
  test("vendor expiry applies only to waiting reviews " + (ar ? "ar" : "en"), async ({ page }) => {
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Shield.Records.View"]);
    const items = ["waiting", "cleared", "flagged"].map((state, i) => ({
      unitId: "u", code: "C" + i, primaryCode: "C0", version: 2, data: {
        owner: "other", reviewer: TEST_USER.sub, riskCode: "R1", control: "Review", risk: "Access",
        history: [], status: "open", due: "2026-06-11",
        vendor: { vendor: "SUP-" + i, revision: 2, reference: "EV", assessment: "Reviewed", state,
          exposure: "limited", reviewBy: "2026-06-10" },
      },
    }));
    await mockJsonResponse(page, "**/api/v1/shield/records**", {
      units: [{ id: "u", name: "Audit", canManage: false }], today: "2026-06-10",
      items, more: false, total: 3, overdueCount: 0, assignedCount: 1,
    });
    await page.goto("/shield?culture=" + (ar ? "ar-OM" : "en-US"));
    const cards = page.locator("article");
    await expect(cards).toHaveCount(3);
    const late = ar ? "تأخرت مراجعة المورّد" : "Vendor review overdue";
    await expect(cards.first()).toContainText(late);
    await expect(cards.nth(1)).not.toContainText(late);
    await expect(cards.nth(2)).not.toContainText(late);
    await expect(cards.locator("form")).toHaveCount(0);
  });
}
