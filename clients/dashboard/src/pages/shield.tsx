import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { AssuranceFields, ProvenanceDetails } from "./shield-assurance";
import { download, getHistory, getRecords, saveRecord, type Action, type Row } from "@/api/shield";

const panel = "grid min-w-0 gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const subtle = "text-sm text-[var(--color-muted-foreground)]";
const select = "block h-9 w-full rounded-lg border bg-[var(--color-card)] px-2 text-sm";
const fields = (form: HTMLFormElement) => Object.fromEntries(
  Array.from(new FormData(form), ([key, value]) => [key, String(value).trim()] as const).filter(([, value]) => value),
);

const filterParams = (form: HTMLFormElement) => new URLSearchParams(fields(form)).toString();

function History({ row }: { row: Row }) {
  const { t, i18n } = useTranslation("common");
  const [events, setEvents] = useState(row.data.history);
  const offset = row.version - events.length;
  const earlier = useMutation({
    mutationFn: () => getHistory(row.unitId, row.code, offset + 1),
    onSuccess: older => setEvents([...older, ...events]), retry: false, gcTime: 0,
  });
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Muscat" });
  return <details>
    <summary className="cursor-pointer">{t("product.history")} ({row.version})</summary>
    {offset > 0 && <Button variant="outline" disabled={earlier.isPending} onClick={() => earlier.mutate()}>{t("product.older")}</Button>}
    {earlier.isError && <p role="alert">{t("product.failure")}</p>}
    <ol className="grid gap-2 pt-2">
      {events.map((event, index) => <li key={offset + index} className={subtle}>
        <bdi dir="ltr">#{offset + index + 1}</bdi> · {t(`product.${event.action}` as const)} · <bdi>{event.note}</bdi>
        {event.evidenceRevision && <> · {t("product.evidence")} <bdi dir="ltr">#{event.evidenceRevision}</bdi></>}
        <ProvenanceDetails data={event} />
        {event.due && <> · <bdi dir="ltr">{event.due}</bdi></>}
        {event.assignedTo && <> · {t("product.assignee")} <bdi dir="ltr">{event.assignedTo}</bdi></>}
        {" · "}<bdi>{date.format(new Date(event.at))}</bdi> · <bdi dir="ltr">{event.actor}</bdi>
      </li>)}
    </ol>
  </details>;
}

function available({ code, primaryCode, data }: Row, id: string, today: string): Action[] {
  const actions: Action[] = [];
  if (id === data.owner) {
    if (data.vendor?.state !== "waiting") actions.push("assessVendor");
    if ((data.status === "open" || data.status === "returned") && data.grant && data.grant.until > today) actions.push("collect");
    if (data.status === "open" || data.status === "returned") actions.push("submit");
    if (data.status === "approved") actions.push("renew");
    if (!data.taskDue) actions.push("plan");
    else {
      actions.push("progress");
      if (!data.awaitingVerification) actions.push("complete");
    }
    if (primaryCode === code && (data.requestedUntil ?? "") <= today && (data.acceptedUntil ?? "") <= today) actions.push("request");
    actions.push("assign");
  } else if (id === data.reviewer) {
    if ((data.mappings?.length ?? 0) < 12) actions.push("map");
    if (data.mappings?.length) actions.push("unmap");
    if (data.grant) actions.push("disableSource");
    if (!data.grant || data.grant.until <= today) actions.push("authorizeSource");
    if (data.vendor?.state === "waiting") {
      if (data.vendor.reviewBy > today) actions.push("clearVendor");
      actions.push("flagVendor");
    }
    if (data.status === "pending") actions.push("approve", "return");
    if (data.awaitingVerification) actions.push("verify");
    if ((data.requestedUntil ?? "") > today) actions.push("accept");
    if (data.requestedUntil) actions.push("decline");
    actions.push("applicable", "exclude");
  }
  return actions;
}

export function ShieldPage() {
  const { t, i18n } = useTranslation("common");
  const { user, permissionsHydrated, impersonation } = useAuth();
  const [page, setPage] = useState(1);
  const [filters, setFilters] = useState("");
  const [unapplied, setUnapplied] = useState(false);
  const [selectedUnit, setSelectedUnit] = useState("");
  const client = useQueryClient();
  const canView = !!user?.permissions.includes("Permissions.Shield.Records.View");
  const canEdit = !impersonation && !!user?.permissions.includes("Permissions.Shield.Records.Manage");
  const scope = ["shield", user?.tenant, user?.id, !!impersonation] as const;
  const list = useQuery({
    queryKey: [...scope, page, filters], queryFn: () => getRecords(page, filters),
    enabled: canView && permissionsHydrated, retry: false, gcTime: 0,
  });
  const report = useMutation({ mutationFn: download, retry: false, gcTime: 0 });
  const mutation = useMutation({
    mutationFn: saveRecord,
    onSuccess: () => client.invalidateQueries({ queryKey: scope }),
    retry: false, gcTime: 0,
  });

  function submit(event: FormEvent<HTMLFormElement>, action: Action, row?: Row) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = fields(form);
    const confirmed = values.confirmed === "on";
    delete values.confirmed;
    mutation.mutate({
      ...values, ...(confirmed && { confirmed }), unitId: row?.unitId ?? values.unitId, code: row?.code ?? values.code, version: row?.version ?? 0, action,
    }, { onSuccess: () => form.reset() });
  }

  if (!permissionsHydrated) return <p role="status">{t("product.loading")}</p>;
  if (!canView) return <p role="alert">{t("product.denied")}</p>;
  const error = list.error ?? mutation.error ?? report.error;
  const status = error instanceof ApiRequestError ? error.status : 0;
  const busy = mutation.isPending || list.isFetching;
  const result = list.isError ? undefined : list.data;
  const units = result?.units ?? [];
  const unitName = (id: string) => {
    const unit = units.find(item => item.id === id);
    return (i18n.dir() === "rtl" && unit?.arabicName) || unit?.name || id;
  };
  const options = units.map(unit => <option key={unit.id} value={unit.id}>{unitName(unit.id)}</option>);
  const writable = units.filter(unit => unit.canManage);
  const today = result?.today ?? "";
  return (
    <section className="mx-auto grid min-w-0 max-w-5xl gap-5 text-[var(--color-foreground)]">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="font-display text-2xl font-bold">{t("product.title")}</h1>
          <p className={subtle}>{t("product.summary")}</p>
        </div>
        <Button variant="outline" onClick={() => { mutation.reset(); report.reset(); void list.refetch(); }}>{t("product.retry")}</Button>
      </header>
      {error && <p role="alert" className="text-[var(--color-destructive)]">
        {status === 403 || status === 401 ? t("product.denied") : status === 409 ? t("product.conflict")
          : status === 400 || status === 422 ? t("product.invalid") : t("product.failure")}
      </p>}
      {mutation.isSuccess && <p role="status">{t("product.saved")}</p>}
      <form className={panel} onChange={e => setUnapplied(filterParams(e.currentTarget) !== filters)} onSubmit={e => {
        e.preventDefault(); setFilters(filterParams(e.currentTarget)); setUnapplied(false); setPage(1);
      }}>
        <div className="grid gap-3 sm:grid-cols-3">
          <label>{t("product.unit")}<select name="unitId" className={select} value={selectedUnit}
            onChange={event => setSelectedUnit(event.target.value)}>
            <option value="">{t("product.all")}</option>{options}
          </select></label>
          <label>{t("product.riskCode")}<Input name="risk" dir="ltr" maxLength={64} /></label>
          <label>{t("product.code")}<Input name="code" dir="ltr" maxLength={64} /></label>
          <label>{t("product.owner")}<Input name="owner" dir="ltr" /></label>
          <label>{t("product.status")}<select name="status" className={select}><option value="">{t("product.all")}</option>
            {(["open","pending","returned","approved"] as const).map(s => <option key={s} value={s}>{t(`product.${s}`)}</option>)}
          </select></label>
          <label className="min-w-0">{t("product.remediation")}
            <select name="remediation" className={select} aria-describedby="remediation-help">
              <option value="">{t("product.all")}</option>
              <option value="active">{t("product.activeActions")}</option>
              <option value="late">{t("product.lateActions")}</option>
              <option value="week">{t("product.weekActions")}</option>
            </select>
          </label>
          <label className="min-w-0">{t("product.vendorDeadline")}
            <select name="vendorReview" className={select} aria-describedby="vendor-help">
              <option value="">{t("product.all")}</option>
              <option value="waiting">{t("product.vendorPending")}</option>
              <option value="late">{t("product.vendorLate")}</option>
              <option value="week">{t("product.vendorWeek")}</option>
            </select>
          </label>
          <label className="min-w-0">{t("product.acceptanceExpiry")}
            <select name="acceptance" className={select} aria-describedby="acceptance-help">
              <option value="">{t("product.all")}</option>
              <option value="active">{t("product.acceptanceActive")}</option>
              <option value="month">{t("product.acceptanceMonth")}</option>
              <option value="expired">{t("product.acceptanceExpired")}</option>
            </select>
          </label>
          <label className="self-center"><input type="checkbox" name="overdue" value="true" /> {t("product.controlLate")}</label>
          <label className="self-center"><input type="checkbox" name="mine" value="true" /> {t("product.attention")} <output>{result?.assignedCount}</output></label>
        </div>
        <p id="remediation-help" className={subtle}>{t("product.remediationHelp")}</p>
        <p id="acceptance-help" className={subtle}>{t("product.acceptanceHint")}</p>
        <p id="vendor-help" className={subtle}>{t("product.vendorHelp")}</p>
        <div className="flex flex-wrap items-center gap-3">
          <Button type="submit" disabled={busy}>{t("product.filter")}</Button>
          {!impersonation && <Button type="button" variant="outline" disabled={!result || busy || report.isPending || unapplied}
            onClick={event => {
              const form = event.currentTarget.form;
              if (!form || filterParams(form) !== filters) { setUnapplied(true); return; }
              report.mutate(filters);
            }}>{t("product.download")}</Button>}
          {unapplied && <p className={subtle} role="status">{t("product.unapplied")}</p>}
          {result && <output>{t("product.total")} {result.total} · {t("product.controlLate")} {result.overdueCount}</output>}
        </div>
      </form>
      {canEdit && result && <details className={panel}>
        <summary className="cursor-pointer font-semibold">{t("product.create")}</summary>
        {!writable.length ? <p>{t("product.noUnit")}</p> : <form className="grid gap-3 pt-3" onSubmit={e => submit(e, "create")}>
          <p className={subtle}>{t("product.format")}</p>
          <div className="grid gap-3 sm:grid-cols-2">
            <label>{t("product.unit")}<select name="unitId" className={select} required><option value="" />{writable.map(unit => <option key={unit.id} value={unit.id}>{unitName(unit.id)}</option>)}</select></label>
            <label>{t("product.reviewer")}<Input name="reviewer" required dir="ltr" /></label>
            <label>{t("product.riskCode")}<Input name="riskCode" required maxLength={64} dir="ltr" /></label>
            <label>{t("product.risk")}<Input dir="auto" name="text" required maxLength={160} /></label>
            <label>{t("product.code")}<Input name="code" required maxLength={64} dir="ltr" /></label>
            <label>{t("product.control")}<Input dir="auto" name="control" required maxLength={160} /></label>
            <label>{t("product.due")}<Input name="due" type="date" required /></label>
          </div>
          <Button className="justify-self-start" disabled={busy} type="submit">{t("product.create")}</Button>
        </form>}
      </details>}
      {list.isPending && <p role="status">{t("product.loading")}</p>}
      {result?.items.length === 0 && <p>{t("product.empty")}</p>}
      {result?.items.map(row => {
        const { code, version, data, unitId } = row;
        const actions = canEdit && user && writable.some(unit => unit.id === unitId) ? available(row, user.id, today) : [];
        const late = (data.status !== "approved" && data.due < today) || (data.taskDue && data.taskDue < today)
          || (data.returnDue && data.returnDue < today)
          || (row.primaryCode === code && data.acceptedUntil && data.acceptedUntil <= today);
        return <article className={panel + " wrap-anywhere"} key={[user?.tenant,user?.id,unitId,code,version].join(":")}>
          <header className="flex flex-wrap items-center justify-between gap-2">
            <h2 className="text-lg font-semibold"><bdi>{unitName(unitId)}</bdi> · <bdi dir="ltr">{data.riskCode} / {code}</bdi></h2>
            <strong className="rounded-md bg-[var(--color-primary-soft)] px-3 py-1">{t(`product.${data.status}` as const)}</strong>
          </header>
          <p>{t("product.risk")} · <bdi>{data.risk}</bdi></p>
          <p>{t("product.control")} · <bdi>{data.control}</bdi></p>
          <div className={subtle}>
            <p>{t("product.owner")} · <bdi dir="ltr">{data.owner}</bdi></p>
            <p>{t("product.reviewer")} · <bdi dir="ltr">{data.reviewer}</bdi></p>
          </div>
          <p>{t("product.due")} · <bdi dir="ltr">{data.due}</bdi>
            {late && <strong className="text-[var(--color-destructive)]"> · {t("product.late")}</strong>}
          </p>
          {data.evidence && <p>{t("product.evidence")} · <bdi dir="ltr">{data.evidence}</bdi></p>}
          {data.applicabilityReason && <p>{t(data.applicable ? "product.applicable" : "product.exclude")} · <bdi>{data.applicabilityReason}</bdi></p>}
          {data.returnReason && (data.independentPlan || data.returnReason !== data.task) && <p>
            {t("product.reason")} · <bdi>{data.returnReason}</bdi>
            {data.returnDue && <> · {t("product.due")} <bdi dir="ltr">{data.returnDue}</bdi></>}
            {data.returnRevision && <> · {t("product.revision")} {data.returnRevision}</>}
          </p>}
          {data.task && <p role="status">{t("product.task")} · <bdi>{data.task}</bdi> · <bdi dir="ltr">{data.taskDue}</bdi>
            {!data.independentPlan && data.returnRevision && <> · {t("product.revision")} {data.returnRevision}</>}
            {data.awaitingVerification && <> · {t("product.pendingTask")}</>}</p>}
          {row.primaryCode !== code && <p>{t("product.primary")} <bdi dir="ltr">{row.primaryCode}</bdi></p>}
          {data.requestedUntil && <p>{t(data.requestedUntil <= today ? "product.requestExpired" : "product.requested")} <bdi dir="ltr">{data.requestedUntil}</bdi></p>}
          {data.acceptedUntil && <p>{t(data.acceptedUntil <= today ? "product.expired" : "product.accepted")} <bdi dir="ltr">{data.acceptedUntil}</bdi></p>}
          {data.mappings?.map(link => <ProvenanceDetails key={[link.framework, link.edition, link.requirement].join(":")} data={{ mapping: link }} />)}
          <ProvenanceDetails data={data} today={today} />
          <History row={row} />
          {!!actions.length && <div className="grid gap-2 border-t pt-3">
            <h3 className="font-semibold">{t("product.actions")}</h3>
            {actions.map(action => <details key={action}>
              <summary className="cursor-pointer py-1">{t(`product.${action}` as const)}</summary>
              <form className="grid gap-2 py-2 sm:grid-cols-2" onSubmit={e => submit(e, action, row)}>
                {action === "assign" && <>
                  <label>{t("product.owner")}<Input name="owner" dir="ltr" required defaultValue={data.owner} /></label>
                  <label>{t("product.reviewer")}<Input name="reviewer" dir="ltr" required defaultValue={data.reviewer} /></label>
                </>}
                <AssuranceFields action={action} row={row} />
                {!["approve", "renew", "map", "authorizeSource", "collect"].includes(action) && <label>
                  {t(action === "submit" ? "product.evidence" : action === "return" ? "product.reason" : "product.note")}
                  <Input name="text" maxLength={action === "submit" ? 64 : 160} required dir={action === "submit" ? "ltr" : "auto"} />
                </label>}
                {["plan","request","renew","return","assessVendor","authorizeSource"].includes(action) && <label>
                  {t(action === "assessVendor" ? "product.reviewBy" : action === "request" || action === "authorizeSource" ? "product.until" : "product.due")}
                  <Input name="due" type="date" required min={today} />
                </label>}
                <Button className="self-end justify-self-start" disabled={busy} type="submit">{t(`product.${action}` as const)}</Button>
              </form>
            </details>)}
          </div>}
        </article>;
      })}
      {(page > 1 || result?.more) && <div className="flex flex-wrap items-center justify-between gap-3">
        <Button variant="outline" disabled={busy || page === 1} onClick={() => setPage(page - 1)}>{t("product.previous")}</Button>
        <span>{t("product.page")} {page}</span>
        <Button variant="outline" disabled={busy || !result?.more || page >= 100000} onClick={() => setPage(page + 1)}>{t("product.next")}</Button>
      </div>}
    </section>
  );
}
