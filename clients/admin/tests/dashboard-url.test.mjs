import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { dashboardDestination } from "../src/lib/dashboard-url.ts";

test("static admin config has no assumed dashboard destination", () => {
  const config = JSON.parse(readFileSync(new URL("../public/config.json", import.meta.url), "utf8"));
  assert.equal(dashboardDestination(config.dashboardUrl, true), null);
});

test("invalid and ambiguous dashboard destinations are rejected", () => {
  for (const value of [
    null, undefined, false, 1, "", "/app", "//portal.example", "https://",
    "file:///index.html", "https://user@portal.example", "https://portal.example/#old",
    "https://portal.example/?next=home",
  ]) {
    assert.equal(dashboardDestination(value, true), null);
  }
});

test("HTTPS deployments retain the configured dashboard subpath", () => {
  assert.equal(dashboardDestination("https://portal.example:8443/app/", false), "https://portal.example:8443/app");
});

test("HTTP works only when explicitly permitted", () => {
  assert.equal(dashboardDestination("http://localhost:5174/", true), "http://localhost:5174");
  assert.equal(dashboardDestination("http://portal.example", false), null);
});
