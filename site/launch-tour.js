// One real 360 px dashboard capture per language. Desktop scenes remain independent.
(() => {
  function enhance() {
    const tour = document.getElementById("tour");
    const screens = tour?.querySelector(".screens");
    const desktop = screens?.querySelector("#screen");
    const product = tour?.querySelector("[data-walk]")?.dataset.walk;
    if (!desktop || !product || screens.hasAttribute("data-paired")) return;
    const ar = document.documentElement.lang.startsWith("ar");
    const t = (en, arabic) => ar ? arabic : en;
    const scenes = {
      assets: t("An asset registration form and a laptop’s location history", "نموذج تسجيل أصل وسجل موقع حاسوب محمول"),
      docs: t("A draft letter and a search in the correspondence register", "مسودة خطاب وبحث في سجل المراسلات"),
      flow: t("A purchase draft and filtered request totals", "مسودة طلب شراء وإجمالي الطلبات بعد التصفية"),
      geo: t("Two field assets on a coordinate grid with the second point selected", "أصلان ميدانيان على شبكة إحداثيات مع تحديد النقطة الثانية"),
      insight: t("A sales report with date and region filters", "تقرير مبيعات مع مرشّحات التاريخ والمنطقة"),
      projects: t("A capacity warning and a work calendar with weekdays", "تنبيه تجاوز السعة وتقويم لأيام العمل"),
      shield: t("An access review with an evidence approval control", "مراجعة لصلاحيات الوصول وخيار اعتماد الدليل"),
      studio: t("An approved source and its bilingual choices", "مصدر معتمد وخياراته بالعربية والإنجليزية")
    };
    if (!Object.hasOwn(scenes, product)) return;
    const label = t("Mobile web example", "مثال لواجهة الويب على الهاتف");
    const expand = t("Enlarge mobile screenshot", "تكبير صورة واجهة الهاتف");
    const sample = t("Sample data", "بيانات تجريبية");
    const figure = document.createElement("figure");
    figure.className = "tour-phone";
    figure.innerHTML = '<a class="phone-preview"><span class="phone-frame">' +
      '<span class="phone-glass"><img width="360" height="812" loading="lazy" decoding="async" alt=""></span></span>' +
      '<span class="phone-expand" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">' +
      '<path d="M3 10V3h7m4 0h7v7m0 4v7h-7m-4 0H3v-7"/></svg></span></a>' +
      '<figcaption><strong></strong><span></span></figcaption>';
    const link = figure.querySelector("a");
    const shot = link.querySelector("img");
    const caption = figure.querySelector("figcaption span");
    figure.querySelector("strong").textContent = label;
    link.title = expand;
    function update() {
      const selected = tour.querySelector("[data-shot][aria-pressed=true]")?.dataset.shot;
      const lang = selected === "ar" || selected === "en" ? selected : ar ? "ar" : "en";
      const mode = document.documentElement.dataset.theme;
      if (shot.dataset.locale === lang && shot.dataset.theme === mode) return;
      shot.dataset.theme = mode;
      shot.dataset.locale = lang;
      const language = lang === "ar" ? t("Arabic", "العربية") : t("English", "الإنجليزية");
      shot.alt = scenes[product] + " · " + language;
      caption.textContent = language + " · " + sample;
      link.setAttribute("aria-label", expand + " · " + shot.alt + " · " + sample);
      shot.src = link.href = "showcase/mobile-" + lang + "-" + mode + ".png";
    }
    // Keep the original desktop tour operable even if a local copy lacks a phone image.
    shot.addEventListener("error", () => {
      figure.hidden = true;
      screens.removeAttribute("data-paired");
    });
    shot.addEventListener("load", () => {
      figure.hidden = false;
      screens.setAttribute("data-paired", "");
    });
    screens.append(figure);
    screens.setAttribute("data-paired", "");
    update();
    document.addEventListener("ghayl:theme", update);
    const changes = new MutationObserver(update);
    for (const choice of tour.querySelectorAll("[data-shot]")) {
      changes.observe(choice, { attributes: true, attributeFilter: ["aria-pressed"] });
    }

    if ("IntersectionObserver" in window) {
      const entrance = new IntersectionObserver(entries => {
        if (!entries.some(entry => entry.isIntersecting)) return;
        entrance.disconnect();
        if (document.documentElement.dataset.motion !== "off" &&
            !matchMedia("(prefers-reduced-motion: reduce)").matches) {
          figure.classList.add("phone-enter");
          figure.addEventListener("animationend", () => figure.classList.remove("phone-enter"), { once: true });
        }
      }, { threshold: 0.12 });
      entrance.observe(figure);
    }

    const dialog = document.createElement("dialog");
    if (!dialog.showModal) return;
    dialog.id = "phone-inspector";
    dialog.setAttribute("aria-labelledby", "phone-scene");
    dialog.innerHTML = '<div class="phone-tools"><strong id="phone-scene"></strong><button type="button" class="phone-scale"></button>' +
      '<button type="button" class="phone-close"></button></div>' +
      '<div class="phone-pan" tabindex="0" role="region"><img width="360" height="812" alt=""></div>';
    const close = dialog.querySelector(".phone-close");
    const scale = dialog.querySelector(".phone-scale");
    const pan = dialog.querySelector(".phone-pan");
    const image = pan.querySelector("img");
    const heading = dialog.querySelector("strong");
    const appearance = document.createElement("button");
    appearance.type = "button";
    appearance.dataset.tourTheme = "";
    scale.before(appearance);
    document.addEventListener("ghayl:theme", () => {
      if (dialog.open) {
        image.src = shot.src;
        image.alt = shot.alt;
      }
    });
    close.textContent = t("Close", "إغلاق");
    pan.setAttribute("aria-label", t("Use the arrow keys to move around the screenshot.", "استخدم الأسهم للتنقّل داخل الصورة."));
    function zoom(large) {
      const ratio = large ? 1.5 : 1 / 1.5;
      const center = pan.scrollTop + pan.clientHeight / 2;
      pan.classList.toggle("phone-zoom", large);
      scale.textContent = large ? t("Fit width", "ملاءمة العرض") : t("Zoom in", "تكبير");
      pan.scrollTop = center * ratio - pan.clientHeight / 2;
      pan.scrollLeft = large ? (pan.scrollWidth - pan.clientWidth) / 2 : 0;
    }
    scale.addEventListener("click", () => zoom(!pan.classList.contains("phone-zoom")));
    close.addEventListener("click", () => dialog.close());
    dialog.addEventListener("keydown", event => {
      if (event.ctrlKey || event.metaKey || event.altKey) return;
      if (event.key === "+" || event.key === "=") zoom(true);
      if (event.key === "-" || event.key === "0") zoom(false);
    });
    dialog.addEventListener("close", () => {
      // Native focus restoration happens before the queued close event.
      // Never take focus back from the next control or a reopened inspector.
      if (!dialog.open && (document.activeElement === document.body || dialog.contains(document.activeElement))) {
        link.focus({ preventScroll: true });
      }
    });
    tour.append(dialog);
    link.setAttribute("aria-haspopup", "dialog");
    link.addEventListener("click", event => {
      if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      event.preventDefault();
      image.src = shot.src;
      image.alt = shot.alt;
      heading.textContent = label + " · " + caption.textContent;
      dialog.showModal();
      document.dispatchEvent(new Event("ghayl:controls"));
      zoom(false);
      pan.scrollTop = 0;
      close.focus();
    });
  }
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", enhance, { once: true });
  else enhance();
})();
