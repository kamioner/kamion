import ast
import sys
import csv
from collections import defaultdict
from pathlib import Path
from tools.worldgen.ktl.road_profiles import load, generate, encode, xy, valid, terrain, SIZE
from tools.worldgen.ktl import schema

source, audit = map(Path, sys.argv[1:])
out = Path(__file__).parent
files = [source/f"podlaskie-092-{i:03}.ktl" for i in range(92, 86, -1)]
tiles = [load(p) for p in files]
nodes = generate(tiles)
ground = terrain(tiles)
expected = [complex(round(x*100), round(y*100)) for line in audit.read_text().splitlines()
            if " shared " in line for x,y in ast.literal_eval(line.split(" shared ")[1].split(" only_first")[0])]
ends = defaultdict(list)
triangles = []
for path, tile in zip(files, tiles):
    h, _, graph = tile
    origin = complex(h.east_cm, h.north_cm)
    center = origin + complex(SIZE/2,SIZE/2)
    blob = encode(tile)
    schema.decode(blob)
    target = out/"tiles"/path.name
    target.parent.mkdir(exist_ok=True)
    target.write_bytes(blob)
    print(path.name, path.stat().st_size, len(blob))
    for edge in graph["edges"]:
        for rows in edge["profiles_cm"]:
            assert valid(rows)
            world = [[(center+complex(x,z),y) for x,y,z in row] for row in rows]
            for row in (world[0],world[-1]):
                ends[row[2][0]].append((path.name,row))
            for a,b in zip(world,world[1:]):
                for k in range(4):
                    triangles.extend([(a[k],b[k],b[k+1]),(a[k],b[k+1],a[k+1])])

shared = {p for p,rows in ends.items() if len(set(f for f,_ in rows))>1}
assert len(expected)==20 and set(expected)==shared
with (out/"joins.csv").open("w",newline="") as f:
    writer=csv.writer(f)
    writer.writerow(["E","N","old_outer_delta_cm","new_outer_delta_cm","equal_xyz_points"])
    for p in expected:
        (_,a),(_,b)=ends[p]
        assert a==b or a==b[::-1]
        (u,w),(v,t)=nodes[p]
        delta=abs(complex(*xy((w+75)*u/abs(u)))+complex(*xy((t+75)*v/abs(v))))
        writer.writerow([p.real/100,p.imag/100,round(delta,2),0,5])
print("triangles",len(triangles),"shared",len(shared))
for n in (57881505,57881495):
    p=complex(76162000,n)
    hits=[]
    for (a,y),(b,z),(c,w) in triangles:
        r=(p-a)/(b-a)
        s=(c-a)/(b-a)
        v=r.imag/s.imag
        u=r.real-v*s.real
        if min(u,v,1-u-v)>=-1e-8:
            hits.append(round((y+(z-y)*u+(w-y)*v)/100,4))
    print(p,"road",hits,"NMT bilinear",ground(p,complex(76058700,57676700))/100)
import hashlib
import json
import numpy as np

manifest = json.loads((source/"manifest.json").read_text())
manifest["tiles"] = {p.stem:manifest["tiles"][p.stem] for p in files}
for path, tile in zip(files,tiles):
    data=(out/"tiles"/path.name).read_bytes()
    item=manifest["tiles"][path.stem]
    item.update(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),over_target=len(data)>2000000)
    item.pop("seconds",None)
    decoded=json.loads(schema.decode(data)[1][1][2][4:])
    for orig, saved in zip(tile[2]["edges"],decoded["edges"],strict=True):
        for rows,delta in zip(orig["profiles_cm"],saved["profiles_delta_cm"],strict=True):
            assert np.array_equal(rows,np.cumsum(delta,axis=0))
(out/"tiles"/"manifest.json").write_text(json.dumps(manifest,indent=2))

vehicle = Path("game/Assets/_Project/Vehicle/Physics/Definitions/Data/tractor_4x2_generic.vehicle.json")
tracks = [ax["trackWidth"] for ax in json.loads(vehicle.read_text())["axles"]]
# WORKING_VALUE straight sweep along local bisector, 5 cm samples within 1 m.
with (out/"wheels.csv").open("w",newline="") as f:
    writer=csv.writer(f)
    writer.writerow(["E","N","direction","track_m","samples","miss","max_step_cm"])
    for p in expected:
        (a,_),(b,_)=nodes[p]
        direction=a/abs(a)-b/abs(b)
        direction/=abs(direction)
        local=[tri for tri in triangles if abs(tri[0][0]-p)<1200]
        for sign in (-1,1):
            for track in tracks:
                miss=0
                changes=[]
                for side in (-1,1):
                    last=None
                    for distance in range(-100,101,5):
                        q=p+sign*direction*(distance+side*50j*track)
                        hits=[]
                        for (a,y),(b,z),(c,w) in local:
                            r=(q-a)/(b-a)
                            s=(c-a)/(b-a)
                            v=r.imag/s.imag
                            u=r.real-v*s.real
                            if min(u,v,1-u-v)>=-1e-8:
                                hits.append(y+(z-y)*u+(w-y)*v)
                        height=max(hits,default=None)
                        miss+=height is None
                        if last is not None and height is not None:
                            changes.append(abs(height-last))
                        last=height
                writer.writerow([p.real/100,p.imag/100,sign,track,82,miss,round(max(changes),3)])
                assert not miss
# Mesh diagnostics only. WORKING_VALUE camera positions, no terrain or lighting.
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection

fig, axes = plt.subplots(2,2,figsize=(9.6,6))
for row,p in enumerate((complex(76060220,57676700),complex(76161612,57881500))):
    (a,_),(b,_)=nodes[p]
    direction=a/abs(a)-b/abs(b)
    direction/=abs(direction)
    if direction.imag<0:
        direction=-direction
    base=ends[p][0][1][2][1]
    for ax,sign in zip(axes[row],(1,-1)):
        faces=[]
        for i,tri in enumerate(triangles):
            if abs(tri[0][0]-p)>2200:
                continue
            points=[]
            for pos,h in tri:
                v=(pos-p)/(sign*direction)
                depth=1000+v.real
                if depth<50:
                    break
                points.append((-v.imag/depth,(h-base-460)/depth))
            if len(points)==3:
                faces.append((depth,points,"#414e5b" if i%8 in (2,3,4,5) else "#b1a68d"))
        faces.sort(reverse=True)
        ax.add_collection(PolyCollection([x[1] for x in faces],facecolors=[x[2] for x in faces],
                                        edgecolors="#82909a",linewidths=.35))
        ax.set(xlim=(-.8,.8),ylim=(-.95,-.2))
        ax.set_aspect("equal")
        ax.axis("off")
        ax.set_title(f"E {p.real/100:.2f}  N {p.imag/100:.0f}   "+("S → N" if sign==1 else "N → S"))
fig.suptitle("GRF1   /   siatka kontaktu bez NMT   /   projekcja offline")
fig.tight_layout()
fig.savefig(out/"geometry.png",dpi=100)

