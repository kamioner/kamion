"""Reproduce B-152 on a read-only NMT/OSM crop."""
import json
import sys
from copy import deepcopy
from pathlib import Path

import numpy as np
from shapely.geometry import LineString, Polygon
from shapely.ops import unary_union

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / "tools/blender/world/landmarks"))
import preview_suprasl as preview
from streetscape import hero_bridge, tied_arch, truss_bridge

preview.BOUNDS = (789365, 603090, 789620, 603310)
preview.SHIFT = np.array([789494, 603201, 122.]) - np.r_[preview.ORIGIN, 0]


def main():
    hf, _, sheets = preview.ground()
    ways = json.loads((preview.SOURCE / "survey.json").read_text(encoding="utf-8"))["osm_ways"]
    river = LineString(np.asarray(ways["542750326"]["en"]) - preview.ORIGIN)
    ovs = preview.pipeline.load_overrides(preview.REGION)
    initial = deepcopy(ovs)
    options = next(o["tied_arch"] for o in initial if "tied_arch" in o)
    for key in ("rail_return_m", "bank_apron"):
        options.pop(key)
    before = preview.roads(ways, hf, initial)
    after = preview.roads(ways, hf, ovs)
    selected, = truss_bridge.chains_for(after.net, ovs)
    chain = next(c for c in after.net.chains if c.id == selected)
    deck = truss_bridge._Deck(chain, *hero_bridge._run(chain), True)
    qa_before, = before.stats["truss_bridges"]
    qa_after, = after.stats["truss_bridges"]
    for layer in ("road", "bridge", "markings", "furniture", "collision"):
        a = [p for p in before.buf.parts if p.layer == layer]
        b = [p for p in after.buf.parts if p.layer == layer]
        assert len(a) == len(b)
        assert all((u.mat, u.src) == (v.mat, v.src) and np.array_equal(u.V, v.V) and np.array_equal(u.T, v.T)
                   for u, v in zip(a, b)), layer
    slope = next(p for p in after.buf.parts if p.layer == "buildings" and p.mat == tied_arch.REVETMENT)
    footprint = unary_union([Polygon(t[:, :2]) for t in slope.V[slope.T]])
    assert not footprint.intersects(river.buffer(7.5))
    for pier_before, pier_after in zip(qa_before["piers"], qa_after["piers"]):
        section = pier_after["bank_apron"]
        crest, toe = np.asarray(section["crest_en_z"]), np.asarray(section["toe_en_z"])
        drop = crest[2] - toe[2]
        run = np.linalg.norm((crest - toe)[:2])
        pier_before["face_section"] = {"run_m": 0.0, "top_z": float(crest[2]),
                                        "ground_at_face_z": float(hf.sample(*crest[:2]))}
        section.update(run_m=float(run), drop_m=float(drop), angle_deg=float(np.degrees(np.arctan2(drop, run))))
    for i, x in enumerate((0., deck.L)):
        east = 1 if deck.at(x)["n"][0] > 0 else -1
        tip = deck.edge(x, east, -.07, 1.12)
        qa_before["spans"][0].setdefault("east_rail_ends", []).append(
            {"tip_en_z": tip.tolist(), "tip_z_above_cap_m": 1.12})
        rail = qa_after["spans"][0]["east_rail_ends"][i]
        start = np.asarray(rail["full_height_en_z"])
        rail["horizontal_length_m"] = float(np.linalg.norm((start - rail["tip_en_z"])[:2]))
    context, replaced = preview.context(ways, hf, after.buf.parts)
    materials = preview.MATERIALS | preview.region_water_materials(preview.pipeline.load_region(preview.REGION))
    glb = preview.GLB(materials)
    preview.preview_mesh(glb, "context", context.parts, {"context"})
    layers = {"buildings", "road", "bridge", "markings", "furniture", "verge", "paved"}
    for name, world in (("przed", before), ("po", after)):
        preview.preview_mesh(glb, name, world.buf.parts, layers)
    (HERE / "wycinek.glb").write_bytes(glb.bytes())
    shots = [cam for cam in preview.cameras(hf) if cam["id"].startswith("suprasl_most_")]
    for name, x, direction in (("poludnie", 0., 1), ("polnoc", deck.L, -1)):
        st = deck.at(x)
        eastward = st["n"] * np.sign(st["n"][0])
        target = st["c"] - 1.4 * tied_arch.UP - preview.SHIFT
        pos = target + 9 * direction * st["t"] + 21 * eastward + [0, 0, 4]
        shots.append({"id": name, "pos": pos.tolist(), "look_at": target.tolist(), "fov_deg": 51})
    report = {"nmt_sheets": sheets, "nmt_replaced_under_decks": replaced,
              "cameras": shots, "before": qa_before, "after": qa_after,
              "unchanged_mesh_layers": ["road", "bridge", "markings", "furniture", "collision"],
              "min_apron_distance_to_osm_river_axis_m": footprint.distance(river)}
    (HERE / "pomiary.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
