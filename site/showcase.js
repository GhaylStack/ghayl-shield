// Product guide navigation works over both file:// and HTTP.
(() => {
  const $ = id => document.getElementById(id);
  const lang = document.documentElement.lang;
  const ar = lang === "ar";
  const other = ar ? "index.en.html" : "index.html";
  const requested = new URLSearchParams(location.search).get("lang");
  if (["en", "ar"].includes(requested) && requested !== lang) {
    location.replace(other + location.hash);
    return;
  }
  $("language").onclick = () => { location.href = other + location.hash; };
  function theme(light) {
    document.documentElement.classList.toggle("light", light);
    $("theme").textContent = light ? "☾" : "☼";
    $("theme").setAttribute("aria-pressed", String(light));
  }
  let light = false;
  try { light = localStorage.getItem("ghayl-site-theme") === "light"; } catch {}
  theme(light);
  $("theme").onclick = () => {
    theme(light = !light);
    try { localStorage.setItem("ghayl-site-theme", light ? "light" : "dark"); } catch {}
  };

  const finder = $("finder"), input = $("term"), results = $("results");
  const normalize = value => value.normalize("NFKC").toLowerCase()
    .replace(/[\u0640\u064b-\u065f\u0670]/gu, "").replace(/[آأإٱ]/gu, "ا").replace(/ى/gu, "ي");
  const catalog = JSON.parse($("catalog").textContent).map(doc => ({
    ...doc, titleIndex: normalize(doc.title),
    index: normalize([doc.title, doc.section, doc.aliases, doc.description, doc.text].join(" "))
  }));
  function update() {
    const query = normalize(input.value).trim();
    const terms = query.split(/\s+/u);
    const hits = catalog.filter(doc => terms.every(term => doc.index.includes(term)));
    hits.sort((a,b) => Number(b.titleIndex.includes(query)) - Number(a.titleIndex.includes(query)));
    results.replaceChildren();
    for (const doc of hits) {
      const a = document.createElement("a");
      a.textContent = doc.title;
      a.href = "docs/" + lang + "/" + doc.url;
      const hint = document.createElement("span");
      hint.textContent = doc.description || doc.section;
      a.append(hint);
      results.append(a);
    }
    if (!hits.length) results.textContent = ar ? "لا توجد نتائج. جرّب كلمات أقل." : "No results. Try fewer words.";
  }
  $("search").onclick = () => {
    if (!finder.open) finder.showModal();
    update();
    input.focus();
    input.select();
  };
  input.addEventListener("input", update);
  input.addEventListener("keydown", event => {
    if (event.isComposing) return;
    if (event.key === "Enter") results.firstElementChild?.click();
    if (event.key === "ArrowDown" && results.firstElementChild) {
      event.preventDefault();
      results.firstElementChild.focus();
    }
  });
  finder.addEventListener("keydown", event => {
    if (event.key === "Escape" && !event.isComposing) {
      event.preventDefault();
      finder.close();
    }
  });
  finder.addEventListener("close", () => $("search").focus());
  document.addEventListener("keydown", event => {
    if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === "k") {
      event.preventDefault();
      $("search").click();
    }
  });
})();
