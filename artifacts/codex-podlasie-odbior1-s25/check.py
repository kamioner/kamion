from archive import *
import sys
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0,'tools/worldgen')
from qa import seams
z='bialystok-dojlidy-zabludowska'
seams.REG=out/'regions'
seams.REG.mkdir(exist_ok=True)
for i in [z]+ids:
 r=P('Data/Regions')/i
 if not (r/'region.yaml').exists():r=dest/r
 for p in r.glob('*'):
  if p.is_file():
   (seams.REG/i).mkdir(exist_ok=True)
   shutil.copyfile(p,seams.REG/i/p.name)
 if i!=z:
  a=dest/'Data/Regions'/i
  print(i,[p.name for p in a.glob('*') if p.is_file() and (r/p.name).exists() and p.read_bytes().replace(b'\r\n',b'\n')!=(r/p.name).read_bytes().replace(b'\r\n',b'\n')],hashlib.sha256((a/'overrides.yaml').read_bytes().replace(b'\r\n',b'\n')).hexdigest()==read(a/'generated/world_manifest.json')['sources_sha256']['overrides.yaml'])
seams.main(['--tiles',','.join([z]+ids),'--json',str(out/'seams.json'),'--md',str(out/'seams.md')])

