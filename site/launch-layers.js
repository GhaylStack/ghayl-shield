// The static cards remain usable offline, without JavaScript or on other pages.
(() => {
  const architecture = document.getElementById("architecture");
  const technology = document.getElementById("technology");
  const grid = architecture?.querySelector(":scope > .grid");
  const guides = grid?.querySelectorAll("a.card");
  const development = technology?.querySelector(":scope > a.secondary");
  if (guides?.length !== 3 || !development || architecture.querySelector(".gs-trace")) return;

  const ar = document.documentElement.lang.startsWith("ar");
  const t = (en, arabic) => ar ? arabic : en;
  const products = {
    assets: ["Assets", "assets/records?unitId={uuid}", "Assets.Records.View",
      t("Open the asset register", "افتح سجل الأصول"),
      t("Choose an active unit to review the assets in its custody before a stocktake.", "اختر وحدة تنظيمية نشطة لمراجعة الأصول التي في عهدتها قبل الجرد."),
      t("The asset register returns up to 20 records per page for the chosen unit. Open one to check custody and maintenance.", "يعرض سجل الأصول حتى ٢٠ سجلًا في الصفحة للوحدة المختارة. افتح سجلًا لمراجعة العهدة والصيانة.")],
    docs: ["Workflows", "workflows/docs", "Workflows.Request",
      t("Find correspondence", "ابحث عن مراسلة"),
      t("Search for a subject in the correspondence workspace and open a matching record.", "ابحث عن موضوع في مساحة المراسلات وافتح السجل المطابق."),
      t("The correspondence workflow can retrieve one authorized record by its request ID. Its PDF has separate file permissions.", "يسترجع مسار المراسلات سجلًا مسموحًا به باستخدام معرّف الطلب. وتخضع ملفات PDF لصلاحيات مستقلة.")],
    flow: ["Workflows", "workflows/flow", "Workflows.Request",
      t("Review a purchase request", "راجع طلب شراء"),
      t("Open the request list to find a purchase and check its line items and total before review.", "افتح قائمة الطلبات للعثور على عملية شراء ومراجعة البنود والإجمالي قبل البتّ فيها."),
      t("The workflow distinguishes the requester from the reviewer. A request ID narrows the result to one authorized record.", "يميّز مسار العمل بين مقدّم الطلب والمراجع. ويمكن استخدام معرّف الطلب لاسترجاع سجل واحد مسموح به.")],
    geo: ["Geo", "geo/workspace", "Geo.Workspace.View",
      t("Locate a field asset", "حدّد أصلًا ميدانيًا"),
      t("Open the map to identify an asset by code and inspect its last recorded condition.", "افتح الخريطة وحدّد الأصل برمزه لمراجعة آخر حالة مسجلة له."),
      t("The workspace supplies asset locations and inspections. The map pairs a selected point with the corresponding asset record.", "توفّر مساحة العمل مواقع الأصول وعمليات التفتيش. وتربط الخريطة بين النقطة المحددة وسجلّ الأصل المقابل.")],
    insight: ["Insight", "insight/records", "Insight.Records.View",
      t("Open a report", "افتح تقريرًا"),
      t("Find a report in the dashboard and compare its figures with a regional filter applied.", "اختر تقريرًا في لوحة المعلومات وقارن الأرقام بعد التصفية حسب المنطقة."),
      t("The reporting module returns records in pages of up to 20. The dashboard uses the selected report to display its figures.", "تعيد وحدة التقارير حتى ٢٠ سجلًا في الصفحة. وتعرض لوحة المعلومات أرقام التقرير المحدّد.")],
    projects: ["Projects", "projects/workspace", "Projects.Workspace.View",
      t("Check a delivery date", "تحقّق من موعد التسليم"),
      t("Open the project workspace and use the calendar to locate a scheduled task.", "افتح مساحة المشاريع واستخدم التقويم للعثور على مهمة مجدولة."),
      t("The project workspace provides the plan used by the calendar. Operational changes use a separate update endpoint.", "توفّر مساحة المشاريع الخطة التي يعرضها التقويم. وتُرسل تغييرات التنفيذ عبر مسار تحديث مستقل.")],
    shield: ["Shield", "shield/records", "Shield.Records.View",
      t("Inspect control evidence", "افحص أدلة الضوابط"),
      t("Open the register and locate the control whose evidence needs an independent review.", "افتح السجل وحدّد الضابط الذي تتطلب أدلته مراجعة مستقلة."),
      t("The register returns up to 20 records at a time. Reading a record and deciding on the evidence are separate actions.", "يعرض السجل ما يصل إلى ٢٠ سجلًا في كل مرة. وقراءة السجل والبتّ في أدلته عمليتان منفصلتان.")],
    studio: ["Workflows", "workflows/studio?published=true", "Workflows.Request",
      t("Find a published form", "ابحث عن نموذج منشور"),
      t("Open the form workspace to find a published version available to your unit.", "افتح مساحة النماذج للعثور على نسخة منشورة متاحة لوحدتك."),
      t("The published filter asks the workflow module for released form versions. A preview in the editor uses local sample rows.", "يطلب مرشّح النشر من وحدة سير العمل نسخ النماذج المنشورة. وتستخدم المعاينة في المحرّر صفوفًا تجريبية محلية.")]
  };
  const id = Object.keys(products).find(key => document.body.classList.contains("product-" + key));
  if (!id) return;
  const [moduleName, route, permission, title, task, rule] = products[id];
  const create = (tag, className, html) => {
    const node = document.createElement(tag);
    node.className = className;
    node.innerHTML = html;
    return node;
  };
  const arrow = '<svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><path d="M2 9h13M9 3l6 6-6 6"/></svg>';
  const number = index => String(index + 1).padStart(2, "0");
  // Each group is a set of ordinary toggle buttons. Tab and Enter work without
  // arrow keys. Inline arrows follow the document's reading direction.
  function controls(parent, show) {
    const buttons = [...parent.querySelectorAll("button")];
    function select(index) {
      buttons.forEach((el, i) => el.setAttribute("aria-pressed", String(i === index)));
      show(index);
    }
    buttons.forEach((button, index) => {
      button.addEventListener("click", () => select(index));
      button.addEventListener("keydown", event => {
        if (event.altKey || event.ctrlKey || event.metaKey) return;
        const next = {ArrowUp:index-1, ArrowDown:index+1, ArrowRight:index+(ar?-1:1),
          ArrowLeft:index+(ar?1:-1), Home:0, End:buttons.length-1}[event.key];
        if (typeof next !== "number") return;
        event.preventDefault();
        const target = (next + buttons.length) % buttons.length;
        buttons[target].focus();
        select(target);
      });
    });
    select(0);
  }

  const layers = [
    [t("Dashboard","لوحة المؤسسة"), title, task, "React · TypeScript", "/" + id, 0, t("Product guide","دليل المنتج")],
    [t("API","واجهة البرمجة"), t("Check the request","تحقّق من الطلب"),
      id === "studio"
        ? t("Published forms are available to active users with a unit grant for either Request or ReadStudio. This example follows a requester.",
          "تُتاح النماذج المنشورة للمستخدم النشط المخوّل بتقديم الطلبات أو قراءة الاستوديو في الوحدة. يتتبّع المثال مسار مقدّم الطلب.")
        : t("The API checks tenant context and the user’s permission before returning data. This example follows a user with the permission below.",
          "تتحقق واجهة البرمجة من نطاق المؤسسة وصلاحية المستخدم قبل إعادة البيانات. يوضح المثال مسار مستخدم يحمل الصلاحية الآتية."),
      "GET /api/v1/" + route, "Permissions." + permission, 1, t("Request reference","مرجع الطلب")],
    [t("Module","وحدة التطبيق"), t("Apply the product rules","طبّق قواعد العمل"), rule,
      "Modules." + moduleName, moduleName + "DbContext", 1, t("Module architecture","بنية الوحدة")],
    [t("Storage","التخزين"), t("Read the stored records","اقرأ السجلات المحفوظة"),
      t("The module reads its relational data from PostgreSQL. The deployment uses a separate object store for file content.",
        "تقرأ الوحدة بياناتها المترابطة من قاعدة بيانات PostgreSQL. وتستخدم بيئة النشر مخزنًا منفصلًا لمحتوى الملفات."),
      moduleName + "DbContext", "PostgreSQL 18.7", 2, t("Deployment guide","دليل النشر")]
  ];

  // The plates, circuit traces and routed signals are original vector shapes.
  const glyph = [
    "M-18 -13h36v26h-36z M-18 -5h36 M-13 -9h3 M-6 -9h3 M-11 1h7v7h-7z M1 1h10 M1 7h7",
    "M-10 -10l-10 10 10 10 M10 -10l10 10-10 10 M5 -15l-10 30",
    "M-17 -14h12v11h-12z M5 -14h12v11h-12z M-17 3h12v11h-12z M11 3v12 M5 9h12",
    "M-16 -10a16 6 0 1 0 32 0a16 6 0 1 0 -32 0v20a16 6 0 0 0 32 0v-20 M-16 0a16 6 0 0 0 32 0"
  ];
  const plate = i => `<svg class="gs-board" viewBox="0 0 260 104" aria-hidden="true" fill="none" stroke-linejoin="round">
    <path class="gs-edge" d="M10 45h240v11l-120 43L10 56z"/>
    <path class="gs-face" d="M10 45 130 3 250 45 130 88z"/>
    <g class="gs-rails">
      <path d="M27 45 130 10l103 35-103 36z M50 45l29-10 18 6 M64 50l20-7 12 4 M82 54l15-5 M165 42l18-6 25 9 M165 47l13-5 19 7 M162 53l10-4 13 5"/>
      <path d="M91 29l17 6 M102 25l15 6 M165 29l-16 6 M153 25l-13 6 M99 62l13-6 M115 66l11-7 M144 66l-7-7 M158 62l-9-6"/>
    </g>
    <path class="gs-chip" d="M93 45l37-16 37 16-37 17z"/>
    <path class="gs-glyph" transform="translate(130 45) scale(.9 .63)" d="${glyph[i]}"/>
    <path class="gs-led" d="M27 56l15 5m5 2 4 1.5m5 2 4 1.5M224 60l9-3"/>
    <path class="gs-pulse" d="M10 45 130 88 250 45"/>
  </svg>`;
  const waves = Array.from({length:18}, (_,i) =>
    `<path d="M-5 ${278+i*5}C220 ${420-i*3} 368 ${92+i*5} 610 ${180+i*3}S890 ${396-i*7} 1205 ${45+i*7}"/>`).join("");
  const trace = create("div","gs-trace",`
    <svg class="gs-waves" viewBox="0 0 1200 440" preserveAspectRatio="none" aria-hidden="true">${waves}</svg>
    <div class="gs-picker" role="group" aria-label="${t("Request layers","طبقات الطلب")}">
      ${layers.map(([name],i)=>`<button type="button" aria-controls="gs-explain">
        <span class="gs-tag"><bdi aria-hidden="true">${number(i)}</bdi>${name}</span>
        <span class="gs-wire" aria-hidden="true"></span>${plate(i)}
      </button>`).join("")}
    </div>
    <div id="gs-explain" aria-live="polite" aria-atomic="true"></div>`);
  controls(trace, i => {
    const [, heading, body, ref, path, guide, link] = layers[i];
    const pane = create("div","gs-detail",`
      <div class="gs-progress"><span>${t("Request path","مسار الطلب")}</span><bdi dir="ltr">${number(i)} / 04</bdi></div>
      <h3>${heading}</h3><p>${body}</p>
      <div class="gs-code" dir="ltr"><code>${ref}</code><code>${path}</code></div>
      <a class="gs-link">${link}${arrow}</a>`);
    pane.querySelector("a").href = guides[guide].getAttribute("href");
    trace.querySelector("#gs-explain").replaceChildren(pane);
  });

  // Version references: global.json, src/Directory.Packages.props, the dashboard
  // package lock and the service images in deploy/docker/docker-compose.yml.
  const groups = [
    [t("Web clients","واجهات الويب"), [
      ["React","19.3.1","react.svg","react.dev/learn",t("Renders the tenant dashboard and the separate administration interface.","يعرض لوحة المؤسسة وواجهة مستقلة لإدارة المنصة.")],
      ["TypeScript","6.0.3","typescript.svg","www.typescriptlang.org/docs/",t("Checks the shapes of requests and responses when building the web clients.","يتحقق من أنواع بيانات الطلبات والاستجابات عند بناء واجهات الويب.")],
      ["Vite","8.4.1","V","vite.dev/guide/",t("Serves the development workspace and bundles browser assets for production.","يشغّل الواجهة أثناء التطوير ويجهّز ملفات المتصفح للنشر.")]]],
    [t("Application server","خادم التطبيق"), [
      [".NET SDK","11.0.101","net.svg","learn.microsoft.com/dotnet/",t("The SDK selected by global.json builds the server and database migration tools.","تحدد إعدادات المشروع حزمة تطوير لبناء الخادم وأدوات ترحيل قاعدة البيانات.")],
      ["ASP.NET Core","11","API","learn.microsoft.com/aspnet/core/",t("Routes HTTP requests and checks access to the versioned product endpoints.","يوجّه طلبات الويب ويتحقق من صلاحيات الوصول إلى مسارات المنتج المرقّمة بالإصدار.")],
      ["EF Core","11.0.1","EF","learn.microsoft.com/ef/core/",t("Maps the module’s entities to tables and manages schema changes through migrations.","يربط كيانات الوحدة بالجداول ويدير تغييرات البنية عبر عمليات الترحيل.")]]],
    [t("Data services","خدمات البيانات"), [
      ["PostgreSQL","18.7","pg-small.png","www.postgresql.org/docs/",t("Stores relational records for the application modules.","يحفظ السجلات المترابطة لوحدات التطبيق.")],
      ["Valkey","9.2.1","VK","valkey.io/topics/",t("Provides a shared key-value cache for the application services.","يوفّر ذاكرة تخزين مؤقت مشتركة لخدمات التطبيق باستخدام مفاتيح وقيم.")],
      ["RustFS","1.0.7","S3","docs.rustfs.com/",t("Keeps file content in S3-compatible object storage, separate from database rows.","يحفظ محتوى الملفات في مخزن كائنات متوافق مع S3 ومنفصل عن صفوف قاعدة البيانات.")]]],
    [t("Development and deployment","التطوير والنشر"), [
      ["Node.js","26.14.0","nodejs.svg","nodejs.org/en/learn",t("The dashboard’s Dockerfile pins this Node.js version for its browser build stage.","يحدّد ملف بناء حاوية لوحة المؤسسة هذا الإصدار من Node.js لتجهيز ملفات المتصفح.")],
      ["Aspire","17.0.1","aspire.svg","aspire.dev/get-started/first-app/",t("The AppHost coordinates the local application and its supporting services.","ينسّق مضيف التطبيق تشغيل التطبيق المحلي والخدمات التي يعتمد عليها.")],
      ["Docker","","docker.png","docs.docker.com/",t("Compose starts the application and data services from the deployment configuration.","يشغّل Docker Compose التطبيق وخدمات البيانات وفق إعدادات النشر.")]]]
  ];
  const symbols = {
    V: ["#6038bd","M14 2 4 14h7l-1 8 10-13h-7z"],
    API: ["#175fb8","M7 7 2 12l5 5M17 7l5 5-5 5M14 4l-4 16"],
    EF: ["#7344ad","M3 4h18v16H3z M3 10h18M3 15h18M10 10v10"],
    VK: ["#145c84","M13 9a5 5 0 1 1-4-4.9L12 1h5v4h-3v3h-3z M5 10h1 M13 16h8m-6 4h6"],
    S3: ["#af3d0d","M2 7l10-5 10 5v10l-10 5-10-5z M2 7l10 5 10-5 M12 12v10M7 4.5l10 5"]
  };
  function emblem(mark) {
    if (mark.includes(".")) return `<img src="a/${mark}" alt="" loading="lazy" width="36" height="36">`;
    const [color, data] = symbols[mark];
    return `<svg width="30" height="30" viewBox="0 0 24 24" stroke="${color}" stroke-width="1.9" stroke-linejoin="round" stroke-linecap="round" fill="none"><path d="${data}"/></svg>`;
  }
  // GhaylStack's motion vocabulary, with one timeline for each tool.
  const motion = ["orbit","type","spark","runtime","request","query",
    "elephant","cache","store","node","ascend","breeze"];
  const explorer = create("div","gs-explorer","");
  groups.forEach(([label, items], group) => {
    const tile = create("article","gs-tile",`
      <div class="gs-heading"><h3 id="gs-group-${group}">${label}</h3><span aria-hidden="true">${number(group)}</span></div>
      <div class="gs-tools" role="group" aria-labelledby="gs-group-${group}">
        ${items.map(([name, version, mark], index) => `<button type="button" aria-controls="gs-info-${group}">
          <span class="gs-emblem" dir="ltr" aria-hidden="true" data-motion-icon="${motion[3 * group + index]}">
            <span class="gs-symbol">${emblem(mark)}</span>
            <svg class="gs-loop" viewBox="0 0 64 64" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round">
              <path d="M4 31V20Q4 4 20 4H44Q60 4 60 20V24 M60 33V44Q60 60 44 60H20Q4 60 4 44V40" pathLength="1"/>
              <circle cx="4" cy="34" r="2" fill="currentColor" stroke="none"/>
              <circle cx="60" cy="30" r="2" fill="currentColor" stroke="none"/>
            </svg>
          </span>
          <bdi dir="ltr">${name}</bdi>${version ? `<bdi dir="ltr">${version}</bdi>` : ""}
        </button>`).join("")}
      </div>
      <div class="gs-info" id="gs-info-${group}" aria-live="polite" aria-atomic="true"></div>`);
    controls(tile, i => {
      const [name, , , url, text] = items[i];
      const tool = `<bdi dir="ltr">${name}</bdi>`;
      const details = create("div","gs-tool-text",`<p>${text}</p><a class="gs-link" href="https://${url}">${t(tool + " docs","توثيق " + tool)}${arrow}</a>`);
      tile.querySelector(".gs-info").replaceChildren(details);
    });
    explorer.append(tile);
  });
  const hint = create("p","gs-instruction",t("Select a layer to follow one read request through the application.","اختر طبقة لتتبّع طلب قراءة واحد عبر التطبيق."));
  grid.before(hint, trace);
  grid.hidden = true;
  if ("IntersectionObserver" in window) {
    const entrance = new IntersectionObserver(entries => {
      if (!entries.some(entry => entry.isIntersecting)) return;
      trace.classList.add("gs-ready");
      entrance.disconnect();
    }, {threshold: .15});
    entrance.observe(trace);
  } else trace.classList.add("gs-ready");
  development.before(explorer);
  technology.querySelector(":scope > p").textContent = t("Choose a tool in each group to see its role, version where pinned, and official documentation.","اختر أداة في كل مجموعة لمعرفة دورها وإصدارها إن كان محدّدًا والرجوع إلى توثيقها الرسمي.");
  development.classList.add("gs-reference");
  development.innerHTML = t("Development guide","دليل التطوير") + arrow;

  // Stop work off screen, even when movement is enabled. CSS also respects
  // the operating system's preference without relying on storage or scripts.
  if ("IntersectionObserver" in window) {
    const visibility = new IntersectionObserver(entries => {
      entries.forEach(entry => entry.target.classList.toggle("gs-in-view", entry.isIntersecting));
    });
    explorer.querySelectorAll(".gs-tile").forEach(tile => visibility.observe(tile));
  } else explorer.querySelectorAll(".gs-tile").forEach(tile => tile.classList.add("gs-in-view"));
  const root = document.documentElement;
  const pause = create("button","gs-motion","");
  pause.type = "button";
  function label() {
    const off = root.dataset.motion === "off";
    const icon = off ? "M5 3v14l12-7z" : "M4 3h4v14H4zM12 3h4v14h-4z";
    const caption = off ? t("Resume motion","تشغيل الحركات") : t("Pause motion","إيقاف الحركات");
    pause.innerHTML = `<svg width="16" height="16" viewBox="0 0 20 20" fill="currentColor" aria-hidden="true"><path d="${icon}"/></svg>${caption}`;
  }
  label();
  pause.addEventListener("click", () => {
    root.dataset.motion = root.dataset.motion === "off" ? "on" : "off";
    label();
  });
  const intro = technology.querySelector(":scope > p");
  const row = create("div","gs-intro","");
  intro.before(row);
  row.append(intro,pause);
})();
