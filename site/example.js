// All illustrations use fixed examples. Never read workspace records or store choices.
(() => {
  const lab = document.querySelector(".lab");
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const tone = "var(--tone)", bg = "var(--paper)", panel = "var(--panel)";
  const line = "var(--line)", ink = "var(--ink)", sub = "var(--sub)";
  const rect = (x, y, w, h, fill, r = 6, stroke = "none", opacity = 1) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const path = (d, stroke = tone, width = 2, fill = "none", dash = "", opacity = 1) =>
    `<path d="${d}" stroke="${stroke}" stroke-width="${width}" fill="${fill}" stroke-dasharray="${dash}" opacity="${opacity}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const dot = (x, y, r, fill = tone, stroke = "none", opacity = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const label = (x, y, value, cls = "") =>
    `<text x="${x}" y="${y}" class="${cls}" text-anchor="middle" direction="${/[\u0600-\u06ff]/.test(value) ? "rtl" : "ltr"}">${value}</text>`;
  const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join("");
  const scenarios = [t("14 June","١٤ يونيو"),t("15 June","١٥ يونيو"),t("16 June","١٦ يونيو")];
  function illustrate(i) {
    const ring = repeat(60,k=>{
      const a = k*Math.PI/30, r = k%5 ? 98 : 91;
      return path(`M${156+Math.cos(a)*r} ${143+Math.sin(a)*r}L${156+Math.cos(a)*106} ${143+Math.sin(a)*106}`,
        k%5===0 ? tone : sub, k%5===0 ? 3 : 1);
    });
    const days = repeat(3,k=>{
      const y = 72 + k*71;
      return rect(301,y-29,204,56,i===k?tone:panel,11,line) +
        label(349,y+6,scenarios[k],i===k?"cut":"muted") +
        label(449,y+6,k?t("Expired","منتهٍ"):t("Active","سارٍ"),i===k?"cut":"bright");
    });
    return [ring+dot(156,143,80,panel,line) + label(156,115,"R-01","number") +
      label(156,155,"00:00","value bright") + label(156,184,t("Muscat","مسقط"),"muted") + days,
      [t("Acceptance active.","قبول الخطر سارٍ."),t("Expired at midnight.","انتهى القبول عند منتصف الليل."),t("Already expired.","انتهى القبول سابقًا.")][i],
      t("A risk accepted until 15 June returns to the overdue queue at the start of that date in Muscat.",
        "يعود الخطر المقبول حتى ١٥ يونيو إلى قائمة المتأخرات في بداية ذلك اليوم بتوقيت مسقط.")];
  }
  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    choices.append(b);
    return b;
  });
  function select(index) {
    const [drawing, title, detail] = illustrate(index);
    view.innerHTML = `<svg class="play" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  select(1);
  lab.hidden = false;
})();
