#!/usr/bin/env python3
"""Validate the bilingual guide inventory and source-owned product contract."""
import json
from pathlib import Path
from xml.etree import ElementTree

root = Path.cwd()
product = json.loads((root / 'product.json').read_text(encoding='utf-8'))
required = {'introduction', 'quickstart', 'architecture', 'development', 'deployment', 'testing', 'roadmap', 'known-limitations', 'product'}
for language in ('ar', 'en'):
    actual = {p.stem for p in (root / 'docs' / language).glob('*.md')}
    missing = required - actual
    if missing:
        raise SystemExit(f'Missing {language} pages: {sorted(missing)}')
    for page in (root / 'docs' / language).glob('*.md'):
        if len(page.read_text(encoding='utf-8').strip()) < 120:
            raise SystemExit(f'Incomplete documentation: {page}')
if not (root / 'docs/research/competitors.md').is_file():
    raise SystemExit('Competitor evidence is required before implementation.')
if not (root / 'src' / (product['project'] + '.slnx')).is_file():
    raise SystemExit('Generated owned source is missing; run Prepare foundation.')
for path in root.glob('src/**/*.csproj'):
    ElementTree.parse(path)
for name in ('LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.md', '.ghayl-foundation.json'):
    if not (root / name).is_file():
        raise SystemExit('Missing provenance: ' + name)
print('Bilingual documentation, product metadata, XML and source provenance validated.')
