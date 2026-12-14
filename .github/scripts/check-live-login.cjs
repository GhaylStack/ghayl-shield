// Exercise the real sign-in path with fresh local seed data, never a deployed environment.
const { X509Certificate, createHash } = require("node:crypto");
const { readFileSync } = require("node:fs");
const { resolve } = require("node:path");
const { chromium } = require(resolve("clients/admin/node_modules/playwright"));

async function signIn(browser, port) {
  const origin = "http://localhost:" + port;
  const context = await browser.newContext({ locale: "en-US", serviceWorkers: "block" });
  const page = await context.newPage();
  const origins = new Set([origin, "https://localhost:7030"]);
  await context.route("**/*", route => origins.has(new URL(route.request().url()).origin)
    ? route.continue() : route.abort());
  let step = "loading sign-in";
  try {
    await page.goto(origin);
    await page.locator(".ghayl-auth-demo button").click();
    step = "selecting local account";
    if (port === 5174) {
      await page.locator("nav button").filter({ hasText: /acme/i }).click();
    }
    step = "issuing session";
    const [response] = await Promise.all([
      page.waitForResponse(r => new URL(r.url()).pathname.endsWith("/identity/token/issue")
        && r.request().method() === "POST"),
      page.locator("button").filter({ hasText: "@" }).first().click(),
    ]);
    if (!response.ok()) throw new Error("Token response failed");
    step = "opening the signed-in page";
    await page.waitForURL(url => url.origin === origin && !url.pathname.includes("login"));
    await page.locator("main").first().waitFor({ state: "visible" });
    if (new URL(page.url()).pathname.includes("login")) throw new Error("Session lost");
    console.log("Signed in to the local " + (port === 5173 ? "admin" : "dashboard"));
  } catch {
    throw new Error("Port " + port + " failed while " + step);
  } finally {
    await context.close();
  }
}

async function verify() {
  if (process.env.RUNNER_ENVIRONMENT !== "github-hosted" || process.env.GITHUB_EVENT_NAME !== "pull_request") {
    throw new Error("This check requires the isolated archive job");
  }
  const cert = new X509Certificate(readFileSync(process.env.NODE_EXTRA_CA_CERTS));
  if (!cert.checkHost("localhost")) throw new Error("Unexpected certificate");
  const spki = cert.publicKey.export({ type: "spki", format: "der" });
  const pin = createHash("sha256").update(spki).digest("base64");
  // Scope Chromium's local trust exception to the freshly generated localhost key.
  const browser = await chromium.launch({ args: ["--ignore-certificate-errors-spki-list=" + pin] });
  try {
    for (const port of [5173, 5174]) await signIn(browser, port);
  } finally {
    await browser.close();
  }
}
verify().catch(error => {
  console.error(error.message.startsWith("Port ") ? error.message : "Archive browser check failed");
  process.exitCode = 1;
});
