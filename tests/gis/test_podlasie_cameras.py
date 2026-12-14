import json
from pathlib import Path


def test_place_cameras_have_unique_output_names():
    regions = Path(__file__).resolve().parents[2] / "Data" / "Regions"
    for tile in ("104-096", "104-095", "105-095", "105-094", "105-093", "106-093", "106-092", "106-091"):
        path = regions / f"podlaskie-{tile}" / "control_cameras_place.authored.json"
        cameras = json.loads(path.read_bytes())["cameras"]
        names = [c["id"].lower().replace("_", "-") for c in cameras]
        assert len(names) == len(set(names)), path
