from pathlib import Path
import shutil,subprocess
r=Path(chr(92)*2+'?'+chr(92)+str(Path(__file__).resolve().parent))/'scratch/run'
for entry in subprocess.check_output(['git','ls-files','-z','research','artifacts','docs/adr','tests/gis','tools','docs/reports/map','Data','game/Assets/_Project','tests/conftest.py','pytest.ini','pyproject.toml']).decode().split(chr(0)):
    if not entry or entry.startswith('Data/raw/') or entry.endswith('.meta'): continue
    if entry.startswith('artifacts/'+r.parents[1].name+'/') or entry.lower().endswith(('.jpg','.png','.zip','.mp4','.glb','.fbx','.tga','.wav','.psd','.exr')): continue
    p=Path(entry)
    if p.is_file() and not (r/p).exists():
        (r/p).parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(p,r/p)



