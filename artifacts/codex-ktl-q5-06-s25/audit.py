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
