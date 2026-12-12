"""Offline checks for optional knowledge sources. Do not initialize external repositories."""
import configparser
import json
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parents[1]
pins = json.loads((root/'docs/references.json').read_text())
if set(pins) != set('ASAP BABE FRACTALS GERG MATTER MOSAIC NOVA-X PRISM TRUTH'.split()):
    raise SystemExit('Missing or unexpected owner in the reference inventory')
modules = configparser.ConfigParser()
modules.read(root/'.gitmodules')
if set(modules.sections()) != {f'submodule "references/{name}"' for name in pins}:
    raise SystemExit('Reference inventory differs from .gitmodules')

def git(folder, *args):
    return subprocess.check_output(['git', '-C', folder, *args], text=True).strip()

available = 0
for name, record in pins.items():
    path = 'references/' + name
    module = modules[f'submodule "{path}"']
    if module['path'] != path or module['url'] != f'https://github.com/clickbytes/{name}.git':
        raise SystemExit(f'Unexpected mapping for {name}')
    if (root/'.git').exists():
        row = git(root,'ls-files','--stage','--',path)
        if not row.startswith('160000 ' + record['commit'] + ' 0\t'):
            raise SystemExit(f'Gitlink mismatch for {name}')
    repo = root/path
    if not (repo/'.git').exists():
        continue
    available += 1
    if git(repo,'rev-parse','HEAD') != record['commit'] or git(repo,'hash-object',record['path']) != record['blob']:
        raise SystemExit(f'Unexpected checkout or edited document for {name}')
    if git(repo, 'rev-parse', 'HEAD:' + record['path']) != record['blob']:
        raise SystemExit(f'Unexpected committed document for {name}')
    if bool(record['license']) != (repo/'LICENSE').is_file():
        raise SystemExit(f'Changed licence inventory for {name}')
    if record['license'] and 'CC0 1.0 Universal' not in (repo/'LICENSE').read_text():
        raise SystemExit(f'Check licence for {name}')
print(f'PASS {len(pins)} reference mappings and {available} available checkouts')
