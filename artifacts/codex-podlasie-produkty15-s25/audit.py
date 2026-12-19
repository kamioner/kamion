"""Read-only check of warehouse deliveries against the worktree inventory."""
import csv, hashlib, json, os, struct, subprocess
from pathlib import Path

here = Path(__file__).parent
warehouse = Path('F:/kamion-archiwum/produkty-podlasie')
links = Path('C:/Users/matma/Documents/Claude/kamion/artifacts/produkty-podlasie')


def check(tile, sha):
    root = warehouse / tile
    link = links / tile
    if not os.path.isjunction(link) or link.resolve(strict=True) != root:
        raise ValueError('junction')
    data = json.loads((link / 'manifest.json').read_bytes())
    if data['tile'] != tile or data['commit'] != sha or not data['files']:
        raise ValueError('identity')
    subprocess.run(['git', 'merge-base', '--is-ancestor', sha, 'main'], check=True)
    total = glb = routes = 0
    for name, (size, digest, source) in data['files'].items():
        path = (root / name).resolve(strict=True)
        if not path.is_relative_to(root) or path.stat().st_size != size:
            raise ValueError(name)
        with path.open('rb') as stream:
            header = stream.read(12)
            stream.seek(0)
            if hashlib.file_digest(stream, 'sha256').hexdigest() != digest:
                raise ValueError(name)
        if name.lower().endswith('.glb'):
            if header != struct.pack('<4sII', b'glTF', 2, size):
                raise ValueError(name)
            glb += 1
        if name.endswith(('_route.bytes', '.krtg')) or header.startswith(b'KRTG'):
            if not header.startswith(b'KRTG'):
                raise ValueError(name)
            routes += 1
        total += size
    if total != data['total']:
        raise ValueError('total')
    return total, glb, routes, 'OK'


with (here / 'audit.csv').open('w', newline='') as out:
    writer = csv.writer(out)
    writer.writerow(['tile','bytes','glb','routes','sha256'])
    for row in [r for part in ('mine.csv', 'second.csv') for r in csv.DictReader((here / part).read_text().splitlines())]:
        tile = row['k']
        try:
            result = check(tile, row['sha'])
        except Exception as error:
            result = ('','','',str(error))
        writer.writerow([tile,*result])
        out.flush()
        print(tile,*result,flush=True)

