import sys
sys.path.insert(0,'tools/worldgen/qa')
import route_obstacles as qa
original=qa._surface_z
def trace(S,tree,p,z):
    result=original(S,tree,p,z)
    if result is None: print("no_surface local EN",p)
    return result
qa._surface_z=trace
sys.exit(qa.main())
