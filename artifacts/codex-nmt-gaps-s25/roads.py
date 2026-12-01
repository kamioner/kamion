import sys
sys.path.insert(0,"tools/worldgen")
import osm_extract, roadgraph, shapely, pyogrio
from pathlib import Path

roads = osm_extract.load_layers()["roads"]
bd = pyogrio.read_dataframe(next(Path("Data/raw/gugik/bdot10k-2061/gpkg").glob("*__OT_SKJZ_L.gpkg")))
for xy in [(772862,594364),(773044,594269)]:
    point = shapely.Point(xy)
    print("EPSG:2180",xy)
    for frame in [roads[roads.highway.isin(roadgraph.DRIVABLE)], bd]:
        d = frame.geometry.distance(point)
        for i in d.nsmallest(2).index:
            row = frame.loc[i]
            print(round(d.loc[i],3),{k:row[k] for k in ("osm_id","highway","name","width","lanes","SZEROKOSCNAWIERZCHNI","LOKALNYID") if k in row})
