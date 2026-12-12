from pathlib import Path
import shutil,subprocess
r=Path(__file__).resolve().parent/'scratch/run'
for entry in subprocess.check_output(['git','ls-files','-z','research','docs','tests/gis','tools','docs/reports/map','Data','game/Assets/_Project','tests/conftest.py','pytest.ini','pyproject.toml']).decode().split(chr(0)):
    if not entry or entry.startswith('Data/raw/') or entry.endswith('.meta'): continue
    if entry.startswith('game/') and not entry.endswith(('.cs','.json','.bytes','.yaml','.txt','.asset')): continue
    p=Path(entry)
    if p.is_file() and not (r/p).exists():
        (r/p).parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(p,r/p)

