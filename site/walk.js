// Offline product tour. No API, storage, account or session is required.
(() => {
  const box = document.querySelector("[data-walk]");
  if (!box) return;
  const $ = id => document.getElementById(id);
  const ar = document.documentElement.lang === "ar";
  const tr = (a, b) => ar ? a : b;
  const fmt = new Intl.NumberFormat(ar ? "ar-OM" : "en", { maximumFractionDigits: 3 });
  const money = new Intl.NumberFormat(ar ? "ar-OM" : "en", {style: "currency", currency: "OMR"});
  const langButtons = [...document.querySelectorAll("[data-shot]")];
  const sceneButtons = [...document.querySelectorAll("[data-view]")];
  let view = "focus";
  let locale = ar ? "ar" : "en";
  function renderScene() {
    const img = $("screen");
    const mode = document.documentElement.dataset.theme;
    const scene = view === "focus" ? "focus" : "desktop";
    const url = "showcase/" + scene + "-" + locale + "-" + mode + ".png";
    const caption = sceneButtons.find(b => b.dataset.view === view).textContent + " · " +
      langButtons.find(b => b.dataset.shot === locale).textContent;
    for (const b of sceneButtons) b.setAttribute("aria-pressed", String(b.dataset.view === view));
    for (const b of langButtons) b.setAttribute("aria-pressed", String(b.dataset.shot === locale));
    if (img.getAttribute("src") !== url) img.src = $("full").href = url;
    $("caption").textContent = caption;
    img.alt = caption + " · " + sceneButtons.find(b => b.dataset.view === view).dataset.detail;
  }
  langButtons.forEach(b => b.onclick = () => {locale = b.dataset.shot; renderScene();});
  sceneButtons.forEach(b => b.onclick = () => {view = b.dataset.view; renderScene();});
  document.addEventListener("ghayl:theme", renderScene);
  renderScene();
  const fields = [...box.querySelectorAll("input")];
  const out = $("walk-result");
  function show() {
    if (fields.some(i => !i.validity.valid)) {
      out.textContent = tr("تحقّق من القيم وحدودها.", "Check each value and its range.");
      return;
    }
    const values = fields.map(i => i.type === "checkbox" ? i.checked : i.valueAsNumber);
    const [a,b,c] = values;
    let value;
    switch (box.dataset.walk) {
      case "projects": {
        const margin = Math.round((a - b - c) * 100) / 100;
        value = margin === 0 ? tr("التوافر مستنفد بالكامل", "Exactly at capacity") :
          (margin < 0 ? tr("عجز بالساعات", "Hours over capacity") : tr("ساعات متاحة", "Hours remaining")) + " · " + fmt.format(Math.abs(margin));
        break;
      }
      case "flow":
        value = a >= b ? tr("تُدرج مرحلة المالية", "Finance review included") : tr("تُتخطّى مرحلة المالية", "Finance review skipped");
        break;
      case "geo":
        value = a <= b ? tr("داخل النطاق", "Inside the radius") : tr("خارج النطاق", "Outside the radius");
        break;
      case "assets":
        value = money.format((a * Math.round(b * 1000) + Math.round(c * 1000)) / 1000);
        break;
      case "insight":
        value = a === 0 ? tr("لا توجد نسبة من أساس صفري", "Undefined for a zero baseline") :
          new Intl.NumberFormat(ar ? "ar-OM" : "en", { style:"percent", maximumFractionDigits:2, signDisplay:"exceptZero" }).format((b-a)/a);
        break;
      default: {
        const done = values.filter(Boolean).length;
        value = fmt.format(done) + " / " + fmt.format(fields.length) + " · " + (values.every(Boolean) ?
          tr("اكتملت قائمة التحقق", "Checklist complete") : tr("بقيت شروط للمراجعة", "Checks remaining"));
      }
    }
    out.textContent = value;
  }
  box.addEventListener("submit", e => e.preventDefault());
  box.addEventListener("input", show);
  box.addEventListener("reset", () => requestAnimationFrame(show));
  show();
})();