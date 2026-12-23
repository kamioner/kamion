"""Straight reverse sweep on Low collision meshes. Sampling and margins WORKING_VALUE."""
import json
from pathlib import Path
import numpy as np
import shapely as sh
import yaml
from yard_s25 import mesh

trips = json.loads(Path("game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json").read_bytes())["trips"]
for trip in trips:
    if "dockX" not in trip: continue
    tile = trip["goalTile"]
    origin = yaml.safe_load(Path(f"Data/Regions/{tile}/region.yaml").read_bytes())["origin"]
    c = np.array([trip["dockX"]-origin["x"],trip["dockY"]-origin["y"]])
    yaw = trip["dockYawRad"]
    f = np.array([np.sin(yaw),np.cos(yaw)])
    r = np.array([f[1],-f[0]])
    walls, lips = [], []
    for i in range(8):
        for j in range(8):
            if np.any(abs(c-[256*i-896,896-256*j])>195):
                continue
            for name,t in mesh(Path(f"Data/raw/derived/{tile}/world/chunk_{i}_{j}.low.glb")):
                xy = t[:,:,[0,2]]-c
                if name in ("collision_building","collision_fence","collision_steel"):
                    walls.extend(sh.convex_hull(sh.multipoints(xy)))
                if name=="collision_curb":
                    edge = np.linalg.norm(xy-np.roll(xy,1,1),axis=2)<.01
                    rise = abs(t[:,:,1]-np.roll(t[:,:,1],1,1))
                    lips.extend(sh.convex_hull(sh.multipoints(xy[(edge & (rise>.02)).any(1)])))
    def near(items):
        shapes=np.array(items,dtype=object)
        return sh.union_all(shapes[sh.dwithin(shapes,sh.Point(0,0),65)])
    wall,lip=map(near,(walls,lips))
    print(trip["id"],c,f)
    import matplotlib.pyplot as plt
    import rasterio
    if trip["id"]=="jezewo-powrot": continue
    fig,ax=plt.subplots(figsize=(5,5))
    x,y=trip["dockX"],trip["dockY"]
    with rasterio.open(f"Data/raw/derived/{tile}/ortho_0p25m.tif") as ds:
        ax.imshow(ds.read([1,2,3],window=ds.window(x-50,y-50,x+50,y+50)).transpose(1,2,0),extent=(-50,50,-50,50))
    for obj,color in [(lip,'red'),(wall,'cyan')]:
        for g in sh.get_parts(obj):
            ax.plot(*sh.get_coordinates(g).T,color,lw=.8)
    ax.plot(*np.array([-7*f,26*f]).T,'yellow')
    ax.set(xlim=(-46,35),ylim=(-49,22))
    fig.savefig("artifacts/codex-latwe-rampy-s25/"+trip["id"]+".png")
