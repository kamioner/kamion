import json
from pathlib import Path
from shapely import Polygon, STRtree

for file in sorted(Path(__file__).with_name("check").glob("*.jsonl")):
    triangles = []
    for line in file.read_text().splitlines():
        p = json.loads(line)
        triangles.extend(Polygon(p[i:i+3]) for i in range(0, len(p), 3))
    tree = STRtree(triangles)
    areas = [p.intersection(triangles[j]).area for i, p in enumerate(triangles)
             for j in tree.query(p) if j > i and p.is_valid and triangles[j].is_valid]
    print(file.stem, "roof triangles", len(triangles), "degenerate", sum(not p.is_valid for p in triangles),
          "pairs >0.001 m2", sum(a > .001 for a in areas), "max m2", max(areas, default=0))
