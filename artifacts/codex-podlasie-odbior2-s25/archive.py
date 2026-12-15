from pathlib import Path as P
import sys,json,hashlib,struct,csv,shutil
out=P(__file__).resolve().parent
proof=P.cwd().parents[2]/'artifacts'/out.name
store=proof.parent/'produkty-podlasie'
ids=['podlaskie-'+s for s in '092-060 092-136 071-088 076-126 059-112 097-117 097-118 097-119 098-115 070-090 069-089 069-087 068-086 066-085 064-084 106-090 105-089 104-087 102-083 102-081'.split()]
def read(p):return json.loads(p.read_bytes())
if __name__=='__main__':
 sys.stdout.reconfigure(encoding='utf-8')
 sys.path.insert(0,'tools/worldgen')
 from qa import seams
 tiles=sorted(p.parent.name for p in P('Data/Regions').glob('podlaskie-*/build_manifest.json'))
 print(len(tiles),set(ids)-set(tiles),[i for i in tiles if not (store/i/'manifest.json').exists()],flush=True)
 (out/'sample.txt').write_text('\n'.join(ids))
 seams.main(['--tiles',','.join(['bialystok-dojlidy-zabludowska']+tiles),'--json',str(proof/'seams.json'),'--md',str(out/'seams.md')])

