"""ADR 0462. Apply after export-route.py, before importing the route."""
import hashlib
import json
import math
from pathlib import Path

path = Path(__file__).with_name("route_start.json")
raw = path.read_bytes()
if hashlib.sha256(raw.replace(b"\r\n", b"\n")).hexdigest() != "ec7cd163b78440ba78392f253f226b16c48dad550a46d4f1136754594304c1d8":
    raise SystemExit("Unexpected route. Re-export and verify curb contact before applying.")
route = json.loads(raw)
points = route["points_en"]
# East curb at e=-450.04, n=68.56. Smooth westward correction (WORKING_VALUE).
for i in range(544, 556):
    weight = (1 + math.cos(math.pi * (i - 549.5) / 6.5)) / 2
    points[i][0] = round(points[i][0] - 0.25 * weight, 3)
route["length_m"] = round(sum(map(math.dist, points, points[1:])), 2)
route["note"] += " | authored_override ADR 0462: west offset at roundabout entry"
path.write_text(json.dumps(route, ensure_ascii=False, sort_keys=True) + "\n", encoding="utf-8", newline="\n")

