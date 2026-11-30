import csv,json,osmium
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import Point,LineString
from shapely.ops import transform
from shapely.ops import substring
src=Path('C:/Users/matma/Documents/Claude/kamion/artifacts/codex-road-dk8-north-s25/pomiar.json')
data=json.loads(src.read_text(encoding='utf8'))
end=next(row['stations_m'][0] for row in data['side_roads'] if row['way']==250634875)
axis=substring(LineString(data['route_2180']),0,end)
project=Transformer.from_crs(4326,2180,always_xy=True).transform
rows=[]
pbf='Data/raw/osm/podlaskie-261108.osm.pbf'
for obj in osmium.FileProcessor(pbf).with_locations():
    tags={t.k:t.v for t in obj.tags if t.k.split(':')[0] in ('hgv','maxheight','maxweight','maxaxleload','maxlength','maxwidth','hazmat')}
    if not tags or obj.is_relation():
        continue
    if obj.is_node():
        geom=Point(obj.lon,obj.lat)
    else:
        if 'highway' not in obj.tags or len(obj.nodes)<2:
            continue
        geom=LineString([(n.lon,n.lat) for n in obj.nodes])
    if not geom.envelope.intersects(__import__('shapely').box(22.8,53.1,23.4,53.6)):
        continue
    distance=transform(project,geom).distance(axis)
    if distance<=300:
        for k,v in tags.items():
            rows.append([obj.type_str(),obj.id,k,v,round(distance,1)])
with open('Data/Plans/d67-etap5/hgv.csv','w',newline='',encoding='utf8') as f:
    w=csv.writer(f,lineterminator='\n')
    w.writerow(['typ_OSM','id_OSM','tag','wartość','odległość_od_osi_m'])
    w.writerows(rows)
print(len(rows))
