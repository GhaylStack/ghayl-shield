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
  let light = !matchMedia("(prefers-color-scheme: dark)").matches;
  try {
    const saved = localStorage.getItem("ghayl-site-theme");
    if (saved === "light" || saved === "dark") light = saved === "light";
  } catch {}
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

// Enhance working anchors only when their interactive targets exist.
(() => {
  const ar = document.documentElement.dir === "rtl";
  const t = (en, arabic) => ar ? arabic : en;
  const reduce = matchMedia("(prefers-reduced-motion: reduce)");

  const links = [...document.querySelectorAll(".links a")];
  const sections = links.map(link => document.querySelector(link.hash));
  const header = document.querySelector("header");
  let frame = 0;
  function sync() {
    frame = 0;
    const end = document.documentElement.scrollHeight - innerHeight;
    const progress = end > 0 ? Math.min(1, Math.max(0,scrollY/end)) : 0;
    const active = progress >= .999 ? sections.length-1 :
      sections.findLastIndex(section => section.getBoundingClientRect().top <= innerHeight*.35);
    links.forEach((link,i) => {
      if (active===i) link.setAttribute("aria-current","location");
      else link.removeAttribute("aria-current");
    });
    header.style.setProperty("--progress",progress);
  }
  const schedule = () => { if (!frame) frame = requestAnimationFrame(sync); };
  window.addEventListener("scroll",schedule,{passive:true});
  window.addEventListener("resize",schedule);
  window.addEventListener("load",schedule);
  sync();

  // Never hide off-screen content. If observation or animation is unavailable
  // the same links, headings and screenshots stay in their final positions.
  if ("IntersectionObserver" in window && Element.prototype.animate) {
    const observer = new IntersectionObserver(entries => {
      entries.forEach(entry => {
        if (!entry.isIntersecting) return;
        observer.unobserve(entry.target);
        if (reduce.matches || entry.target.matches(":focus-within")) return;
        const before = entry.target.matches(".card") ? "translateY(18px)" : "translateY(10px)";
        entry.target.animate([{transform:before,opacity:.55},{transform:"none",opacity:1}],
          {duration:530, delay:Number(entry.target.dataset.delay||0), easing:"cubic-bezier(.17,.8,.21,1)",fill:"backwards"});
      });
    }, {rootMargin:"0px 0px -5%"});
    document.querySelectorAll("main section[id] h2, .card, .walk-box, .stack-start, .strip").forEach(el => {
      if (el.matches(".card")) el.dataset.delay = [...el.parentElement.children].indexOf(el)%3*65;
      observer.observe(el);
    });
    reduce.addEventListener("change", () => {
      if (reduce.matches) document.getAnimations().forEach(animation => animation.cancel());
    });
  }

  // Show the same local screenshot at a readable size without leaving the tour.
  const full = document.getElementById("full");
  const screen = document.getElementById("screen");
  const viewer = document.createElement("dialog");
  if (!viewer.showModal) return;
  viewer.id = "inspector";
  viewer.setAttribute("aria-labelledby","inspect-title");
  viewer.innerHTML = '<div class="tools"><strong id="inspect-title"></strong><div class="magnify">'+
    '<button type="button" data-in>+</button><button type="button" data-out>−</button>'+
    '<button type="button" data-fit></button><button type="button" data-close></button></div></div>'+
    '<div class="pan" tabindex="0" role="region"><img alt=""></div>';
  const $ = selector => viewer.querySelector(selector);
  const pan = $(".pan"), image = $("img"), title = $("#inspect-title");
  $("[data-in]").setAttribute("aria-label",t("Zoom in","تكبير"));
  $("[data-out]").setAttribute("aria-label",t("Zoom out","تصغير"));
  $("[data-fit]").textContent = t("Fit","ملاءمة");
  $("[data-close]").textContent = t("Close","إغلاق");
  pan.setAttribute("aria-label",t("Application screenshot. Use the arrow keys to pan.","صورة التطبيق. استخدم الأسهم للتنقّل داخلها."));
  let scale = 1;
  function zoom(next) {
    const x = (pan.scrollLeft+pan.clientWidth/2)/Math.max(image.clientWidth,1);
    const y = (pan.scrollTop+pan.clientHeight/2)/Math.max(image.clientHeight,1);
    scale = Math.max(1,Math.min(5,next));
    image.style.width = scale*100+"%";
    pan.scrollLeft = scale===1 ? 0 : x*image.clientWidth-pan.clientWidth/2;
    pan.scrollTop = scale===1 ? 0 : y*image.clientHeight-pan.clientHeight/2;
    title.textContent = document.getElementById("caption").textContent+" · "+scale*100+"%";
    $("[data-in]").disabled = scale===5;
    $("[data-out]").disabled = scale===1;
  }
  $("[data-in]").onclick = () => zoom(scale+1);
  $("[data-out]").onclick = () => zoom(scale-1);
  $("[data-fit]").onclick = () => zoom(1);
  $("[data-close]").onclick = () => viewer.close();
  viewer.addEventListener("keydown", event => {
    if (event.ctrlKey || event.metaKey || event.altKey) return;
    if (event.key === "+" || event.key === "=") zoom(scale+1);
    if (event.key === "-") zoom(scale-1);
    if (event.key === "0") zoom(1);
  });
  viewer.addEventListener("close", () => full.focus({preventScroll:true}));
  document.body.append(viewer);
  full.setAttribute("aria-haspopup","dialog");
  full.setAttribute("data-inspect",t("Inspect screen","كبّر الصورة"));
  full.addEventListener("click", event => {
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    image.src = screen.src;
    image.alt = screen.alt;
    viewer.showModal();
    zoom(1);
    $("[data-close]").focus();
  });
  screen.addEventListener("load", () => {
    if (!reduce.matches && screen.animate) screen.animate([{opacity:.65},{opacity:1}],{duration:340});
  });
  document.addEventListener("keydown",event => {
    if (viewer.open && (event.metaKey || event.ctrlKey) && event.key.toLowerCase()==="k") {
      event.stopImmediatePropagation();
      event.preventDefault();
    }
  },true);
})();
