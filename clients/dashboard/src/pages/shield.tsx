import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { getRecords, saveRecord, type Change } from "@/api/shield";

const panel = "grid min-w-0 gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const subtle = "text-sm text-[var(--color-muted-foreground)]";

export function ShieldPage() {
  const { t, i18n } = useTranslation("common");
  const { user, permissionsHydrated, impersonation } = useAuth();
  const [page, setPage] = useState(1);
  const client = useQueryClient();
  const canView = !!user?.permissions.includes("Permissions.Shield.Records.View");
  const canEdit = !impersonation && !!user?.permissions.includes("Permissions.Shield.Records.Manage");
  const scope = ["shield", user?.tenant, user?.id] as const;
  const list = useQuery({
    queryKey: [...scope, page], queryFn: () => getRecords(page),
    enabled: canView && permissionsHydrated, retry: false, gcTime: 0,
  });
  const mutation = useMutation({
    mutationFn: saveRecord,
    onSuccess: () => client.invalidateQueries({ queryKey: scope }),
    retry: false, gcTime: 0,
  });

  function submit(event: FormEvent<HTMLFormElement>, action: Change["action"], code?: string, version = 0) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = Object.fromEntries(Array.from(new FormData(form), ([key, value]) => [key, String(value)] as const));
    mutation.mutate({
      ...fields, code: code ?? String(fields.code), version, action,
    }, { onSuccess: () => form.reset() });
  }

  if (!permissionsHydrated) return <p role="status">{t("product.loading")}</p>;
  if (!canView) return <p role="alert">{t("product.denied")}</p>;
  const error = list.error ?? mutation.error;
  const status = error instanceof ApiRequestError ? error.status : 0;
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeZone: "Asia/Muscat" });
  const busy = mutation.isPending;

  return (
    <section className="mx-auto grid max-w-5xl gap-5 text-[var(--color-foreground)]">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="font-display text-2xl font-bold">{t("product.title")}</h1>
          <p className={subtle}>{t("product.summary")}</p>
        </div>
        <Button variant="outline" onClick={() => { mutation.reset(); void list.refetch(); }}>{t("product.retry")}</Button>
      </header>
      {error && <p role="alert" className="text-[var(--color-destructive)]">
        {status === 403 || status === 401 ? t("product.denied") : status === 409 ? t("product.conflict")
          : status === 400 || status === 422 ? t("product.invalid") : t("product.failure")}
      </p>}
      {mutation.isSuccess && <p role="status">{t("product.saved")}</p>}
      {canEdit && !list.isError && <form className={panel} onSubmit={e => submit(e, "create")}>
        <p className={subtle}>{t("product.format")}</p>
        <div className="grid gap-3 sm:grid-cols-2">
          <label>{t("product.code")}<Input name="code" required maxLength={64} dir="ltr" /></label>
          <label>{t("product.risk")}<Input dir="auto" name="text" required maxLength={160} /></label>
          <label>{t("product.control")}<Input dir="auto" name="control" required maxLength={160} /></label>
          <label>{t("product.due")}<Input name="due" type="date" required /></label>
        </div>
        <Button className="justify-self-start" disabled={busy} type="submit">{t("product.create")}</Button>
      </form>}
      {list.isPending && <p role="status">{t("product.loading")}</p>}
      {!list.isError && list.data?.items.length === 0 && <p>{t("product.empty")}</p>}
      {!list.isError && list.data?.items.map(({ code, version, data }) => (
        <article className={panel + " wrap-anywhere"} key={code + ":" + version}>
          <h2 className="font-mono text-lg font-semibold"><bdi dir="ltr">{code}</bdi></h2>
          <p>{t("product.risk")} · <bdi>{data.risk}</bdi></p>
          <p>{t("product.control")} · <bdi>{data.control}</bdi></p>
          <p className={subtle}>{t("product.owner")} · <bdi dir="ltr">{data.owner}</bdi></p>
          <strong>{t(`product.${data.status}` as const)}</strong>
          {data.due && <p className={subtle}>{t("product.due")} · <bdi>{data.due}</bdi>
            {data.due < (list.data?.today ?? "") && data.status !== "approved" && <strong className="text-[var(--color-destructive)]"> · {t("product.late")}</strong>}
          </p>}
          <details>
            <summary className="cursor-pointer">{t("product.history")} ({data.history.length})</summary>
            <ol className="grid gap-2 pt-2">
              {data.history.map((item, index) => (
                <li key={index} className={subtle}>
                  <span>{t(`product.${item.action}` as const)} · </span>
                  <bdi>{item.note}</bdi> · {date.format(new Date(item.at))} · <bdi dir="ltr">{item.actor}</bdi>
                </li>
              ))}
            </ol>
          </details>
          {canEdit && user?.id === data.owner && (data.status === "open" || data.status === "returned") &&
            <form className="flex flex-wrap items-end gap-2" onSubmit={e => submit(e, "submit", code, version)}>
              <label>{t("product.evidence")}<Input name="text" maxLength={64} required dir="ltr" /></label>
              <Button disabled={busy} type="submit">{t("product.submit")}</Button>
            </form>}
          {canEdit && user?.id !== data.owner && data.status === "pending" && <>
            <p>{t("product.evidence")} · <bdi>{data.history.at(-1)?.note}</bdi></p>
            <form onSubmit={e => submit(e, "approve", code, version)}>
              <Button disabled={busy} type="submit">{t("product.approve")}</Button>
            </form>
            <form className="flex flex-wrap items-end gap-2" onSubmit={e => submit(e, "return", code, version)}>
              <label>{t("product.reason")}<Input name="text" maxLength={160} required dir="auto" /></label>
              <Button variant="outline" disabled={busy} type="submit">{t("product.return")}</Button>
            </form>
          </>}
        </article>
      ))}
      {(page > 1 || list.data?.more) && <div className="flex flex-wrap items-center justify-between gap-3">
        <Button variant="outline" disabled={busy || page === 1} onClick={() => setPage(page - 1)}>{t("product.previous")}</Button>
        <span>{t("product.page")} {page}</span>
        <Button variant="outline" disabled={busy || !list.data?.more} onClick={() => setPage(page + 1)}>{t("product.next")}</Button>
      </div>}
    </section>
  );
}
