// Static handbook for a source-owned GhaylStack application. No build-time HTTP requests.
import { readFileSync, writeFileSync, mkdirSync, existsSync, copyFileSync } from "node:fs";
import { dirname } from "node:path";
import { createRequire } from "node:module";
const { marked } = createRequire(import.meta.url)("marked");
// Normalize before extracting descriptions so CR characters cannot survive JSON encoding.
const read = path => readFileSync(path, "utf8").replace(/\r\n?/g, "\n");
const write = (path, text) => { mkdirSync(dirname(path), { recursive: true }); writeFileSync(path, text); };
const meta = JSON.parse(read("product.json"));
const { ICONS, T } = JSON.parse(read("docs/assets/ui.json"));
const repo = `https://github.com/GhaylStack/${meta.slug}`;
const out = "site/docs";
const attr = s => String(s).replaceAll("&", "&amp;").replaceAll('"', "&quot;").replaceAll("<", "&lt;").replaceAll(">", "&gt;");
const embed = value => JSON.stringify(value).replaceAll("<", "\\u003c");
const icon = name => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name]}</svg>`;
const sections = [
  ["Getting started", "البداية", ["introduction", "quickstart", "product"]],
  ["Build and verify", "التطوير والتحقق", ["architecture", "development", "testing"]],
  ["Operations and scope", "التشغيل والنطاق", ["deployment", "known-limitations", "roadmap"]],
];
const slugs = sections.flatMap(row => row[2]);
const assets = out + "/assets";
mkdirSync(assets, { recursive: true });
let css = read("docs/assets/docs.css");
const fontDir = "clients/dashboard/public/fonts/";
const license = "licenses/Tajawal-OFL.txt";
const fonts = [...css.matchAll(/url\(\.\/(tajawal-[\w-]+\.woff2)\)/g)].map(match => match[1]);
if (existsSync(license) && fonts.every(file => existsSync(fontDir + file))) {
  for (const file of fonts) copyFileSync(fontDir + file, assets + "/" + file);
  write(assets + "/Tajawal-OFL.txt", read(license));
} else {
  css = css.replace(/^@font-face[^\n]+\n/gm, "");
  console.log("Local Tajawal bundle unavailable. Using system sans-serif.");
}
write(assets + "/docs.css", css);
write(assets + "/docs.js", read("docs/assets/docs.js"));
for (const file of ["LICENSE", "NOTICE"]) {
  if (existsSync(file)) write(assets + "/" + file, read(file));
}
if (existsSync("THIRD-PARTY-NOTICES.md")) {
  const notices = read("THIRD-PARTY-NOTICES.md").replace(/\[([^\]]*)\]\(([^)]+)\)/g, (match, label, target) => {
    const link = target.trim();
    if (/^(https?:|mailto:|#)/.test(link)) return match;
    const path = link.split("#")[0];
    return `[${label}](${repo}/${path.endsWith("/") ? "tree" : "blob"}/main/${path})`;
  });
  write(assets + "/THIRD-PARTY-NOTICES.md", notices);
}
write(assets + "/mark.svg", icon("layers").replace("<svg ", '<svg xmlns="http://www.w3.org/2000/svg" ').replace("currentColor","#12b8c4"));
const chooser = prefix => `<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>${attr(meta.name)}</title><link rel="stylesheet" href="${prefix}assets/docs.css"><main class="landing-header"><h1>${attr(meta.name)}</h1><nav class="landing-actions"><a class="primary" href="${prefix}en/index.html">English</a><a class="primary" dir="rtl" lang="ar" href="${prefix}ar/index.html">العربية</a></nav></main><script>try{const lang=new URLSearchParams(location.search).get("lang")||localStorage.getItem("ghayl-docs-language")||navigator.language.slice(0,2);location.replace("${prefix}"+(lang==="ar"?"ar":"en")+"/index.html"+location.search)}catch{}</script></html>`;
write(out + "/index.html", chooser(""));

for (const lang of ["en", "ar"]) {
  const rtl = lang === "ar", other = rtl ? "en" : "ar", t = T[lang];
  const title = rtl ? meta.arabic_name : meta.name;
  const section = row => row[rtl ? 1 : 0];
  const pages = slugs.map(slug => {
    const raw = read(`docs/${lang}/${slug}.md`).trim();
    if (!raw.startsWith("# ")) throw Error("Missing page title in " + slug);
    const heading = slug === "product" ? (rtl ? "دليل الاستخدام" : "User guide") : raw.split("\n")[0].slice(2).trim();
    const headings = [];
    const renderer = new marked.Renderer();
    renderer.html = ({text}) => attr(text);
    renderer.image = ({text}) => attr(text);
    renderer.code = ({text, lang}) => `<div class="code-block"><div class="code-toolbar"><span dir="ltr">${attr(lang || t.code)}</span><button type="button" data-copy>${icon("copy")}<span>${t.copy}</span></button></div><pre tabindex="0" dir="ltr"><code>${attr(text)}</code></pre></div>`;
    renderer.heading = function({depth, tokens, text}) {
      const id = "section-" + (headings.length + 1);
      headings.push({depth, id, text});
      return `<h${depth} id="${id}">${this.parser.parseInline(tokens)}</h${depth}>`;
    };
    renderer.link = function({href,tokens}) {
      const local = href.match(/^([a-z-]+)\.md$/);
      if (local && slugs.includes(local[1])) href = "../" + local[1] + "/index.html";
      else if (href === "../research/competitors.md") href = repo + "/blob/preview/docs/research/competitors.md";
      else if (!href.startsWith("https://")) throw Error("Unsupported link in " + slug + ": " + href);
      return `<a href="${attr(href)}" rel="noopener noreferrer">${this.parser.parseInline(tokens)}</a>`;
    };
    const body = marked.parse(raw.slice(raw.indexOf("\n")), { renderer, async: false })
      .replaceAll("<code>", '<code dir="ltr">').replaceAll("<table>",'<div class="table-wrap" tabindex="0"><table>').replaceAll("</table>","</table></div>");
    const text = body.replace(/<[^>]+>/g, " ").replace(/\s+/g, " ").trim();
    const description = slug === "product" ? meta.description[lang] : raw.split("\n").slice(1).find(line => line.trim())?.replaceAll("\x60", "") ?? "";
    const group = sections.find(row => row[2].includes(slug));
    return { slug, title: heading, description, text, section: section(group), aliases: slug, headings, body };
  });
  const article = slug => pages.find(page => page.slug === slug);
  const catalog = pages.map(({slug, title, description, text, section, aliases}) => ({title, description, text, section, aliases, url: slug + "/index.html"}));
  write(`${out}/search-${lang}.json`, JSON.stringify(catalog));
  for (const page of [null, ...pages]) {
    const root = page ? "../" : "", home = root + "index.html", base = root + "../assets/";
    const slug = page?.slug || "", link = s => root + s + "/index.html";
    const otherPath = root + "../" + other + "/" + (slug ? slug + "/" : "") + "index.html";
    const nav = `<a class="nav-home" href="${home}" ${page ? "" : 'aria-current="page"'}>${icon("book")}${t.overview}</a>` +
      sections.map(row => `<details open><summary>${section(row)}</summary><div>${row[2].map(s => `<a href="${link(s)}" ${slug === s ? 'aria-current="page"' : ""}>${attr(article(s).title)}</a>`).join("")}</div></details>`).join("");
    const toc = page?.headings.length ? `<aside class="toc" aria-label="${t.toc}"><strong>${t.toc}</strong>${page.headings.map(h => `<a class="level-h${h.depth}" href="#${h.id}">${attr(h.text)}</a>`).join("")}</aside>` : "";
    let content;
    if (page) {
      const index = slugs.indexOf(slug);
      const paging = [["previous",pages[index-1]],["next",pages[index+1]]].map(([dir,p]) => p ? `<a class="${dir}" href="${link(p.slug)}"><small>${t[dir]}</small><strong>${attr(p.title)}</strong></a>` : "").join("");
      content = `<header class="article-header"><p class="eyebrow">${page.section}</p><h1>${attr(page.title)}</h1><div class="article-meta"><span>${Math.ceil(page.text.split(" ").length/(rtl?165:210))} ${t.read}</span></div></header>
<div class="prose">${page.body}</div><nav class="paging">${paging}</nav><div class="article-tools"><a href="${repo}/blob/preview/docs/${lang}/${slug}.md">${t.source}</a><a href="#top">${t.back}</a></div>`;
    } else {
      const cards = [["product","book"],["architecture","layers"],["testing","terminal"],["deployment","shield"]].map(([s,glyph]) => `<a href="${link(s)}">${icon(glyph)}<h2>${attr(article(s).title)}</h2><p>${attr(article(s).description)}</p></a>`).join("");
      const directory = sections.map(row => `<section><h2>${section(row)}</h2><ul>${row[2].map(s=>`<li><a href="${link(s)}">${attr(article(s).title)}</a></li>`).join("")}</ul></section>`).join("");
      content = `<header class="landing-header"><p class="eyebrow">${t.docs} / ${attr(meta.description[lang])}</p><h1>${attr(title)}</h1><p class="lead">${attr(article("introduction").description)}</p><div class="landing-actions"><a class="primary" href="${link("quickstart")}">${attr(article("quickstart").title)}</a><button class="search-trigger secondary" type="button">${icon("search")}${t.search}</button></div></header><div class="start-cards">${cards}</div><div class="directory-heading"><h2>${t.browse}</h2><span>${pages.length} ${t.topics}</span></div><div class="directory">${directory}</div>`;
    }
    const html = `<!doctype html>
<html lang="${lang}" dir="${rtl ? "rtl" : "ltr"}" data-language="${lang}">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="color-scheme" content="dark light"><title>${attr(page?.title ?? t.docs)} · ${attr(title)}</title><meta name="description" content="${attr(page?.description ?? meta.description[lang])}"><link rel="alternate" hreflang="${other}" href="${otherPath}"><link rel="icon" href="${base}mark.svg"><script>try{document.documentElement.dataset.theme=localStorage.theme||(matchMedia('(prefers-color-scheme: light)').matches?'light':'dark')}catch{}</script><link rel="stylesheet" href="${base}docs.css"><script defer src="${base}docs.js"></script></head>
<body id="top" data-page="${slug}"><a class="skip-link" href="#article">${t.skip}</a>
<header class="docs-header"><a class="brand" href="${home}">${icon("layers")}<span>${attr(title)}</span></a><a class="docs-label" href="${home}">${t.docs}</a><a class="version" href="${link("roadmap")}">${rtl?"خريطة الطريق":"Roadmap"}</a><div class="header-spacer"></div><button class="search-trigger header-search" type="button" aria-keyshortcuts="Control+k Meta+k">${icon("search")}<span>${t.search}</span><kbd dir="ltr">⌘ K</kbd></button><a class="language-switch" href="${otherPath}" lang="${other}" hreflang="${other}">${t.language}</a><button id="theme-toggle" class="icon-button" type="button" aria-label="${t.theme}">${icon("theme")}</button><a class="website-link" href="${repo}">GitHub</a></header>
<div class="mobile-bar"><button id="docs-menu-toggle" type="button" aria-expanded="false" aria-controls="docs-sidebar">${icon("menu")}${t.menu}</button><span>${page?.section || t.docs}</span></div><div class="sidebar-scrim" hidden></div>
<div class="docs-layout ${page ? "" : "is-index"}"><nav id="docs-sidebar" class="docs-sidebar" aria-label="${t.menu}">${nav}</nav><main id="article" tabindex="-1"><nav class="breadcrumbs"><a href="${home}">${t.docs}</a>${page ? " / " + page.section : ""}</nav>${content}<footer class="docs-footer"><span>${attr(title)}</span><a href="${repo}/actions">GitHub Actions</a><a href="${link("known-limitations")}">${attr(article("known-limitations").title)}</a></footer></main>${toc}</div>
<dialog id="doc-search" aria-labelledby="search-heading"><div class="search-top"><h2 id="search-heading">${t.search}</h2><button type="button" class="close-search icon-button" aria-label="${t.close}">×</button></div><label class="search-field">${icon("search")}<input type="search" id="search-input" autocomplete="off" placeholder="${t.hint}" aria-label="${t.search}"></label><p id="search-status" role="status"></p><div id="search-results"></div><p class="search-help">${t.keys}</p></dialog>
<script type="application/json" id="docs-labels">${embed(t)}</script><script type="application/json" id="doc-index">${embed(catalog.map(item => ({ ...item, url: root + item.url })))}</script></body></html>`;
    write(`${out}/${lang}/${slug ? slug+"/" : ""}index.html`, html);
  }
}
console.log(`Built ${meta.name} handbook with ${slugs.length * 2} articles and bilingual search.`);


// Keep the product tour at the site root and the language chooser at docs/.
for (const lang of ["ar", "en"]) {
  const catalog = JSON.stringify(JSON.parse(read("site/docs/search-" + lang + ".json"))).replaceAll("<", "\\u003c");
  write(lang === "ar" ? "site/index.html" : "site/index.en.html", read(lang === "ar" ? "docs/showcase/index.ar.html" : "docs/showcase/index.en.html").replace("<!--HANDBOOK_SEARCH-->", () => catalog));
}
