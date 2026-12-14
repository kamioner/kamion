import json
from pathlib import Path


def test_place_cameras_have_unique_output_names():
    regions = Path(__file__).resolve().parents[2] / "Data" / "Regions"
    for tile in ("104-096", "104-095", "105-095", "105-094", "105-093", "106-093", "106-092", "106-091"):
        path = regions / f"podlaskie-{tile}" / "control_cameras_place.authored.json"
        cameras = json.loads(path.read_bytes())["cameras"]
        names = [c["id"].lower().replace("_", "-") for c in cameras]
        assert len(names) == len(set(names)), path

def test_dk19_crossing_keeps_asphalt_across_gravel_side_roads(monkeypatch):
    from types import SimpleNamespace

    monkeypatch.syspath_prepend(str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))
    from roads import junctions, meshing, pipeline

    net = pipeline.build_network("podlaskie-105-095", seam_taper=False)[0]
    node = "n1426870535"
    arms = [junctions.Arm(chain, end, node) for chain, end in junctions.chain_ends(net)[node]]
    assert len(arms) == 4
    for order in (arms, arms[::-1]):
        assert meshing._patch_mat(net, SimpleNamespace(arms=order)) == "road_asphalt"
