import { apiFetch } from "@/lib/api-client";

type Action = "create" | "submit" | "approve" | "return";
type Details = {
  owner: string; risk: string; control: string; due: string;
  status: "open" | "pending" | "returned" | "approved";
  history: { action: Action; note: string; at: string; actor: string }[];
};

export type Change = { code: string; version: number; action: Action; text?: string; due?: string;
  control?: string; location?: string; from?: string; until?: string; metric?: string; dimension?: string };
type Page = { items: { code: string; version: number; data: Details }[]; more: boolean; today: string };

export function getRecords(page: number) {
  return apiFetch<Page>("/api/v1/shield/records?page=" + page);
}

export function saveRecord(change: Change) {
  return apiFetch<{ code: string; version: number }>("/api/v1/shield/records", {
    method: "POST", body: JSON.stringify(change),
  });
}
