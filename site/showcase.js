(() => {
const $ = id => document.getElementById(id), ar = document.documentElement.lang === "ar";
const translated = new URLSearchParams(location.search).get("lang");
if (["en","ar"].includes(translated) && translated !== document.documentElement.lang) {
 location.replace((ar ? "index.en.html" : "index.html") + location.hash);
 return;
}
$("language").onclick = () => location.href = (ar ? "index.en.html" : "index.html") + location.hash;
const theme = () => {
 const light=document.documentElement.classList.contains("light");
 $("theme").textContent=light?"☾":"☼";
 $("theme").setAttribute("aria-pressed",String(light));
};
try {document.documentElement.classList.toggle("light",localStorage.getItem("ghayl-site-theme")==="light")} catch {}
theme();
$("theme").onclick=()=>{
 document.documentElement.classList.toggle("light");theme();
 try {localStorage.setItem("ghayl-site-theme",document.documentElement.classList.contains("light")?"light":"dark")} catch {}
};
const change = lang => {
 const path="showcase/"+lang+".webp";
 $("screen").src=path;
 $("full").href=path;
 document.querySelectorAll("[data-shot]").forEach(b=>{
  b.setAttribute("aria-pressed",String(lang===b.dataset.shot));
  if(lang===b.dataset.shot)$("screen").alt=$("caption").textContent=b.textContent;
 });
};
document.querySelectorAll("[data-shot]").forEach(b=>b.onclick=()=>change(b.dataset.shot));
const search=$("finder"), input=$("term"), results=$("results");
function update() {
 const q=input.value.toLocaleLowerCase().trim();
 results.replaceChildren();
 for (const doc of JSON.parse($("catalog").textContent)) {
  if (!JSON.stringify(doc).toLowerCase().includes(q))continue;
  const a=document.createElement("a");a.textContent=doc.title;
  a.href="docs/"+document.documentElement.lang+"/"+doc.url;
  results.append(a);
 }
 if(!results.childElementCount)results.textContent=ar?"لا توجد نتائج":"No results";
}
$("search").onclick=()=>{search.showModal();update();input.focus()};
input.addEventListener("input",update); search.addEventListener("keydown",e=>{if(e.key==="Escape"){e.preventDefault();search.close();$("search").focus()}});
document.addEventListener("keydown",e=>{if((e.metaKey||e.ctrlKey)&&e.key.toLowerCase()==="k"){e.preventDefault();$("search").click()}});
const obs=new IntersectionObserver(entries=>entries.forEach(e=>e.target.classList.toggle("flowing",e.isIntersecting)));
document.querySelectorAll(".current,.landscape,.hero,.water").forEach(element=>obs.observe(element));
})();