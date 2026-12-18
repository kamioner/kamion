"""ADR 0816 authored_override, private build for podlaskie-107-066 only."""
import sys,runpy,shapely
from pathlib import Path
assert sys.argv[1:]==['--region','podlaskie-107-066','--context','--refresh-restrictions']
orig=shapely.union_all
def union(gs,*a,**kw):
    frame=sys._getframe(1)
    if frame.f_code.co_name=='extract_ring_gis' and gs is frame.f_locals.get('bdot_f_polys'):
        bad=[i for i,p in enumerate(gs) if not p.is_valid]
        print('ADR0816 invalid forest rings',len(bad),'of',len(gs),bad[:20],flush=True)
        def polygons(p):
            if p.geom_type=='Polygon':yield p
            elif hasattr(p,'geoms'):
                for q in p.geoms:yield from polygons(q)
        gs=[q for p in gs for q in polygons(p if p.is_valid else shapely.make_valid(p))]
    return orig(gs,*a,**kw)
shapely.union_all=union
p=Path('tools/worldgen/roads/build_world.py').resolve()
sys.path.insert(0,str(p.parent))
runpy.run_path(str(p),run_name='__main__')
