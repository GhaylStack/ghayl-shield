// From the repository root after npm ci --prefix clients/dashboard and Playwright setup:
// node scripts/verify-showcase.mjs
import assert from "node:assert/strict";
import { createRequire } from "node:module";

const { chromium } = createRequire(new URL("../clients/dashboard/package.json", import.meta.url))("@playwright/test");
const browser = await chromium.launch();
try {
  for (const lang of ["en", "ar"]) {
    const home = new URL(lang === "ar" ? "../site/index.html" : "../site/index.en.html", import.meta.url);
    const page = await browser.newPage({ offline: true, reducedMotion: "reduce" });
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    page.on("requestfailed", request => errors.push(request.url()));
    await page.goto(home.href);
    await page.evaluate(() => document.fonts.ready);
    assert.equal(await page.locator("html").getAttribute("dir"), lang === "ar" ? "rtl" : "ltr");
    const options = page.locator(".switch button");
    const results = new Set();
    for (const index of [0, 2, 1]) {
      const button = options.nth(index);
      await button.press("Enter");
      assert.equal(await button.getAttribute("aria-pressed"), "true");
      assert.equal(await page.locator(".switch [aria-pressed=true]").count(), 1);
      results.add(await page.locator(".readout").innerText());
    }
    assert.equal(results.size, 3);
    for (const width of [320, 390, 768, 1024, 1440]) {
      await page.setViewportSize({ width, height: 900 });
      assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `overflow at ${width}${lang}`);
    }
    await page.locator("#theme").click();
    for (const mode of ["overview", "focus"]) {
      await page.locator(`[data-view=${mode}]`).click();
      await page.locator("#screen").evaluate(img => img.decode());
    }
    await page.keyboard.press("Control+k");
    await page.locator("#term").fill(lang === "ar" ? "الصّلاحيّات" : "permissions");
    assert.ok(await page.locator("#results a").count());
    await page.keyboard.press("Escape");
    await page.waitForFunction(() => document.activeElement.id === "search");
    await page.locator("[data-walk] button[type=reset]").click();
    assert.ok(await page.locator("#walk-result").innerText());
    await page.locator("#language").click();
    await page.waitForFunction(previous => document.documentElement.lang !== previous, lang);
    await page.locator(".lab").waitFor();
    assert.deepEqual(errors, []);
    await page.close();
    console.log(lang, "offline preview passed");
  }
} finally {
  await browser.close();
}
