import sys,json
from pathlib import Path
ev=Path(__file__).resolve().parent
lab=ev/'lab'
sys.path.insert(0,str(lab/'tools/worldgen/qa'))
import route_obstacles as q
fn=q._surface_z
def check(s,t,p,z):
    a=fn(s,t,p,z)
    if a is None:
        print('missing',p)
    return a
q._surface_z=check
print(q.run_tile(ev.name,[]))
