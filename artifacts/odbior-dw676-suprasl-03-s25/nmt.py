from pathlib import Path
import sys,json,hashlib,csv
root=Path(__file__).parent/'tmp'
sys.path.insert(0,str(root/'tools/worldgen'))
import terrain
rid='dw676-suprasl-03'
meta=json.loads((root/'Data/Regions'/rid/'terrain.json').read_text())
sheets=[next(Path('Data/raw/gugik/gugik-nmt-2025-d67-etap4').glob('*_'+row[2]+'.asc')) for row in csv.reader(open('Data/Plans/d67-etap4/arkusze.csv',encoding='utf-8-sig')) if row[:2]==[rid,'NMT']]
q,_=terrain.encode_u16(terrain.mosaic_nodes(sheets,meta['bbox']))
print(len(sheets),q.shape,hashlib.sha256(q.tobytes()).hexdigest())
assert hashlib.sha256(q.tobytes()).hexdigest()==meta['sha256_r16']
q.tofile(root/'Data/raw/derived'/rid/'heightmap_2049.r16')
