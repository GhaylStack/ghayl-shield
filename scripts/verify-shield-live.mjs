// Run only against a disposable local stack. Creates a risk, a control and five audit events.
import assert from "node:assert/strict";
import { createRequire } from "node:module";
import { randomUUID } from "node:crypto";
const { chromium } = createRequire(new URL("../clients/dashboard/package.json", import.meta.url))("@playwright/test");

function required(key) {
  const value = process.env[key];
  assert(value, "Set " + key);
  return value;
}

function localOrigin(key) {
  const url = new URL(required(key));
  assert(["localhost", "127.0.0.1"].includes(url.hostname) && ["http:", "https:"].includes(url.protocol));
  return url.origin;
}

const dashboard = localOrigin("SHIELD_DASHBOARD");
const api = localOrigin("SHIELD_API");
const tenant = required("SHIELD_TENANT");
const unitId = required("SHIELD_UNIT");
const code = "QA-" + randomUUID();
const path = "/api/v1/shield/records";
const config = await fetch(dashboard + "/config.json", { redirect: "error" });
assert.equal((await config.json()).apiBase, api, "Dashboard must use the disposable API");

async function request(session, route, data) {
  const response = await fetch(api + route, {
    redirect: "error", method: data ? "POST" : "GET",
    headers: { tenant, "Content-Type": "application/json", ...(session && { Authorization: "Bearer " + session.accessToken }) },
    body: data && JSON.stringify(data),
  });
  assert(response.ok, route + " returned " + response.status);
  return response.json();
}

async function signIn(role) {
  const credentials = { email: required("SHIELD_" + role + "_EMAIL"), password: required("SHIELD_" + role + "_PASSWORD") };
  const session = await request(null, "/api/v1/identity/token/issue", credentials);
  assert(session.accessToken && session.refreshToken);
  return session;
}

const owner = await signIn("OWNER");
const reviewer = await signIn("REVIEWER");
const profile = await request(reviewer, "/api/v1/identity/profile");
const created = await request(owner, path, {
  unitId, reviewer: profile.id, action: "create", version: 0, code, riskCode: code,
  text: "مراجعة الوصول", control: "Quarterly audit", due: "2026-06-09",
});
assert.equal(created.version, 1);
const browser = await chromium.launch();

async function open(session, culture, theme, width) {
  const page = await browser.newPage({ viewport: { width, height: 920 } });
  await page.addInitScript(({ session, theme, tenant, origin }) => {
    if (location.origin !== origin) return;
    localStorage.setItem("GhaylShield.dashboard.accessToken", session.accessToken);
    localStorage.setItem("GhaylShield.dashboard.refreshToken", session.refreshToken);
    localStorage.setItem("GhaylShield.dashboard.tenant", tenant);
    localStorage.setItem("GhaylShield.theme", theme);
  }, { session, theme, tenant, origin: dashboard });
  async function load() {
    await page.goto(dashboard + "/shield?culture=" + culture);
    await page.locator("section > form input[name=code]").first().fill(code);
    await page.locator("section > form button[type=submit]").first().click();
    await article.waitFor();
    assert.equal(await page.locator("html").getAttribute("dir"), culture === "ar-OM" ? "rtl" : "ltr");
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
  }
  const article = page.locator("article").filter({ hasText: code });
  await load();
  async function act(name, note, due) {
    const item = article.locator("details").filter({ has: page.locator("summary").filter({ hasText: name }) });
    await item.locator("summary").click();
    if (note) await item.locator("input[name=text]").fill(note);
    if (due) await item.locator("input[name=due]").fill(due);
    const response = page.waitForResponse(r => r.request().method() === "POST" && r.url() === api + path);
    await item.locator("button").click();
    assert.equal((await response).status(), 200);
  }
  return { article, load, act };
}

try {
  const submitter = await open(owner, "en-US", "light", 1280);
  await submitter.act("Submit evidence", "EV-007");
  const approver = await open(reviewer, "ar-OM", "dark", 375);
  const reason = "تاريخ المراجعة مفقود";
  await approver.act("إعادة إلى المسؤول", reason, new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10));
  await submitter.load();
  await submitter.article.getByText(reason, { exact: true }).first().waitFor();
  await submitter.act("Submit evidence", "EV-008");
  await approver.load();
  await approver.act("اعتماد الدليل");
  await submitter.load();
  await submitter.article.getByText("Evidence approved", { exact: true }).waitFor();
  const { items } = await request(owner, path + "?" + new URLSearchParams({ unitId, code }));
  assert.equal(items.length, 1);
  assert.equal(items[0].version, 5);
  assert.equal(items[0].data.status, "approved");
  assert.deepEqual(items[0].data.history.map(h => h.action), ["create", "submit", "return", "submit", "approve"]);
  console.log("Two live sessions, five persisted events, approved after reload.");
} finally {
  await browser.close();
}
