from pathlib import Path
import shutil,subprocess
ev=Path(__file__).resolve().parent
lab=Path(chr(92)*2+"?"+chr(92)+str(ev/"lab"))
paths=subprocess.check_output(['git','ls-files','-z','research','artifacts','Data','tests/gis','scripts','tools','docs','game/Assets/_Project','art-source','pyproject.toml','.gitattributes']).decode().split('\0')
for s in paths:
    if not s or s.startswith((f'artifacts/{ev.name}/','Data/raw/',f'Data/Regions/{ev.name}/')):continue
    p=Path(s)
    if s.startswith('game/') and p.suffix.lower() not in ('.cs','.json','.shader','.hlsl','.asmdef','.txt','.asset','.uxml','.uss'):continue
    if not p.is_file() or (lab/p).exists():continue
    (lab/p).parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(p,lab/p)


