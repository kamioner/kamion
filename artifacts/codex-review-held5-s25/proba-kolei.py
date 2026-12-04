"""Reproduce the loss of OSM equipment when the plan projection ties."""
from pathlib import Path
import runpy
import subprocess
import sys
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
archive = runpy.run_path(str(HERE / "pytest-izolowane.py"))["archive"]
BOOT = r"""
import sys
sys.path[:0] = sys.argv[1:3]
import shapely
from test_rail_0217 import _src
from streetscape import rail

src = _src(barrier="full", light=True)
ground = src["osm"]["ways"][0]
bridge = {"osm_way": 11, "part": 0, "tags": {"railway": "rail", "bridge": "yes", "layer": "1"},
          "coords": [[0.0, 495.0], [1000.0, 505.0]]}
road = shapely.LineString([(500.0, 0.0), (500.0, 1000.0)])
results = []
for ways in ([ground, bridge], [bridge, ground]):
    src["osm"]["ways"] = ways
    plan = rail.Plan(src, (0, 0), shapely.box(0, 0, 1000, 1000), road.buffer(3.5), [road])
    summary = [(c["src"], c["barrier"], c["light"], plan.tracks[c["track"]].id) for c in plan.crossings]
    print(ways[0]["osm_way"], summary, plan.report["warnings"])
    results.append(summary)
assert results[0] != results[1]
"""

with TemporaryDirectory(dir=HERE) as name:
    root = Path(name)
    ref = next(row.split()[1] for row in (HERE / "refs.txt").read_text().splitlines()
               if row.startswith("codex-b267-s25 "))
    archive(root, ref, ["tools/worldgen", "tests/gis/test_rail_0217.py"])
    (root / "tests/gis/conftest.py").write_text(f"from pathlib import Path\nREPO = Path({str(root)!r})\n")
    subprocess.run([sys.executable, "-B", "-c", BOOT, str(root / "tools/worldgen"),
                    str(root / "tests/gis")], check=True)
