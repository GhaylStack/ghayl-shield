import { apiFetch } from "@/lib/api-client";

export type Action = "create" | "submit" | "approve" | "return" | "assign" | "renew" | "applicable" |
  "exclude" | "plan" | "progress" | "complete" | "verify" | "request" | "accept" | "decline";
export type Event = { action: Action; note: string; at: string; actor: string; assignedTo?: string; evidenceRevision?: number; due?: string };
export type Details = {
  owner: string; reviewer: string; riskCode: string; risk: string; control: string; due: string;
  status: "open" | "pending" | "returned" | "approved"; history: Event[]; evidence?: string;
  applicable?: boolean; applicabilityReason?: string; task?: string; taskDue?: string;
  awaitingVerification: boolean; acceptedUntil?: string; requestedUntil?: string; returnRevision?: number; returnReason?: string;
  returnDue?: string; independentPlan?: boolean;
};
export type Change = { unitId: string; code: string; version: number; action: Action; text?: string; due?: string;
  control?: string; owner?: string; reviewer?: string; riskCode?: string };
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
