from pathlib import Path
import sys,json,numpy as np
a=Path(__file__).resolve().parent
sys.path.insert(0,str(a/'offline/tools/worldgen/qa'))
import combo_lane_check as c
tile=a.name
p=c.densify(c.route_pts(tile))
u,v=p[10:-10]-p[:-20],p[20:]-p[10:-10]
length=lambda x:np.linalg.norm(x,axis=1)
rad=length(u)*length(v)*length(u+v)/(2*np.maximum(abs(u[:,0]*v[:,1]-u[:,1]*v[:,0]),1e-12))
print('R min [m] at +/-10 samples',rad.min(),flush=True)
print(json.dumps(c.evaluate(tile,p,0,c.LaneModel(tile),opt=True),indent=2))

