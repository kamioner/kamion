import json
from pathlib import Path
from pyproj import Transformer
d=json.loads(Path('artifacts/bialystok-dojlidy-stoczni/osm-dk19-west-current.json').read_text(encoding="utf-8"))
g=json.loads(Path('Data/Regions/bialystok-dojlidy-stoczni/roads.graph.json').read_text(encoding="utf-8"))
tr=Transformer.from_crs(4326,2180,always_xy=True)
lookup={n['id']:tr.transform(n['lon'],n['lat']) for n in d['nodes']}
steps=[(i,tuple(round(c,3) for c in lookup[i])) for i in d['way']['nodes']]
print(d['way']['tags'])
print(*steps, sep='\n')
print('Pinned edges:',*(x['id'] for x in g['edges'] if x['osm_way']==210488456))
