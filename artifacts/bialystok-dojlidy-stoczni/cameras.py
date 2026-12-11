"""Build place cameras on measured directions of the road graph."""
import json
from math import atan2, degrees
from pathlib import Path

from shapely.geometry import LineString

REGION = Path("Data/Regions/bialystok-dojlidy-stoczni")
GRAPH = json.loads((REGION / "roads.graph.json").read_text(encoding="utf-8"))
ORIGIN = (784139, 590079)


def make_camera(name, way, target, distance, note):
    edge = next(e for e in GRAPH["edges"] if e["osm_way"] == way and target in
                (tuple(e["geometry"][0]), tuple(e["geometry"][-1])))
    coordinates = edge["geometry"]
    if tuple(coordinates[-1]) == target:
        coordinates = coordinates[::-1]
    position = LineString(coordinates).interpolate(distance)
    heading = degrees(atan2(target[0] - position.x, target[1] - position.y)) % 360
    return {"id": name, "pos_en": [round(position.x - ORIGIN[0], 3), round(position.y - ORIGIN[1], 3)],
            "heading_deg": round(heading, 2), "eye_m": 2.5, "fov_deg": 45, "pitch_deg": -3, "note": note}


cameras = [
    make_camera("stoczni_w_dk19", 210488456, (783115, 589778.492), 26, "DK19 ku szwowi W."),
    make_camera("stoczni_w", 347897304, (783115, 589527.51), 26, "Stoczni Gdańskiej ku szwowi W."),
    make_camera("stoczni_s_dk19", 1279979837, (783980.969, 589055), 26, "DK19 ku szwowi S."),
    make_camera("stoczni_dk19_wlot", 347897304, (783275.709, 589650.924), 26, "Wlot Stoczni Gdańskiej na DK19."),
]
data = {"schema": "truck-sim-pl/place-cameras/1",
        "provenance": "authored_override, osie i kierunki z grafu PBF. Wysokość oka, pole i pochylenie WORKING_VALUE.",
        "cameras": cameras}
(REGION / "control_cameras_place.authored.json").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
