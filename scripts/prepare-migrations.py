#!/usr/bin/env python3
"""Generate a reviewed product migration only once; never apply it to a database."""
from pathlib import Path
import json
import re
import subprocess

root = Path.cwd()
plan_file = root / 'scripts/migration-plan.json'
if not plan_file.is_file():
    print('No migration generation plan: inspect checked-in migrations through CI.')
    raise SystemExit(0)
plan = json.loads(plan_file.read_text())
name = plan.get('name', 'Initial' + plan['module'])
for value in (name, plan['context'], plan['output']):
    if not re.fullmatch(r'[A-Za-z][A-Za-z0-9]*', value):
        raise SystemExit('Unexpected migration identifier.')
for key in ('project', 'host'):
    path = (root / plan[key]).resolve()
    if not path.is_relative_to(root.resolve()) or not path.is_dir():
        raise SystemExit('Migration project must be an existing folder inside this checkout.')
output = root / plan['project'] / plan['output']
if any(output.glob('*_' + name + '.cs')):
    print(f'{name} already checked in; generation skipped.')
    raise SystemExit(0)
product = json.loads((root / 'product.json').read_text())
solution = root / 'src' / (product['project'] + '.slnx')
subprocess.run(['dotnet', 'restore', str(solution)], check=True)
subprocess.run(['dotnet', 'tool', 'restore'], check=True)
subprocess.run(['dotnet', 'ef', 'migrations', 'add', name, '--project', plan['project'], '--startup-project', plan['host'], '--context', plan['context'], '--output-dir', plan['output'], '--configuration', 'Release'], check=True)
if not any(output.glob('*_' + name + '.cs')):
    raise SystemExit('EF did not generate the expected migration.')
# EF 11 prefixes the CLR class with the numeric migration ID. Match the existing
# PascalCase source convention without changing the migration attribute or SQL.
migration = next(output.glob('*_' + name + '.cs'))
for source in (migration, migration.with_suffix('.Designer.cs')):
    text = source.read_text(encoding='utf-8')
    source.write_text(text.replace('partial class _' + migration.stem, 'partial class ' + name), encoding='utf-8')
print('Migration and snapshot generated. No database migration was applied.')
