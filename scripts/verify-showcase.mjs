// From the repository root after npm ci --prefix clients/dashboard and Playwright setup:
// node scripts/verify-showcase.mjs
import assert from "node:assert/strict";
import { createRequire } from "node:module";
import { resolve } from "node:path";
import { pathToFileURL } from "node:url";

// The optional arguments allow testing the exact staged Pages directory before publishing.
const site = process.argv[2] ? pathToFileURL(resolve(process.argv[2]) + "/") : new URL("../site/", import.meta.url);
const manifest = process.argv[3] ? resolve(process.argv[3], "clients/dashboard/package.json")
  : new URL("../clients/dashboard/package.json", import.meta.url);
const { chromium } = createRequire(manifest)("@playwright/test");
const browser = await chromium.launch();
try {
  for (const lang of ["en", "ar"]) {
    const home = new URL(lang === "ar" ? "index.html" : "index.en.html", site);
    const page = await browser.newPage({ offline: true, reducedMotion: "reduce" });
    page.setDefaultTimeout(10000);
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    page.on("requestfailed", request => errors.push(request.url()));
    await page.goto(home.href);
    await page.evaluate(() => document.fonts.ready);
    assert.equal(await page.locator("html").getAttribute("dir"), lang === "ar" ? "rtl" : "ltr");
    const next = lang === "ar" ? "ArrowLeft" : "ArrowRight";
    const stage = page.locator(".ls-stage button[data-step]");
    assert.equal(await stage.count(), 3);
    const scenes = new Set();
    for (const button of await stage.all()) {
      await button.press("Enter");
      assert.equal(await button.getAttribute("aria-pressed"), "true");
      assert.equal(await page.locator(".ls-stage .ls-node.lit").count(), 1);
      scenes.add(await page.locator(".ls-stage output").innerText());
    }
    assert.equal(scenes.size, 3);
    assert.ok(!scenes.has(""));
    await stage.last().press(next);
    assert.equal(await stage.first().getAttribute("aria-pressed"), "true");
    await page.locator(".ls-mini summary").press("Enter");
    assert.ok(await page.locator(".ls-mini .lab").isVisible());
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
      assert.ok(await page.locator("header nav").evaluate(el => el.scrollWidth <= el.clientWidth + 1));
      assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `overflow at ${width}${lang}`);
    }
    assert.equal(await page.locator(".hero + .strip img").count(), 8);
    assert.equal(await page.locator(".hero a[href^='http://localhost']").count(), 0);
    assert.equal(await page.locator("footer a[href^='http://localhost']").count(), 1);
    assert.equal(await page.locator(".actions > a").first().getAttribute("href"), "#case");
    const zip = page.locator("[data-source-zip]");
    const product = await page.locator("[data-walk]").getAttribute("data-walk");
    const release = `https://github.com/GhaylStack/ghayl-${product}/releases/download/source-2026.12/ghayl-${product}-2026.12-source.zip`;
    assert.equal(await zip.getAttribute("href"), release);
    assert.equal(await page.locator("[data-start-source]").getAttribute("href"), "#start");
    assert.equal(await page.locator("#start .launch-download").getAttribute("href"), release);
    assert.equal(await page.locator(`#start a[href="docs/${lang}/quickstart/index.html"]`).count(), 1);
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
    assert.equal(await plain.locator("[data-demo]").getAttribute("href"),"#case");
    assert.equal(await plain.locator("[data-start-source]").getAttribute("href"),"#start");
    assert.ok(await plain.locator("#case a[href='#records']").first().isVisible());
    assert.equal(await plain.locator("#architecture .grid a:visible").count(),3);
    assert.ok(await plain.locator("#technology .secondary").isVisible());
    assert.ok(await plain.locator("#tour").isVisible());
    assert.equal(await plain.evaluate(() => document.documentElement.scrollWidth),320);
    assert.equal(await page.locator("main > section").count(), 12);
    const fields = page.locator("#case .ls-fields select");
    const result = page.locator("#case .ls-calculator output");
    assert.equal(await fields.count(), 2);
    await page.setViewportSize({width:320,height:640});
    await page.locator("[data-demo]").press("Enter");
    await page.waitForFunction(() => location.hash === "#case" &&
      document.activeElement === document.querySelector("#case .ls-fields select") &&
      document.activeElement.getBoundingClientRect().top >= document.querySelector("header").getBoundingClientRect().bottom &&
      document.activeElement.getBoundingClientRect().bottom <= innerHeight);
    await page.setViewportSize({width:1440,height:900});
    const initial = await result.innerText();
    const responses = new Set();
    for (const a of await fields.first().locator("option").all()) {
      await fields.first().selectOption(await a.getAttribute("value"));
      for (const b of await fields.last().locator("option").all()) {
        await fields.last().selectOption(await b.getAttribute("value"));
        const response = await result.innerText();
        assert.ok(response && !/NaN|undefined/.test(response));
        responses.add(response);
      }
    }
    assert.ok(responses.size >= 2);
    await page.locator(".ls-calculator button").press("Enter");
    assert.equal(await result.innerText(), initial);
    assert.ok(await fields.first().evaluate(el => document.activeElement === el));
    await page.locator("[data-start-source]").press("Enter");
    await page.waitForFunction(() => location.hash === "#start");
    const command = page.locator("#start .launch-terminal code");
    const advance = page.locator("#start .launch-next");
    for (const os of ["Windows", "Linux", "macOS"]) {
      await page.locator(`#start input[value="${os}"]`).press("Space");
      assert.ok(await page.locator("#start .launch-back").isDisabled());
      assert.ok((await command.innerText()).trim());
      await advance.press("Enter");
      assert.match(await command.innerText(), os === "Windows" ? /run-local\.cmd/ : /run-local\.sh/);
      await advance.press("Enter");
      assert.equal(await command.innerText(), "http://localhost:5174/" + product);
      await advance.press("Enter");
      assert.ok(await page.locator(".launch-step").first().evaluate(el => el === document.activeElement));
    }
    const picker = page.locator("#record-status");
    const records = page.locator("#records tbody tr");
    const total = await records.count();
    assert.ok(total >= 3);
    await picker.selectOption("1");
    assert.equal(await page.locator("#records tbody tr:visible").count(), 2);
    await picker.selectOption("all");
    assert.equal(await page.locator("#records tbody tr:visible").count(), total);
    const review = page.locator("#rollout input");
    for (const input of await review.all()) await input.press("Space");
    assert.equal(await page.locator("#rollout progress").evaluate(el => el.value), 4);
    await review.first().press("Space");
    assert.equal(await page.locator("#rollout progress").evaluate(el => el.value), 3);
    for (const summary of await page.locator("#questions summary").all()) {
      await summary.press("Enter");
      assert.ok(await summary.evaluate(el => el.parentElement.open));
    }
    assert.equal(await page.locator(".guide-terminal button").count(), 3);
    assert.ok((await page.locator("#api code").textContent()).startsWith("/api/v1/"));
    assert.equal(await page.evaluate(() => [...document.querySelectorAll("main a[href^='#']")]
      .filter(a => a.hash && !document.getElementById(a.hash.slice(1))).length), 0);
    assert.equal(await plain.locator("#records tbody tr:visible").count(), total);
    assert.equal(await plain.locator("#start code:visible").count(), 2);
    assert.equal(await plain.locator(".record-tools").isVisible(), false);
    await plain.close();
    await options.nth(1).press("Enter");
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
    await page.setViewportSize({width:390,height:844});
    const phone = page.locator(".phone-preview");
    const image = phone.locator("img");
    await phone.scrollIntoViewIfNeeded();
    for (const locale of ["en", "ar"]) {
      await page.locator(`[data-shot="${locale}"]`).press("Enter");
      await page.waitForFunction(code => document.querySelector(".phone-preview img").dataset.locale === code, locale);
      await image.evaluate(img => img.decode());
      assert.equal(await image.getAttribute("src"), `showcase/mobile-${locale}-${await page.locator("html").getAttribute("data-theme")}.png`);
      assert.ok(await phone.isVisible());
      assert.ok(await image.evaluate(img => img.naturalWidth > 0 && img.alt.length > 0));
    }
    await phone.press("Enter");
    await page.locator("#phone-inspector img").evaluate(img => img.decode());
    await page.keyboard.press("+");
    assert.ok(await page.locator(".phone-pan.phone-zoom").isVisible());
    await page.keyboard.press("0");
    assert.equal(await page.locator(".phone-pan.phone-zoom").count(), 0);
    await page.keyboard.press("Escape");
    await page.waitForFunction(() => document.activeElement === document.querySelector(".phone-preview"));
    // Moving to the next control before the close event must preserve focus.
    await phone.press("Enter");
    const keptFocus = await page.evaluate(async () => {
      const inspector = document.querySelector("#phone-inspector");
      const nextControl = document.querySelector(".gs-picker button");
      if (!inspector.open) throw new Error("Phone inspector did not open");
      const closed = new Promise(resolve => inspector.addEventListener("close", resolve, { once: true }));
      inspector.close();
      nextControl.focus();
      await closed;
      return document.activeElement === nextControl;
    });
    assert.equal(keptFocus, true);
    const layers = page.locator(".gs-picker button");
    assert.equal(await layers.count(), 4);
    const details = new Set();
    for (const button of await layers.all()) {
      await button.press("Enter");
      assert.equal(await button.getAttribute("aria-pressed"), "true");
      assert.equal(await page.locator(".gs-picker [aria-pressed=true]").count(), 1);
      details.add(await page.locator("#gs-explain").innerText());
    }
    assert.equal(details.size, 4);
    await layers.first().press(next);
    const endpoint = (await page.locator("#api code").textContent()).split("?")[0];
    assert.equal((await page.locator(".gs-code code").first().innerText()).split("?")[0], "GET " + endpoint);
    assert.equal(await page.locator(".gs-tile").count(), 4);
    const docs = new Set();
    for (const tile of await page.locator(".gs-tile").all()) {
      for (const button of await tile.locator("button").all()) {
        await button.press("Enter");
        assert.equal(await button.getAttribute("aria-pressed"), "true");
        assert.equal(await tile.locator("[aria-pressed=true]").count(), 1);
        assert.ok(await tile.locator(".gs-info p").innerText());
        docs.add(await tile.locator("a").getAttribute("href"));
      }
    }
    assert.equal(docs.size, 12);
    assert.ok([...docs].every(href => href.startsWith("https://")));
    assert.equal(await page.locator(".gs-explorer").evaluate(el=>el.getAnimations({subtree:true}).length),0);
    await page.setViewportSize({width:1280,height:900});
    await page.emulateMedia({reducedMotion:"no-preference"});
    await page.locator(".gs-motion").scrollIntoViewIfNeeded();
    const moving = () => document.querySelector(".gs-explorer").getAnimations({subtree:true}).some(a => a.playState === "running");
    await page.waitForFunction(moving);
    await page.locator(".gs-motion").press("Enter");
    assert.equal(await page.locator("html").getAttribute("data-motion"), "off");
    await page.waitForFunction(() => document.querySelector(".gs-explorer").getAnimations({subtree:true}).every(a=>a.playState !== "running"));
    await page.locator(".gs-motion").press("Enter");
    await page.waitForFunction(moving);
    await options.first().press("Enter");
    assert.ok(await scene.evaluate(el=>el.getAnimations({subtree:true}).length>0));
    await page.emulateMedia({reducedMotion:"reduce"});
    await page.waitForFunction(() => !document.querySelector(".lab-view").getAnimations({subtree:true}).length);
    // A theme change must retain the selected view, screenshot language and zoom.
    for (const view of ["overview", "focus"]) {
      await page.locator(`[data-view=${view}]`).click();
      const selected = await page.locator("[data-shot][aria-pressed=true]").getAttribute("data-shot");
      for (let step = 0; step < 2; step++) {
        const old = await page.locator("html").getAttribute("data-theme");
        await page.locator("#theme").press("Enter");
        const mode = old === "light" ? "dark" : "light";
        assert.equal(await page.locator("html").getAttribute("data-theme"), mode);
        assert.equal(await page.locator("#theme").getAttribute("data-icon"), mode === "light" ? "moon" : "sun");
        assert.equal(await page.locator("#theme svg").count(), 1);
        for (const [anchor, scene] of [["#full", view === "overview" ? "desktop" : "focus"], [".phone-preview", "mobile"]]) {
          const expected = `showcase/${scene}-${selected}-${mode}.png`;
          await page.locator(anchor+" img").evaluate(img => img.decode());
          assert.equal(await page.locator(anchor+" img").getAttribute("src"), expected);
          assert.equal(await page.locator(anchor).getAttribute("href"), expected);
        }
      }
    }
    for (const [link, popup] of [["#full", "#inspector"], [".phone-preview", "#phone-inspector"]]) {
      await page.locator(link).click();
      const original = await page.locator(popup+" img").getAttribute("src");
      for (let i=0; i<2; i++) {
        await page.locator(popup+" [data-tour-theme]").press("Enter");
        await page.locator(popup+" img").evaluate(img => img.decode());
        const preview = await page.locator(popup+" img").getAttribute("src");
        assert.equal(preview, await page.locator(link).evaluate(a => a.href));
        assert.equal(preview === original, i === 1);
      }
      await page.keyboard.press("Escape");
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
    await page.locator(".ls-mini summary").waitFor();
    await page.locator(".ls-mini summary").press("Enter");
    assert.ok(await page.locator(".ls-mini .lab").isVisible());
    assert.deepEqual(errors, []);
    await page.close();
    console.log(product, lang, "offline product guide passed");
  }
} finally {
  await browser.close();
}
