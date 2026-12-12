import sys
from pathlib import Path
sys.path.insert(0,'tools/worldgen/qa')
import route_obstacles as qa
original=qa._surface_z
def trace(S,tree,p,z_prev):
    z=original(S,tree,p,z_prev)
    if z is None: print("no_surface EN local",p)
    return z
qa._surface_z=trace
a=Path(__file__).parent
qa.main(['--tiles',a.name,'--out',str(a/'route_obstacles.json')])
