"""Split the same OSM-style bridge across one side or two sides of a tile corner."""

import json

import geopandas as gpd
import numpy as np
import pytest
from shapely.geometry import LineString

import roadgraph
from roads import bridge_seams as BS
from roads import meshing as M
from roads import network as N
from roads import pipeline, profile as P, seam_taper as ST


def scenario(root, corner=None, reverse=False, stop_at_boundary=False):
    a, b = [(-12, 13), (12, -11)] if corner == "near" else [(-12, 12), (12, -12)]
    if stop_at_boundary:
        b = (0, 0)
    if corner is None:
        boxes = {"west": (-40, -40, 0, 40), "east": (0, -40, 40, 40)}
    else:
        boxes = {"west": (-40, 0, 0, 40)}
        if corner == "near":
            boxes["middle"] = (0, 0, 40, 40)
        boxes["east"] = (0, -40, 40, 0)
    roads = gpd.GeoDataFrame([{"osm_id": 7, "highway": "trunk", "service": None, "bridge": "yes", "lanes": "2",
                              "oneway": "-1" if reverse else "yes", "node_ids": [1, 2],
                              "geometry": LineString([a, b])}])
    return write_fixture(root, boxes, roads)


def write_fixture(root, boxes, roads):
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry")
    for k, (name, box) in enumerate(boxes.items()):
        x0, y0, x1, y1 = box
        d = root / name
        d.mkdir()
        region = {"bbox": dict(zip(("xmin", "ymin", "xmax", "ymax"), box)), "origin": {"x": x0, "y": y0}}
        (d / "region.yaml").write_text(json.dumps(region), encoding="utf-8")
        (d / "roads.graph.json").write_text(json.dumps(roadgraph.build(roads, points, box)), encoding="utf-8")
        z = np.full((y1 - y0 + 1, x1 - x0 + 1), 100 + k, dtype="<u2")
        z.tofile(d / "fixture.raw")
        terrain = {"bbox": box, "samples": z.shape[::-1], "encoding": {"file": f"{name}/fixture.raw",
                                                                       "offset_m": 0, "scale_m_per_unit": 1}}
        (d / "terrain.json").write_text(json.dumps(terrain), encoding="utf-8")
    return list(boxes)


def meshes(root, names, *, mesher=M, plan=True):
    result = {}
    for name in names:
        net, _, _, _ = pipeline.build_network(name)
        terrain = json.loads((root / name / "terrain.json").read_text(encoding="utf-8"))
        hf = P.load_heightfield(terrain, root, net.origin)
        net.bridge_seams = BS.plan_region(name, net, hf, []) if plan else {}
        BS.apply_widths(net)
        N.assign_sides(net, [])
        P.build_profiles(net, hf)
        buf = M.MeshBuf()
        for chain in net.chains:
            mesher.build_ribbon(buf, net, chain)
            mesher.build_ribbon(buf, net, chain, coarse=True)
            mesher.build_bridge_supports(buf, chain, hf, None, [])
        result[name] = net, buf
    return result


def joint_vertices(buf, origin, joint, mode):
    """Used vertices of the asphalt, cap, collision and soffit on the joint plane."""
    origin = np.r_[origin, 0]
    tangent = np.array([joint.normal[1], -joint.normal[0]])
    chunks = []
    for part in buf.parts:
        if part.mat != mode:
            continue
        xyz = part.V[np.unique(part.T)]
        chunks.append(xyz[np.abs((xyz[:, :2] - joint.xy) @ tangent) < 1e-8] + origin)
    return np.unique(np.round(np.concatenate(chunks), 8), axis=0)


@pytest.mark.parametrize("corner", [None, "near", "exact"])
@pytest.mark.parametrize("reverse", [False, True])
def test_bridge_joint_and_abutments(tmp_path, monkeypatch, corner, reverse):
    names = scenario(tmp_path, corner, reverse)
    monkeypatch.setattr(pipeline, "REGIONS", tmp_path)
    monkeypatch.setattr(pipeline, "REPO", tmp_path)
    monkeypatch.setattr(ST, "REGIONS", tmp_path)
    result = meshes(tmp_path, names)
    seams = {}
    for name, (net, buf) in result.items():
        expected = 0 if name == "middle" else 1
        abutments = [p for p in buf.parts if p.src.endswith(":abutment")]
        assert len(abutments) == expected
        (chain,) = net.chains
        cut_ends = chain.meta["bridge_cuts"]
        if abutments:
            real = next(i for i in (0, -1) if i not in cut_ends)
            assert abutments[0].V[:, :2].mean(axis=0) == pytest.approx(chain.line.p[real])
        for key, cut in BS.cuts(net):
            join = net.bridge_seams[cut.chain.id, cut.end]
            seams.setdefault(key, []).append((net, buf, join))
    assert len(seams) == (2 if corner == "near" else 1)
    for pair in seams.values():
        assert len(pair) == 2
        for mode in ("road_asphalt", "collision_asphalt", "bridge_concrete", "bridge_soffit"):
            lhs, rhs = [joint_vertices(buf, net.origin, join, mode) for net, buf, join in pair]
            assert len(lhs) >= 2
            np.testing.assert_allclose(lhs, rhs, atol=1e-8, rtol=0, err_msg=mode)


def test_true_end_on_bbox_keeps_its_abutment(tmp_path, monkeypatch):
    scenario(tmp_path, stop_at_boundary=True)
    monkeypatch.setattr(pipeline, "REGIONS", tmp_path)
    monkeypatch.setattr(pipeline, "REPO", tmp_path)
    monkeypatch.setattr(ST, "REGIONS", tmp_path)
    (_, buf) = meshes(tmp_path, ["west"])["west"]
    assert sum(p.src.endswith(":abutment") for p in buf.parts) == 2


def test_missing_neighbour_terrain_still_suppresses_cut_abutment(tmp_path, monkeypatch):
    scenario(tmp_path)
    monkeypatch.setattr(pipeline, "REGIONS", tmp_path)
    monkeypatch.setattr(pipeline, "REPO", tmp_path)
    monkeypatch.setattr(ST, "REGIONS", tmp_path)
    (tmp_path / "east" / "fixture.raw").unlink()
    net, buf = meshes(tmp_path, ["west"])["west"]
    assert not net.bridge_seams
    assert sum(p.src.endswith(":abutment") for p in buf.parts) == 1
