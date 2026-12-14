// Case studies run locally. No example sends a request to a tenant.
(() => {
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const number = new Intl.NumberFormat(ar ? "ar-OM-u-nu-arab" : "en");
  const count = (a, b) => number.format(a) + t(" of ", " من ") + number.format(b);
  const one = selector => document.querySelector(selector);
  const all = selector => Array.from(document.querySelectorAll(selector));

  // The static list includes every explanation when JavaScript is disabled.
  const choices = all("#case .case-option");
  const feedback = one(".case-feedback");
  for (const item of choices) {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "case-choice";
    button.setAttribute("aria-pressed", "false");
    const label = item.querySelector(".case-label");
    button.append(...label.childNodes);
    label.replaceWith(button);
    const explanation = item.querySelector(".explanation");
    explanation.hidden = true;
    button.addEventListener("click", () => {
      for (const choice of choices) {
        choice.querySelector("button").setAttribute("aria-pressed", String(choice === item));
      }
      feedback.replaceChildren(explanation.cloneNode(true));
      feedback.firstElementChild.hidden = false;
    });
  }

  const table = one("#records table");
  const rows = Array.from(table.tBodies[0].rows);
  const picker = one("#record-status");
  function renderRows() {
    let visible = 0;
    for (const row of rows) {
      row.hidden = picker.value !== "all" && row.dataset.group !== picker.value;
      if (!row.hidden) visible++;
    }
    one("#record-count").textContent = count(visible, rows.length);
  }
  picker.addEventListener("change", renderRows);
  one(".record-tools").hidden = false;
  renderRows();

  for (const box of all(".guide-terminal")) {
    const copy = box.querySelector("button");
    const code = box.querySelector("code");
    const label = copy.textContent;
    let timer;
    copy.hidden = false;
    copy.addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText(code.textContent);
        copy.textContent = t("Copied", "تم النسخ");
      } catch {
        const selection = window.getSelection();
        const range = document.createRange();
        range.selectNodeContents(code);
        selection.removeAllRanges();
        selection.addRange(range);
        copy.textContent = t("Copy selected text", "انسخ النص المحدّد");
      }
      clearTimeout(timer);
      timer = setTimeout(() => { copy.textContent = label; }, 3000);
    });
  }

  const checks = all("#rollout input[type=checkbox]");
  const meter = one("#rollout progress");
  function progress() {
    const n = checks.filter(check => check.checked).length;
    meter.value = n;
    one("#review-count").textContent = count(n, checks.length);
  }
  for (const check of checks) check.addEventListener("change", progress);
  one("#review-progress").hidden = false;
  progress();
  window.addEventListener("pageshow", () => { renderRows(); progress(); });
})();
