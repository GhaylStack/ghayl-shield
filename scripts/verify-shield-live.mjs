// Disposable loopback stack only. Expiry rehearsal additionally requires the QA database container ID.
import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { setTimeout as sleep } from "node:timers/promises";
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
const code = "QA-" + randomUUID().toUpperCase();
const path = "/api/v1/shield/records";
const qaContainer = process.env.SHIELD_DISPOSABLE_POSTGRES;
function setShortLifetime(id) {
  assert.match(qaContainer, /^[a-f0-9]{64}$/);
  assert.equal(tenant, "acme");
  assert.match(id, /^[0-9a-f-]{36}$/i);
  const name = execFileSync("docker", ["inspect", "--format", "{{.Name}}", qaContainer], { encoding: "utf8" }).trim();
  assert.match(name, /^\/gh-qa-shield-[a-f0-9]{10}$/);
  const result = execFileSync("docker", ["exec", "-i", qaContainer, "psql", "-XqAt", "-v", "ON_ERROR_STOP=1",
    "-U", "postgres", "-d", "qa"], {
    encoding: "utf8",
    input: `UPDATE identity."UserSessions" SET "ExpiresAt" = CURRENT_TIMESTAMP + interval '6 seconds'
      WHERE "Id"='${id}' AND "TenantId"='acme' AND NOT "IsRevoked" AND "ExpiresAt" > CURRENT_TIMESTAMP
      RETURNING 1;`,
  });
  assert.equal(result.trim(), "1");
}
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
    await page.locator("section > form button[type=submit]").first().press("Enter");
    await article.waitFor();
    assert.equal(await page.locator("html").getAttribute("dir"), culture === "ar-OM" ? "rtl" : "ltr");
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
  }
  const article = page.locator("article").filter({ hasText: code });
  await load();
  async function act(name, note, due, expected = 200) {
    const item = article.locator("details").filter({ has: page.locator("summary").filter({ hasText: name }) });
    await item.locator("summary").press("Enter");
    if (note) await item.locator("input[name=text]").fill(note);
    if (due) await item.locator("input[name=due]").fill(due);
    const response = page.waitForResponse(r => r.request().method() === "POST" && r.url() === api + path);
    await item.locator("button").press("Enter");
    assert.equal((await response).status(), expected);
  }
  return { article, load, act, page };
}

try {
  const submitter = await open(owner, "en-US", "light", 1280);
  await submitter.act("Submit evidence", "EV-007");
  if (process.env.SHIELD_MANAGER_EMAIL) {
    for (const [role, status] of [["MANAGER", 422], ["READER", 403]]) {
      const session = await signIn(role);
      const view = await open(session, "en-US", "dark", 375);
      assert.equal(await view.article.locator("summary").filter({ hasText: "Approve evidence" }).count(), 0);
      const denied = await fetch(api + path, {
        method: "POST", redirect: "error",
        headers: { tenant, Authorization: "Bearer " + session.accessToken, "Content-Type": "application/json" },
        body: JSON.stringify({ code, unitId, version: 2, action: "approve" }),
      });
      assert.equal(denied.status, status);
      await view.page.context().close();
    }
    console.log("Unassigned manager and read-only user denied.");
  }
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
  const due = new Date(Date.now() + 14 * 86400000).toISOString().slice(0, 10);
  let version = 5;
  async function change(session, action, text, due) {
    const result = await request(session, path, { unitId, code, version, action, text, due });
    assert.equal(result.version, ++version);
  }
  const filters = new URLSearchParams({ unitId, code });
  async function current() {
    const row = (await request(owner, path + "?" + filters)).items[0];
    assert.equal(row.version, version);
    return row.data;
  }
  await change(reviewer, "exclude", '=قرار "مؤقت"');
  const report = await fetch(api + path + "?" + filters + "&export=true", {
    redirect: "error", headers: { tenant, Authorization: "Bearer " + reviewer.accessToken },
  });
  assert.equal(report.status, 200);
  const csv = await report.text();
  assert.equal(csv.trim().split("\r\n").length, 2);
  assert(csv.includes(code) && csv.includes(`'=قرار ""مؤقت""`) && !csv.includes("EV-008"));
  await change(reviewer, "applicable", "Scope restored");
  await change(owner, "plan", "Review access list", due);
  await change(owner, "progress", "List reviewed");
  await change(owner, "complete", "All accounts checked");
  assert.equal((await current()).awaitingVerification, true);
  await change(reviewer, "verify", "Confirmed");
  assert.equal((await current()).taskDue ?? null, null);
  await change(owner, "request", "Limited exception", due);
  await change(reviewer, "accept", "Temporary authorization");
  await change(owner, "renew", "", due);
  const renewed = await current();
  assert.equal(renewed.acceptedUntil, due);
  assert.equal(renewed.status, "open");
  assert.equal(renewed.applicable, true);
  assert.equal(renewed.history.length, 14);
  console.log("Fourteen persisted events including applicability, remediation, acceptance and renewal. Filtered CSV verified.");
  for (const culture of ["ar-OM", "en-US"]) {
    for (const theme of ["dark", "light"]) {
      for (const width of [375, 768, 1280]) {
        const view = await open(owner, culture, theme, width);
        assert.equal(await view.page.locator("html").evaluate(el => el.classList.contains("dark")), theme === "dark");
        await view.article.locator("details").filter({ hasText: "EV-007" }).first().locator("summary").press("Enter");
        await view.article.getByText("EV-007", { exact: false }).first().waitFor();
        const events = await view.article.locator("ol li").allTextContents();
        assert.equal(events.length, 14);
        assert.match(events[1], /EV-007/);
        assert.match(events[3], /EV-008/);
        assert.equal(await view.article.locator("h2 bdi[dir=ltr]").count(), 1);
        assert(await view.page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
        await view.page.context().close();
      }
    }
  }
  console.log("Twelve live dashboard layouts reloaded the original evidence.");
  await change(owner, "submit", "EV-009");
  const interrupted = await signIn("REVIEWER");
  const review = await open(interrupted, "ar-OM", "dark", 768);
  const sessions = await request(interrupted, "/api/v1/identity/sessions/me");
  const active = sessions.filter(x => x.isCurrentSession);
  assert.equal(active.length, 1);
  const revoke = await fetch(api + "/api/v1/identity/sessions/" + encodeURIComponent(active[0].id), {
    method: "DELETE", redirect: "error", headers: { tenant, Authorization: "Bearer " + interrupted.accessToken },
  });
  assert(revoke.ok, "Could not revoke the test session");
  await review.act("اعتماد الدليل", undefined, undefined, 401);
  assert.equal((await current()).status, "pending");
  const resumed = await open(await signIn("REVIEWER"), "ar-OM", "dark", 768);
  await resumed.act("اعتماد الدليل");
  version++;
  const final = await current();
  assert.equal(final.status, "approved");
  assert.equal(final.history.length, 16);
  assert.equal(final.history.filter(h => h.action === "approve").length, 2);
  console.log("Revoked review denied. Fresh session recorded one decision for EV-009.");
  if (qaContainer) {
    await change(owner, "renew", "", due);
    await change(owner, "submit", "EV-010");
    const expiring = await signIn("REVIEWER");
    const expired = await open(expiring, "en-US", "light", 375);
    const currentSessions = await request(expiring, "/api/v1/identity/sessions/me");
    const [activeSession] = currentSessions.filter(x => x.isCurrentSession);
    setShortLifetime(activeSession.id);
    assert.equal((await request(expiring, path + "?" + filters)).items[0].version, 18);
    await sleep(7100);
    const refresh = expired.page.waitForResponse(r => r.request().method() === "POST" &&
      r.url().endsWith("/identity/token/refresh"));
    await expired.act("Approve evidence", undefined, undefined, 401);
    assert.equal((await refresh).status(), 401);
    assert.equal((await current()).status, "pending");
    const fresh = await open(await signIn("REVIEWER"), "en-US", "light", 375);
    await fresh.act("Approve evidence");
    version++;
    const reloaded = await current();
    assert.equal(reloaded.status, "approved");
    assert.equal(reloaded.history.length, 19);
    assert.equal(reloaded.history.filter(h => h.action === "approve" && h.evidenceRevision === 18).length, 1);
    console.log("Timed session expiry denied decision and refresh. Fresh session approved revision 18 once.");
  }
} finally {
  await browser.close();
}
