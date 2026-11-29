"""Synthetic reproductions for REVIEW.md. Uses only the review worktree."""

import importlib.util
from pathlib import Path
import runpy
import struct
import subprocess
import sys
from types import SimpleNamespace

import numpy as np
from shapely.geometry import Polygon, box


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / "tools/worldgen"))

from streetscape import paved


def before_paved():
    source = subprocess.check_output(
        ["git", "show", "aea1ed63d:tools/worldgen/streetscape/paved.py"], cwd=ROOT
    )
    namespace = {}
    exec(compile(source, "paved.py@aea1ed63d", "exec"), namespace)
    return namespace["_edges"]


def geometry():
    hf = SimpleNamespace(x0=0, y1=16, step=1)
    grid = np.ones((17, 17))
    ground = np.full_like(grid, 0.72)
    path = box(2, 8, 14, 10)
    baseline = before_paved()

    def parts(fn, mat, poly, **kwargs):
        results = {}

        def add(layer, material, vertices, uv, triangles, **options):
            results[material] = (vertices, triangles)

        fn(SimpleNamespace(add=add), {"id": mat, "poly": poly, "mat": mat}, grid, hf, **kwargs)
        return results

    def area(vertices, triangles, occupied):
        return sum(Polygon(vertices[t, :2]).intersection(occupied).area for t in triangles)

    nearby = box(2, 6, 14, 7.70)
    crossing = box(7.5, 6, 8.5, 7.70)
    for mat in sorted(paved.CYCLE_EDGED):
        old_v, old_t = parts(baseline, mat, path)["curb_concrete"]
        new = parts(paved._edges, mat, path, ground=ground, occupied=path.union(nearby))
        grass, grass_t = new["verge_grass"]
        used = grass[np.unique(grass_t)]
        section = used[(used[:, 0] > 3) & (used[:, 0] < 13) & (used[:, 1] < 8)]
        old_gap = max(0, old_v[old_t, 2].min() - ground[0, 0])
        new_gap = section[:, 2].min() - ground[0, 0]
        print(f"{mat}: opening old/new {old_gap:.3f}/{new_gap:.3f} m")
        assert old_gap == 0 and new_gap > 0.15

        new = parts(paved._edges, mat, path, ground=ground, occupied=path.union(crossing))
        grass, grass_t = new["verge_grass"]
        old_overlap = area(old_v, old_t, crossing)
        new_overlap = area(grass, grass_t, crossing)
        print(f"{mat}: overlap with neighboring pavement old/new {old_overlap:.3f}/{new_overlap:.3f} m2")
        assert old_overlap == 0 and new_overlap > 0.3

    for mat in ("yard_asphalt", "yard_concrete", "yard_gravel", "sidewalk_paving", "sidewalk_slabs"):
        before = parts(baseline, mat, path)
        after = parts(paved._edges, mat, path, ground=ground, occupied=path.union(nearby))
        assert before.keys() == after.keys()
        for key in before:
            for old_array, new_array in zip(before[key], after[key]):
                np.testing.assert_array_equal(old_array, new_array)
    print("5 non-cycle materials: unchanged edge vertices and indices")

    lawn = box(2, 8, 14, 10)
    old_v, old_t = parts(baseline, "plot_lawn", lawn)["plot_lawn"]
    new_v, new_t = parts(paved._edges, "plot_lawn", lawn)["plot_lawn"]
    outside = box(0, 0, 16, 16).difference(lawn)
    print(f"plot_lawn: skirt outside footprint old/new {area(old_v, old_t, outside):.3f}/"
          f"{area(new_v, new_t, outside):.3f} m2")


def postbuild_hash():
    spec = importlib.util.spec_from_file_location("postbuild", ROOT / "scripts/postbuild-windows.py")
    postbuild = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(postbuild)

    build = HERE / "hash-fixture"
    data = build / postbuild.DATA_DIR
    data.mkdir(parents=True, exist_ok=True)
    (data / "level0").write_bytes(b"level fixture")
    (data / "globalgamemanagers").write_bytes(b"manager fixture")
    entries = postbuild.data_manifest(build)
    # Mirror HashHex in BuildCommands: it only encodes bytes as lowercase ASCII hex.
    csharp_entries = sorted(entries, key=lambda entry: entry[0].encode("utf-8").hex())
    python_hash = postbuild.content_sha256(entries)
    csharp_hash = postbuild.content_sha256(csharp_entries)
    print("Python path order:", [entry[0] for entry in entries], python_hash)
    print("C# UTF-8 hex path order:", [entry[0] for entry in csharp_entries], csharp_hash)
    assert csharp_hash == python_hash
    snapshot = build / postbuild.ODBL_ASSETS
    snapshot.mkdir(exist_ok=True)
    (snapshot / "fixture.bytes").write_bytes(b"snapshot fixture")
    (snapshot / postbuild.ODBL_PLAYER_HASH).write_text(csharp_hash, encoding="ascii")
    postbuild_id = postbuild.write_build_id(build, entries, "synthetic")
    assert "odblAssetsSha256" in postbuild_id
    (data / "level0").write_bytes(b"other level fixture")
    changed = postbuild.write_build_id(build, postbuild.data_manifest(build), "synthetic")
    assert "odblAssetsSha256" not in changed
    print("odblAssetsSha256: present with matching bytes, absent after replacing player data")


def graph_export():
    helpers = runpy.run_path(str(ROOT / "tests/dist/test_export_odbl_derivative.py"))
    fixture = HERE / "krtg-fixture"
    fixture.mkdir(exist_ok=True)
    assets, _ = helpers["assets"].__wrapped__(fixture)
    graph = bytearray(helpers["krtg"](2))
    edge_table = 4 + 2 + 2 + (2 + 4) + 4 + 2 * struct.calcsize("<ffB") + 4
    struct.pack_into("<I", graph, edge_table, 99)
    (assets / helpers["GRAPH_PATH"]).write_bytes(graph)
    count = helpers["EXPORT"](assets, fixture / "invalid-graph.zip")
    assert count == 6
    print(f"KRTG export accepted {count} files, including edge from node 99 with only 2 nodes")


if __name__ == "__main__":
    postbuild_hash()
    geometry()
    graph_export()
