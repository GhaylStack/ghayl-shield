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
      items: [], more: false, today: "2026-06-10",
    });
    await page.goto("/shield");
    await expect(page.getByText("No records on this page.")).toBeVisible();
    await expect(page.locator('input[name="code"]')).toHaveCount(manage ? 1 : 0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
}
