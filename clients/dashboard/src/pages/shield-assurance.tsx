import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Input } from "@/components/ui/input";
import type { Action, Provenance, Row } from "@/api/shield";

const select = "block h-9 w-full min-w-0 rounded-lg border bg-[var(--color-card)] px-2 text-sm";
const note = "text-sm text-[var(--color-muted-foreground)] sm:col-span-2";

export function ProvenanceDetails({ data, today }: { data: Provenance; today?: string }) {
  const { t } = useTranslation("common");
  const { mapping, vendor, grant, receipt } = data;
  if (!(mapping || vendor || grant || receipt)) return null;
  return <div className="grid gap-2 rounded-lg border border-[var(--color-border)] p-3 text-sm wrap-anywhere">
    {mapping && <p><strong>{t("product.framework")}</strong> · <bdi dir="ltr">{mapping.framework} / {mapping.edition} / {mapping.requirement}</bdi>
      <br />{t("product.source")} · <bdi dir="ltr">{mapping.source}</bdi> · {t("product.license")} · <bdi dir="ltr">{mapping.license}</bdi></p>}
    {grant && <p><strong>{t("product.source")}</strong> · <bdi dir="ltr">{grant.source}</bdi> · {t("product.authorization")} · <bdi dir="ltr">{grant.authorization}</bdi>
      <br /><bdi dir="ltr">{grant.authorizedAt}</bdi> · {t("product.until")} <bdi dir="ltr">{grant.until}</bdi>
      {today && grant.until <= today && <> · {t("product.sourceExpired")}</>}</p>}
    {vendor && <div>
      <strong>{t("product.vendor")} · <bdi dir="ltr">{vendor.vendor}</bdi></strong> · {t(`product.${vendor.exposure}` as const)} · {t(`product.${vendor.state}` as const)}
      <p><bdi dir="ltr">#{vendor.revision} · {vendor.reference}</bdi> · <bdi>{vendor.assessment}</bdi></p>
      {vendor.reason && <p>{t("product.reason")} · <bdi>{vendor.reason}</bdi></p>}
      <p>{t("product.reviewBy")} · <bdi dir="ltr">{vendor.reviewBy}</bdi>
        {today && vendor.state === "waiting" && vendor.reviewBy <= today && <strong> · {t("product.vendorLate")}</strong>}</p>
    </div>}
    {receipt && <div>
      <strong>{t("product.receipt")} · <bdi dir="ltr">#{receipt.revision} · {receipt.reference}</bdi></strong>
      <p>{t("product.source")} · <bdi dir="ltr">{receipt.grant.source}</bdi> · {t("product.authorization")} · <bdi dir="ltr">{receipt.grant.authorization}</bdi></p>
      <p>{t("product.checks")} · <bdi dir="ltr">{receipt.passed} / {receipt.total}</bdi> · <bdi dir="ltr">{receipt.capturedAt}</bdi></p>
      <p>{t("product.digest")} · <bdi dir="ltr">{receipt.sha256}</bdi></p>
    </div>}
  </div>;
}

export function AssuranceFields({ action, row }: { action: Action; row: Row }) {
  const { t } = useTranslation("common");
  const [selection, setSelection] = useState(0);
  const [manifest, setManifest] = useState("");
  function identifier(name: "vendor" | "reference" | "framework" | "edition" | "requirement" | "source" | "authorization", license = false) {
    return <label>{license ? t("product.license") : t(`product.${name}` as const)}
      <Input name={name} dir="ltr" pattern={"[A-Za-z0-9_\\-]{1,64}"} maxLength={64} required />
    </label>;
  }
  if (action === "map" || action === "authorizeSource") return <>
    <p className={note}>{t(action === "map" ? "product.mapHelp" : "product.sourceHelp")}</p>
    {action === "map" && <>{identifier("framework")}{identifier("edition")}{identifier("requirement")}</>}
    {identifier("source")}{identifier("authorization", action === "map")}
    <label className="sm:col-span-2"><input name="confirmed" type="checkbox" required /> {t("product.confirmRights")}</label>
  </>;
  if (action === "unmap") {
    const mapping = row.data.mappings?.[selection];
    return <>
      <label>{t("product.requirement")}<select className={select} dir="ltr" value={selection} onChange={e => setSelection(Number(e.target.value))}>
        {row.data.mappings?.map((item, index) => <option value={index} key={index}>{item.framework} / {item.edition} / {item.requirement}</option>)}
      </select></label>
      <input type="hidden" name="framework" value={mapping?.framework} />
      <input type="hidden" name="edition" value={mapping?.edition} />
      <input type="hidden" name="requirement" value={mapping?.requirement} />
    </>;
  }
  if (action === "assessVendor") return <>
    {identifier("vendor")}{identifier("reference")}
    <label>{t("product.exposure")}<select className={select} name="exposure" required defaultValue="">
      <option value="" />
      {(["limited", "sensitive", "privileged"] as const).map(level => <option key={level} value={level}>{t(`product.${level}` as const)}</option>)}
    </select></label>
  </>;
  if (action === "collect") return <>
    <p className={note}>{t("product.importHelp")} <bdi dir="ltr">{row.unitId} / {row.code}</bdi></p>
    <label className="min-w-0 sm:col-span-2">{t("product.receipt")}
      <input className="block w-full min-w-0" type="file" accept=".json,application/json" required onChange={e => {
        const input = e.currentTarget;
        const file = input.files?.[0];
        setManifest("");
        input.setCustomValidity(t("product.invalidReport"));
        if (!file || !file.size || file.size > 4096) {
          input.reportValidity();
          return;
        }
        const reader = new FileReader();
        reader.onload = () => {
          if (file !== input.files?.[0] || typeof reader.result !== "string") return;
          setManifest(reader.result.split(",")[1]);
          input.setCustomValidity("");
        };
        reader.onerror = () => input.reportValidity();
        reader.readAsDataURL(file);
      }} />
    </label>
    <input name="manifest" type="hidden" value={manifest} />
  </>;
  return null;
}
