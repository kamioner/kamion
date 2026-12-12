import sys
sys.path.insert(0,"tools/worldgen/qa")
import route_obstacles as qa
original=qa._surface_z
def probe(S,tree,p,z_prev):
    z=original(S,tree,p,z_prev)
    if z is None: print("no surface E,N",p.tolist())
    return z
qa._surface_z=probe
qa.main()
