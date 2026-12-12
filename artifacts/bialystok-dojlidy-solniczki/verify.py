from pathlib import Path
import json,hashlib
ev=Path(__file__).resolve().parent
lab=ev/'lab'
rid=ev.name
raw=lab/'Data/raw/derived'/rid
reg=Path('Data/Regions')/rid
def load(p): return json.loads(p.read_text('utf8'))
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
files={p:sha(p) for p in raw.rglob('*') if p.is_file()}
for name,h in load(reg/'build_manifest.json')['sha256'].items():
    assert (files[raw/'heightmap_2049.r16'] if name.startswith('heightmap') else sha(reg/name))==h,name
assert files[raw/'ortho_0p25m.tif']==load(reg/'ortho.json')['sha256']
chunks=load(lab/reg/'generated/world_manifest.json')['chunks']
assert {c['id'] for c in chunks}=={f'{i}_{j}' for i in range(8) for j in range(8)}
for c in chunks:
    for m in [c,c['low']]:
        p=lab/m['file']
        assert files[p]==m['sha256'] and p.stat().st_size==m['bytes'],p
print(len(chunks),len(files),sum(p.stat().st_size for p in files))
(ev/'products.sha256').write_text(''.join(f'{files[p]}  {p.relative_to(lab).as_posix()}\n' for p in sorted(files)),encoding='utf8')
