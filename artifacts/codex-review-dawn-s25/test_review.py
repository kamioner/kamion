"""Przypadki syntetyczne. Uruchom przez pytest z katalogu repozytorium."""
import json
from pathlib import Path
import sys

import osmium
import pytest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tests/dist"))
from test_export_odbl_derivative import assets
from test_package_windows import SHA, make_build, pw
from tools.worldgen.roads import build_world
from tools.worldgen.navgraph import build_stage_restrictions as stage


def test_hidden_offer(tmp_path, assets):
    import hashlib
    import shutil
    import zipfile
    build = make_build(tmp_path)
    snapshot = build / pw.postbuild.ODBL_ASSETS / "Assets"
    shutil.copytree(assets[0], snapshot)
    attr = snapshot / pw.ABOUT_RESOURCES.relative_to(pw.REPO / "game/Assets") / "About/attributions.txt"
    attr.parent.mkdir(parents=True)
    attr.write_text(f"== OpenStreetMap\n{pw.odbl.ATTRIBUTION}\n{pw.odbl.LICENSE_URL}\n# {pw.ODBL_ZIP}"
                    f"\n== GUGiK\n{pw.odbl.BDOT_ATTRIBUTION}\n", encoding="utf-8")
    entries = pw.postbuild.data_manifest(build)
    (snapshot.parent / pw.postbuild.ODBL_PLAYER_HASH).write_text(pw.postbuild.content_sha256(entries))
    identity = pw.postbuild.write_build_id(build, entries, SHA)
    archive, notices = pw.navigation_offer(pw.plan_package(build))
    assert pw.ODBL_ZIP not in notices
    review = tmp_path / "review.json"
    review.write_text(json.dumps(dict(contentSha256=identity["contentSha256"],
        odblZipSha256=hashlib.sha256(archive).hexdigest(), mixedDataReviewed=True,
        derivativeScopeReviewed=True, freeUnrestrictedAccess=True)))
    out = tmp_path / "dist"
    assert pw.main([str(build), "--release", "--odbl-review", str(review), "--out-dir", str(out)]) == 0
    with zipfile.ZipFile(next(out.glob("*.zip"))) as package:
        assert any(p.endswith("/" + pw.ODBL_ZIP) for p in package.namelist())


def test_parallel(tmp_path, monkeypatch):
    nodes = [dict(id=i, x=x, y=y) for i, x, y in [(1, 0, 0), (2, 100, 0), (3, 50, 6), (4, 0, 6)]]
    edges = [dict(id=a, length_m=length, attrs={"oneway": {"v": "yes"}}, **{"from": a, "to": b})
             for a, b, length in [(1, 2, 100), (3, 4, 50)]]
    monkeypatch.setattr(build_world.pipeline, "effective_graph", lambda _: dict(nodes=nodes, edges=edges))
    monkeypatch.setattr(build_world.pipeline, "REGIONS", tmp_path)
    (tmp_path / "route_endpoints.json").write_text(json.dumps(dict(start_epsg2180=[0, 0],
        via_epsg2180=[[50, 0]], end_epsg2180=[100, 0])))
    with pytest.raises(ValueError, match="brak ścieżki"):
        build_world.control_route_path(".")


def test_wrong_extract(tmp_path, monkeypatch):
    monkeypatch.setattr(stage.route, "REPO", tmp_path)
    data = tmp_path / "Data"
    for i in range(1, 7):
        plan = data / "Plans" / f"d67-etap{i}"
        plan.mkdir(parents=True)
        (plan / "queue.csv").write_text(f"tile\ntile{i}\n")
        tile = data / "Regions" / f"tile{i}"
        tile.mkdir(parents=True)
        (tile / "region.yaml").write_text("bbox: {xmin: 0, ymin: 0, xmax: 1, ymax: 1}")
        (tile / "turn_restrictions.json").write_text("previous")
    pbf = tmp_path / "wrong.osm.pbf"
    osmium.SimpleWriter(str(pbf)).close()
    monkeypatch.setattr(sys, "argv", ["extract", "--pbf", str(pbf)])
    stage.main()
    docs = [json.loads(p.read_text(encoding="utf-8")) for p in data.glob("Regions/*/turn_restrictions.json")]
    assert len(docs) == 6 and all(d["source"] == pbf.name and not d["restrictions"] for d in docs)


def test_fragmented_nmt():
    import numpy as np
    import shapely
    import terrain
    z = np.full((33, 33), 100.0)
    z[1:-1:2, 1:-1:2] = np.nan
    fills = terrain.repair_nmt(z, (773041, 594266, 773073, 594298),
                               {"N-34-107-C-a-2-3"}, lambda: shapely.STRtree([]))
    assert len(fills) == 256 and np.isfinite(z).all()
