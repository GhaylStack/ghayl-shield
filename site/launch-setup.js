// Local instructions only. No platform fingerprinting, requests or command execution.
(() => {
  function enhance() {
    const root = document.getElementById("start");
    const source = document.querySelector("a[data-source-zip]");
    const product = document.querySelector("[data-walk]")?.dataset.walk;
    if (!root || root.hasAttribute("data-launch") || !source || !/^[a-z]+$/.test(product || "")) return;
    const [intro, fallback] = root.children;
    const links = intro?.querySelector(".guide-links");
    const archive = links?.querySelector('a[data-source-zip], a[href$=".zip"]');
    if (!archive || !fallback?.querySelector(".guide-terminal")) return;

    const ar = document.documentElement.lang.startsWith("ar");
    const t = (en, arabic) => ar ? arabic : en;
    const number = new Intl.NumberFormat(ar ? "ar-OM-u-nu-arab" : "en");
    const make = (tag, cls, text) => {
      const el = document.createElement(tag);
      if (cls) el.className = "launch-" + cls;
      if (text) el.textContent = text;
      return el;
    };
    const button = (cls, text) => {
      const el = make("button", cls, text);
      el.type = "button";
      return el;
    };
    const icon = path => {
      const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
      const line = document.createElementNS(svg.namespaceURI, "path");
      line.setAttribute("d", path);
      svg.setAttribute("viewBox", "0 0 24 24");
      svg.setAttribute("aria-hidden", "true");
      svg.append(line);
      return svg;
    };

    const folder = make("div", "folder");
    const path = make("code");
    path.dir = "ltr";
    const location = make("span");
    folder.append(icon("M3 6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2ZM3 10h18"), location, path);

    const wizard = make("div", "wizard");
    wizard.setAttribute("role", "group");
    wizard.setAttribute("aria-label", t("Local setup", "التشغيل المحلي"));
    const picker = make("fieldset", "platforms");
    picker.append(make("legend", null, t("Choose your operating system", "اختر نظام التشغيل")));
    const platforms = [
      ["Windows", "M3 5h18v12H3ZM12 17v3m-5 0h10"],
      ["macOS", "M5 16V5h14v11M2 17h20l-2 2H4Z"],
      ["Linux", "M3 4h18v16H3Zm4 5 3 3-3 3m6 0h4"]
    ];
    let platform = "Windows";
    let step = 0;
    for (const [name, shape] of platforms) {
      const label = make("label");
      const radio = make("input");
      radio.type = "radio";
      radio.name = "launch-platform";
      radio.value = name;
      radio.checked = name === platform;
      radio.autocomplete = "off";
      radio.addEventListener("change", () => {
        if (!radio.checked) return;
        platform = name;
        step = 0;
        render();
      });
      const face = make("span", null, name);
      face.dir = "ltr";
      face.prepend(icon(shape));
      label.append(radio, face);
      picker.append(label);
    }

    const rail = make("div", "steps");
    rail.setAttribute("role", "group");
    rail.setAttribute("aria-label", t("Setup steps", "خطوات التشغيل"));
    const labels = [t("Check", "الفحص"), t("Launch", "التشغيل"), t("Open", "الدخول")];
    const steps = labels.map((label, index) => {
      const control = button("step", label);
      control.prepend(make("span", null, number.format(index + 1)));
      control.addEventListener("click", () => {
        step = index;
        render();
      });
      rail.append(control);
      return control;
    });

    const title = make("h3");
    title.setAttribute("aria-live", "polite");
    const instructions = make("p");
    const terminal = make("div", "terminal");
    const bar = make("div", "bar");
    const shell = make("span");
    const copy = button("copy");
    const copyLabel = make("span");
    copyLabel.setAttribute("role", "status");
    const copyText = t("Copy", "نسخ");
    copy.append(icon("M9 9h11v12H9ZM5 15H3V3h12v2"), copyLabel);
    const pre = make("pre");
    pre.dir = "ltr";
    const code = make("code");
    pre.append(code);
    bar.append(shell, copy);
    terminal.append(bar, pre);
    const hint = make("p", "hint");
    const footer = make("div", "controls");
    const back = button("back", t("Back", "السابق"));
    const next = button("next");
    footer.append(back, next);
    wizard.append(picker, rail, title, instructions, terminal, hint, footer);

    let timer;
    let revision = 0;
    copy.addEventListener("click", async () => {
      const current = revision;
      try {
        await navigator.clipboard.writeText(code.textContent);
        if (current !== revision) return;
        copyLabel.textContent = t("Copied", "تم النسخ");
      } catch {
        if (current !== revision) return;
        const selection = window.getSelection();
        const range = document.createRange();
        range.selectNodeContents(code);
        selection.removeAllRanges();
        selection.addRange(range);
        copyLabel.textContent = t("Copy selection", "انسخ المحدّد");
      }
      clearTimeout(timer);
      timer = setTimeout(() => { copyLabel.textContent = copyText; }, 3000);
    });

    function render() {
      revision++;
      clearTimeout(timer);
      copyLabel.textContent = copyText;
      const windows = platform === "Windows";
      const linux = platform === "Linux";
      const desktop = t("Start Docker Desktop with Linux containers.", "شغّل Docker Desktop في وضع حاويات لينكس.");
      const engine = t("Start a local Docker engine running Linux containers.", "شغّل محرّك Docker محليًا لتشغيل حاويات لينكس.");
      const host = windows ? "PowerShell" : "Bash";
      path.textContent = (windows ? "C:\\src\\" : "~/src/") + "ghayl-" + product + "-2026.12";
      location.textContent = t("Example extraction folder", "مثال لمجلد فك الضغط");
      const views = [
        {
          title: t("Check your tools", "تحقّق من الأدوات"),
          text: (linux ? engine : desktop) + " " + (windows
            ? t("Open PowerShell in the extracted folder containing run-local.cmd.", "افتح PowerShell في المجلد المستخرج الذي يحتوي على ‎run-local.cmd‎.")
            : t("Open a terminal in the extracted folder containing run-local.sh.", "افتح الطرفية في المجلد المستخرج الذي يحتوي على ‎run-local.sh‎.")),
          command: windows ? ".\\run-local.cmd -CheckOnly"
            : "dotnet --version &&\nnode --version &&\nnpm --version &&\ndocker info --format '{{.OSType}}'",
          note: windows
            ? t("Continue when the checks pass. This checks ports and tools without installing packages or starting the app.",
                "انتقل إلى التشغيل بعد نجاح الفحص. يتحقّق الأمر من المنافذ والأدوات دون تثبيت الحزم أو تشغيل التطبيق.")
            : t("Compare the versions with the requirements. Docker should print “linux”. These commands do not check ports.",
                "قارن الإصدارات بالمتطلبات. يُفترض أن يعرض Docker كلمة ‎linux‎. هذه الأوامر لا تفحص المنافذ.")
        },
        {
          title: t("Start Aspire", "شغّل آسباير"),
          text: t("Run the launcher in the same folder. The first launch downloads dependencies, creates persistent storage and applies database migrations.",
                  "نفّذ أمر التشغيل من المجلد نفسه. تُنزَّل التبعيات في أول تشغيل وتُنشأ مساحة تخزين دائمة وتُطبَّق ترحيلات قاعدة البيانات."),
          command: windows ? ".\\run-local.cmd" : "bash run-local.sh",
          note: t("Keep the terminal open. Follow the Aspire dashboard link it prints and keep the sign-in link private.",
                  "اترك الطرفية مفتوحة. افتح رابط لوحة آسباير الذي يظهر فيها واحتفظ برابط الدخول لنفسك.")
        },
        {
          title: t("Open the organization dashboard", "افتح لوحة المؤسسة"),
          text: t("In Aspire, wait for DbMigrator to finish and the API to become ready. Open Dashboard from Resources and sign in with a local test account.",
                  "في آسباير، انتظر اكتمال ‎DbMigrator‎ وجاهزية الواجهة البرمجية. افتح ‎Dashboard‎ من قائمة الموارد وسجّل الدخول بحساب اختبار محلي."),
          command: "http://localhost:5174/" + product,
          note: t("Use the port assigned by Aspire if it differs. To stop the launcher, press Ctrl+C in the terminal.",
                  "إذا اختلف المنفذ فاستخدم المنفذ الذي يحدّده آسباير. لإيقاف المشغّل اضغط ‎Ctrl+C‎ في الطرفية.")
        }
      ];
      steps.forEach((control, index) => {
        if (index === step) control.setAttribute("aria-current", "step");
        else control.removeAttribute("aria-current");
      });
      const view = views[step];
      title.textContent = view.title;
      instructions.textContent = view.text;
      code.textContent = view.command;
      shell.textContent = step === 2 ? t("Example URL", "مثال للرابط") : host;
      hint.textContent = view.note;
      back.disabled = step === 0;
      next.textContent = [t("Launch instructions", "تعليمات التشغيل"), t("Sign-in instructions", "تعليمات الدخول"), t("Start over", "العودة للبداية")][step];
      next.append(icon(step === 2 ? "M3 11a9 9 0 1 1 3 8M3 4v7h7" : "M4 12h16m-7-7 7 7-7 7"));
    }
    function move(index) {
      step = index;
      render();
      steps[step].focus();
    }
    back.addEventListener("click", () => move(step - 1));
    next.addEventListener("click", () => move((step + 1) % steps.length));

    render();
    archive.href = source.href;
    archive.classList.add("launch-download");
    intro.querySelector("p + p")?.classList.add("launch-overview");
    links.before(folder);
    fallback.classList.add("launch-fallback");
    root.append(wizard);
    root.setAttribute("data-launch", "");
  }
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", enhance, { once: true });
  else enhance();
})();
