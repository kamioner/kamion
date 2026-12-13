from pathlib import Path
import numpy as np,json
from tools.worldgen.buildings import STOREY_M
allrows,others={},{}
for p in sorted(Path('Data/Regions').glob('*/buildings.geojson')):
 for f in json.loads(p.read_bytes())['features']:
  v=f['properties']
  if v.get('height_lod1_2024_m') and v.get('storeys') and v['footprint_source']=='bdot10k':
   allrows[f['id']]=v['height_lod1_2024_m']-v['storeys']*STOREY_M
   if p.parent.name!='bialystok-bacieczki-dobrzyniewo':others[f['id']]=allrows[f['id']]
for label,rows in [('all',allrows),('without tile',others)]:print(label,len(rows),np.median(list(rows.values())))
