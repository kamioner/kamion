from pathlib import Path
import yaml
D=Path(__file__).parent
if (D/'regions.json').exists():raise SystemExit('Zachowano istniejący zakres badania')
regions={}
for f in sorted(Path('Data/Regions').glob('*/region.yaml')):
 k=f.parent.name
 if not k.startswith('bialystok-') and not Path('research/refs-'+k).exists():
  a=yaml.safe_load(f.read_text('utf8'))
  regions[k]=[a['title'],*[a['bbox'][i] for i in ('xmin','ymin','xmax','ymax')]]
import json
(D/'regions.json').write_text(json.dumps(regions,ensure_ascii=False,indent=1),'utf8')
print(len(regions))

