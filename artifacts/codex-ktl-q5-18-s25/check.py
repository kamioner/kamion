from pathlib import Path
from tools.worldgen.ktl import road_profiles as rp, schema
import sys


root = Path(sys.argv[1])
out = Path(__file__).parent
tiles = [rp.load(root / f"podlaskie-092-{i:03}.ktl") for i in range(92, 86, -1)]
assert rp.triangle_height(.5, .5, 0, 10, 10, 0) == 10
ground = rp.terrain(tiles)
rp.generate(tiles)
target = complex(76060220, 57676700)
ends = []
for i, (h, sections, graph) in enumerate(tiles):
    payload = rp.encode((h, sections, graph))
    (out / f"podlaskie-092-{92-i:03}.ktl").write_bytes(payload)
    raw = schema.decode(payload)[1][1][2]
    (out / f"{h.north_cm}.json").write_bytes(raw[4:])
    for edge in graph["edges"]:
        for rows in edge["profiles_cm"]:
            assert rp.valid(rows)
            for row in (rows[0], rows[-1]):
                xyz = [(x+h.east_cm+102400, y, z+h.north_cm+102400) for x,y,z in row]
                if complex(xyz[2][0], xyz[2][2]) == target:
                    print("origin", h.east_cm, h.north_cm)
                    for k in (0, 4):
                        x,y,z = xyz[k]
                        nmt = ground(complex(x,z), complex(h.east_cm,h.north_cm))
                        print("rim", k, "old/new delta cm at shared XY", xyz[2][1]-4-nmt, y-nmt)
                    ends.append(sorted(xyz))
                    print(edge["highway"], xyz)
assert len(ends) == 2 and ends[0] == ends[1]
