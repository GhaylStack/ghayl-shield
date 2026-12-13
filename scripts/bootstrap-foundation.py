#!/usr/bin/env python3
"""Generate owned source from a pinned GhaylStack checkout. Never overwrite overlays."""
from pathlib import Path
import json
import shutil
import subprocess
import sys
import tempfile

ROOT = Path.cwd()
config = json.loads((ROOT / 'product.json').read_text())
marker = ROOT / '.ghayl-foundation.json'
solution = ROOT / 'src' / (config['project'] + '.slnx')
if marker.exists():
    lock = json.loads(marker.read_text())
    if lock['source_commit'] != config['foundation']['commit'] or not solution.is_file():
        raise SystemExit('Foundation marker and source disagree; repair explicitly, never overwrite.')
    print('Pinned foundation already present.')
    raise SystemExit(0)
upstream = Path(sys.argv[1]).resolve()
actual = subprocess.check_output(['git', '-C', str(upstream), 'rev-parse', 'HEAD'], text=True).strip()
if actual != config['foundation']['commit']:
    raise SystemExit('Upstream commit does not match product.json.')
with tempfile.TemporaryDirectory(prefix='ghayl-generate-') as temp:
    temp = Path(temp)
    feed, generated = temp / 'feed', temp / 'generated'
    subprocess.run(['dotnet', 'pack', str(upstream / 'templates/GhaylStack.NET.StarterKit.csproj'), '-c', 'Release', '-o', str(feed)], check=True)
    packages = list(feed.glob('GhaylStack.NET.StarterKit.*.nupkg'))
    if len(packages) != 1:
        raise SystemExit('Expected one locally packed source template.')
    subprocess.run(['dotnet', 'new', 'install', str(packages[0])], check=True)
    subprocess.run(['dotnet', 'new', 'ghaylstack', '-n', config['project'], '-o', str(generated), '--skipRestore', 'true', '--mobile', 'false'], check=True)
    if not (generated / 'src' / (config['project'] + '.slnx')).exists():
        raise SystemExit('Scaffold did not contain the expected renamed solution.')
    count = 0
    for source in generated.rglob('*'):
        if not source.is_file():
            continue
        relative = source.relative_to(generated)
        if '.git' in relative.parts or source.is_symlink():
            continue
        target = ROOT / relative
        if target.exists():
            continue
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, target)
        count += 1
    # The application owns source; the package is not a runtime dependency.
    marker.write_text(json.dumps({'source_repository': config['foundation']['repository'], 'source_commit': actual, 'template_version': '1.1.0', 'project': config['project'], 'files_copied': count}, indent=2) + '\n')
    print(f'Generated {config["project"]}; copied {count} source files without replacing product overlays.')
