import { apiFetch } from "@/lib/api-client";

export type Action = "create" | "submit" | "approve" | "return" | "assign" | "renew" | "applicable" |
  "exclude" | "plan" | "progress" | "complete" | "verify" | "request" | "accept" | "decline" |
  "map" | "unmap" | "authorizeSource" | "disableSource" | "collect" | "assessVendor" | "clearVendor" | "flagVendor";
type Mapping = { framework: string; edition: string; requirement: string; source: string; license: string };
type Grant = { source: string; authorization: string; authorizedAt: string; until: string };
type Receipt = { grant: Grant; reference: string; passed: number; total: number; capturedAt: string; sha256: string; revision: number };
type Vendor = { vendor: string; assessment: string; reference: string; exposure: "limited" | "sensitive" | "privileged";
  revision: number; state: "waiting" | "flagged" | "cleared"; reason?: string; reviewBy: string };
export type Provenance = { grant?: Grant; receipt?: Receipt; vendor?: Vendor; mapping?: Mapping };
export type Event = Provenance & { action: Action; note: string; at: string; actor: string; assignedTo?: string; evidenceRevision?: number; due?: string };
export type Details = {
  owner: string; reviewer: string; riskCode: string; risk: string; control: string; due: string;
  status: "open" | "pending" | "returned" | "approved"; history: Event[]; evidence?: string;
  applicable?: boolean; applicabilityReason?: string; task?: string; taskDue?: string;
  awaitingVerification: boolean; acceptedUntil?: string; requestedUntil?: string; returnRevision?: number; returnReason?: string;
  returnDue?: string; independentPlan?: boolean;
  mappings?: Mapping[]; grant?: Grant; receipt?: Receipt; vendor?: Vendor;
};
export type Change = { unitId: string; code: string; version: number; action: Action; text?: string; due?: string;
  control?: string; owner?: string; reviewer?: string; riskCode?: string; confirmed?: boolean; manifest?: string;
  source?: string; authorization?: string; framework?: string; edition?: string; requirement?: string;
  vendor?: string; exposure?: string; reference?: string };
export type Row = { unitId: string; primaryCode: string; code: string; version: number; data: Details };
type Page = { items: Row[]; more: boolean; today: string; total: number; overdueCount: number; assignedCount: number;
  units: { id: string; name: string; arabicName?: string; canManage: boolean }[] };

const path = "/api/v1/shield/records";
export const getRecords = (page: number, filters: string) => apiFetch<Page>(path + "?page=" + page + "&" + filters);
export const getHistory = (unitId: string, code: string, before: number) =>
  apiFetch<Event[]>(path + "?" + new URLSearchParams({ unitId, code, before: String(before) }));
export async function download(filters: string) {
  const blob = await apiFetch<Blob>(path + "?export=true&" + filters, { responseType: "blob" });
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = "shield.csv";
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}
export function saveRecord(change: Change) {
  return apiFetch<{ code: string; version: number }>(path, { method: "POST", body: JSON.stringify(change) });
}
