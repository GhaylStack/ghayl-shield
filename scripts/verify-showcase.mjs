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
      assert.ok(await page.locator("nav .git").isVisible());
      assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `overflow at ${width}${lang}`);
    }
    assert.equal(await page.locator(".hero + .strip img").count(), 8);
    assert.equal(await page.locator(".hero a[href^='http://localhost']").count(), 0);
    assert.equal(await page.locator("footer a[href^='http://localhost']").count(), 1);
    assert.equal(await page.locator(".actions > a").first().getAttribute("href"), "#example");
    const zip = page.locator("[data-source-zip]");
    const product = await page.locator("[data-walk]").getAttribute("data-walk");
    assert.equal(await zip.getAttribute("href"),
      "https://github.com/GhaylStack/ghayl-"+product+"/archive/refs/heads/preview.zip");
    assert.equal(await page.locator("[data-start-source]").getAttribute("href"),"docs/"+lang+"/quickstart/index.html");
    const plain = await browser.newPage({ offline:true, javaScriptEnabled:false, viewport:{width:320,height:640} });
    await plain.goto(home.href);
    await plain.evaluate(() => document.fonts.ready);
    const download = plain.locator("[data-source-zip]");
    assert.equal(await download.getAttribute("href"), await zip.getAttribute("href"));
    for (const action of await plain.locator(".actions a").all()) {
      const button = await action.boundingBox();
      assert.ok(button && button.y >= 0 && button.y + button.height <= 640);
    }
    const box = await download.boundingBox();
    assert.ok(box && box.y >= 0 && box.y + box.height <= 640);
    assert.equal(await plain.locator("[data-demo]").getAttribute("href"),"#tour");
    assert.ok(await plain.locator("#tour").isVisible());
    assert.equal(await plain.evaluate(() => document.documentElement.scrollWidth),320);
    await plain.close();
    await page.locator("[data-demo]").press("Enter");
    await page.waitForFunction(() => document.activeElement === document.querySelector(".switch [aria-pressed=true]"));
    const next = lang==="ar" ? "ArrowLeft" : "ArrowRight";
    await page.keyboard.press(next);
    assert.equal(await options.nth(2).getAttribute("aria-pressed"),"true");
    await options.nth(1).press("Enter");
    const scene = page.locator(".lab-view");
    const first = await scene.innerHTML();
    const input = page.locator("#lab-input");
    const slider = await input.getAttribute("type")==="range";
    await input.press(slider?"End":"Space");
    assert.notEqual(await scene.innerHTML(),first);
    await page.locator(".restart").press("Enter");
    assert.equal(await scene.innerHTML(),first);
    assert.equal(await page.locator(".lab-view .story").count(),0);
    await page.locator("#full").press("Enter");
    await page.locator("#inspector img").evaluate(img=>img.decode());
    await page.keyboard.press("+");
    assert.equal(await page.locator("#inspector img").evaluate(img=>img.style.width),"200%");
    await page.keyboard.press("0");
    assert.equal(await page.locator("#inspector img").evaluate(img=>img.style.width),"100%");
    await page.keyboard.press("Escape");
    await page.waitForFunction(() => document.activeElement.id==="full");
    await page.emulateMedia({reducedMotion:"no-preference"});
    await options.first().press("Enter");
    assert.ok(await scene.evaluate(el=>el.getAnimations({subtree:true}).length>0));
    await page.emulateMedia({reducedMotion:"reduce"});
    await page.waitForFunction(() => !document.querySelector(".lab-view").getAnimations({subtree:true}).length);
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
