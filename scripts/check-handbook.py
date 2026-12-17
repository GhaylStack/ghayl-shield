"""Check rendered handbook routes, fragments and bilingual search coverage offline."""
from html.parser import HTMLParser
import json
from pathlib import Path
from urllib.parse import unquote, urlsplit


class Page(HTMLParser):
    def __init__(self, path):
        super().__init__()
        self.ids = set()
        self.links = []
        self.language = self.direction = None
        self.feed(path.read_text(encoding="utf-8"))
        self.close()

    def handle_starttag(self, tag, attrs):
        fields = dict(attrs)
        if tag == "html":
            self.language = fields.get("lang")
            self.direction = fields.get("dir")
        if fields.get("id"):
            self.ids.add(fields["id"])
        for name in ("href", "src"):
            if fields.get(name):
                self.links.append(fields[name])


def check(site):
    site = site.resolve()
    pages = {file: Page(file) for file in site.rglob("*.html")}
    errors = []
    checked = 0
    for file, page in pages.items():
        for link in page.links:
            url = urlsplit(link)
            if url.scheme or url.netloc:
                continue
            target = (file.parent / unquote(url.path)).resolve() if url.path else file
            if not target.is_relative_to(site):
                errors.append(f"{file.name} leaves site: {link}")
                continue
            if target.is_dir():
                target /= "index.html"
            if not target.is_file() or (url.fragment and target in pages
                    and unquote(url.fragment) not in pages[target].ids):
                errors.append(f"{file.relative_to(site)} -> {link}")
            checked += 1
    for lang, direction in (("ar", "rtl"), ("en", "ltr")):
        root = site / "docs" / lang
        if root / "index.html" not in pages:
            errors.append(f"Missing {lang} index")
        for path, page in pages.items():
            if path.is_relative_to(root) and (page.language, page.direction) != (lang, direction):
                errors.append(f"Incorrect language or direction: {path}")
        index = json.loads((site / "docs" / f"search-{lang}.json").read_text(encoding="utf-8"))
        urls = [(root / item["url"]).resolve() for item in index]
        articles = set(root.glob("*/index.html"))
        if not articles or set(urls) != articles or len(urls) != len(articles):
            errors.append(f"{lang} search must cover each article once")
        if any(not item["text"].strip() or not item["title"].strip() for item in index):
            errors.append(f"Empty {lang} search entry")
    if errors:
        raise ValueError("\n".join(errors[:12]))
    return len(pages), checked


if __name__ == "__main__":
    print("HTML pages and local references checked:", *check(Path("site")))
