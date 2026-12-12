from pathlib import Path
import sys
a=Path(__file__).resolve().parent
sys.path.insert(0,str(a/'offline/tools/worldgen/qa'))
import route_obstacles as qa
original=qa._surface_z
def trace(S,tree,p,z_prev):
    z=original(S,tree,p,z_prev)
    if z is None: print("no_surface",p)
    return z
qa._surface_z=trace
print(qa.run_tile(a.name,[]))
