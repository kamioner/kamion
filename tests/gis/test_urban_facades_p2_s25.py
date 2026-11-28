"""Regression tests for P2-5 urban facade realism improvements (DC +0, triangle-neutral on tile C)."""
import glob
import json
import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import yaml
from shapely.geometry import box

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))

from streetscape import buildings_mesh as BM
from streetscape import materials as MT


class _ColBuf:
    def __init__(self):
        self.parts = []

    def add(self, layer, mat, V, UV, T, **kw):
        self.parts.append({
            "layer": layer,
            "mat": mat,
            "V": np.asarray(V, float),
            "UV": np.asarray(UV, float),
            "T": np.asarray(T, int).reshape(-1, 3),
            "UV1": None if kw.get("UV1") is None else np.asarray(kw["UV1"], float),
            "COL": None if kw.get("COL") is None else np.asarray(kw["COL"], float),
            "src": kw.get("src"),
        })


def _load_c(ids):
    d = REPO / "Data" / "Regions" / "bialystok-industrial-c"
    fc = json.loads((d / "buildings.geojson").read_text(encoding="utf-8"))
    fc = {"features": [f for f in fc["features"] if f["id"] in ids]}
    ov = yaml.safe_load((d / "overrides.yaml").read_text(encoding="utf-8"))["overrides"]
    return BM.load(fc, (777995.0, 596223.0), ov)


def test_urban_facade_materials_carry_panel_splash_and_tint_flags():
    for hk in ("hall_wall_grey", "hall_wall_silver", "hall_wall_white", "hall_wall_ivory"):
        d = MT.M[hk]
        assert d.get("set_tile") is True
        assert d.get("panel_m") == [6.0, 1.0]
        assert d.get("facade_tint") is True
        assert d.get("splash_h", 0.0) >= 1.0 and d.get("splash_band")
    assert MT.M["hall_plinth"].get("splash_h", 0.0) >= 0.7 and MT.M["hall_plinth"].get("facade_tint") is True
    assert MT.M["plinth_dark"].get("splash_h", 0.0) == 0.8 and MT.M["plinth_dark"]["splash_band"][1] >= 0.9
    assert MT.M["reveal_plaster"].get("facade_tint") is True and MT.M["reveal_hall"].get("facade_tint") is True
    for pk in ("plaster_white", "plaster_light", "plaster_beige", "plaster_slate_blue"):
        assert MT.M[pk].get("splash_h", 0.0) == 1.2
        assert 0.2 <= MT.M[pk]["splash_band"][0] <= 0.4 and MT.M[pk]["splash_band"][1] >= 0.85


def test_urban_office_frontage_hall_carry_runoff_tone_and_reveal_ao():
    ids = {
        "bdot:ffe33067-f96d-4676-9355-469cfe147783",  # stretch-02 blue frontage
        "bdot:a363a78d-25f3-4789-9991-58a150c969d9",  # edge-east 3-storey white office
        "bdot:2BE4B431-CB20-1BF0-E053-CC2BA8C0D140",  # stretch-02 hall
    }
    blds = _load_c(ids)
    hf = SimpleNamespace(sample=lambda x, y: np.full(np.shape(x), 140.0))
    buf, rep = _ColBuf(), {}
    BM.build(buf, blds, hf, lambda e, n: 140.0, None, box(-5000, -5000, -4990, -4990), rep, sign_out=[])

    # 1. Blue frontage gets runoff UV1 > 0.5 (under fascia and floor-1 window sills) and COLOR_0 facade tint
    fr_wall = [p for p in buf.parts if p["layer"] == "buildings" and p["src"] == "bdot:ffe33067-f96d-4676-9355-469cfe147783" and p["mat"] == "plaster_slate_blue"]
    assert fr_wall and any(p["UV1"] is not None and np.any(p["UV1"][:, 1] > 0.5) for p in fr_wall)
    assert any(p["UV1"] is not None and np.any((p["UV1"][:, 1] >= 48.0) & (p["UV1"][:, 1] < 112.0)) for p in fr_wall)
    assert any(p["COL"] is not None and np.any(p["COL"][:, 3] > 0.5) for p in fr_wall)

    # 2. 3-storey office carries multiple storey shades + reveal AO gradient (darker inside window recess)
    off_wall = [p for p in buf.parts if p["layer"] == "buildings" and p["src"] == "bdot:a363a78d-25f3-4789-9991-58a150c969d9" and p["mat"] == "plaster_light"]
    cols = np.concatenate([p["COL"][p["COL"][:, 3] > 0.5, :3] for p in off_wall if p["COL"] is not None])
    assert len({tuple(np.round(c, 3)) for c in cols.tolist()}) >= 2
    revs = [p for p in buf.parts if p["layer"] == "buildings" and p["src"] == "bdot:a363a78d-25f3-4789-9991-58a150c969d9" and p["mat"] == "reveal_plaster"]
    rcol = np.concatenate([p["COL"][p["COL"][:, 3] > 0.5, 0] for p in revs if p["COL"] is not None])
    assert float(rcol.max()) - float(rcol.min()) >= 0.15

    # 3. Hall carries COLOR_0 tint on wall & hall_plinth
    hall_walls = [p for p in buf.parts if p["layer"] == "buildings" and p["src"] == "bdot:2BE4B431-CB20-1BF0-E053-CC2BA8C0D140" and p["mat"].startswith("hall_wall_")]
    assert hall_walls and any(p["COL"] is not None and np.any(p["COL"][:, 3] > 0.5) for p in hall_walls)


def test_all_bialystok_cities_opt_in_to_roof_weathering():
    paths = sorted(glob.glob(str(REPO / "Data/Regions/bialystok-*/overrides.yaml")))
    assert len(paths) >= 11
    for p in paths:
        ovs = (yaml.safe_load(Path(p).read_text(encoding="utf-8")) or {}).get("overrides") or []
        assert any(o.get("kind") == "facade_rules" and o.get("roof_weathering") is True for o in ovs), p
