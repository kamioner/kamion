import runpy,sys
from pathlib import Path
src=Path("tools/worldgen/qa/route_obstacles.py")
sys.argv=[str(src),"--tiles","bialystok-bacieczki-polnoc"]
exec(compile(src.read_text(encoding="utf8").replace("miss += 1","print(len(zs), p, stree.query_nearest(shapely.Point(p),return_distance=True)[1]); miss += 1"),str(src),"exec"),{"__file__":str(src),"__name__":"__main__"})
