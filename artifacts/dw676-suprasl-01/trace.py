import sys
sys.path.insert(0,"tools/worldgen")
from qa import route_obstacles as q
original=q._surface_z
def trace(S,tree,p,z_prev):
    z=original(S,tree,p,z_prev)
    if z is None: print("missing local EN",p,"outside",max(abs(p))>1024)
    return z
q._surface_z=trace
print(q.run_tile("dw676-suprasl-01",[]))
