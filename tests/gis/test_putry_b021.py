"""B-021: authored paint and glazed sound screens at the northbound Putry approach."""
import json

import numpy as np
import pytest
from shapely.geometry import LineString, Point

from roads import authored_paint, pipeline, standards
from roads.meshing import MeshBuf
from roads.through_lines import _Top
from streetscape import furniture, materials


REGION = "bialystok-industrial-c"
PREFIX = "putry-ring-s-"
EAST_WALL = "2BE4B432-42E7-1BF0-E053-CC2BA8C0D140:0"
LINK_WALL = "2BE4B432-42E9-1BF0-E053-CC2BA8C0D140:0"


def test_putry_paint_drapes_on_the_northbound_approach(piers_check):
    _, world = piers_check
    paint = {o["id"].removeprefix(PREFIX): o for o in world.net.authored
             if o["id"].startswith(PREFIX) and o.get("kind") in {"painted_arrow", "painted_line"}}
    assert {k: o["turns"] for k, o in paint.items() if o["kind"] == "painted_arrow"} == {
        "p8-left": ["left"], "p8-middle": ["through", "left"], "p8-right": ["through"],
    }

    road = MeshBuf()
    road.parts.extend(world.buf.parts)
    base = len(road.parts)
    report, applied, stale = {}, [], []
    authored_paint.paint(road, paint.values(), report, applied, stale)
    assert not stale
    assert len(applied) == 4
    assert all(item.get("tris_off_carriageway", 0) == 0 for item in report["authored_paint"])

    top = _Top(world.buf.parts)
    glyphs = [p for p in road.parts[base:] if p.src.startswith("AP-P-8@")]
    assert len(glyphs) == 3
    stop = [p for p in road.parts[base:] if p.src.startswith("AP-P-14@")]
    assert len(stop) == 10
    axis = np.diff(np.asarray(paint["stop"]["polyline_en"]), axis=0)[0]
    axis /= np.linalg.norm(axis)
    for dash in stop:
        xy = dash.V[dash.T.reshape(-1), :2]
        assert np.ptp(xy @ axis) == pytest.approx(standards.P14_LEN)
        assert np.ptp(xy @ [-axis[1], axis[0]]) == pytest.approx(standards.P14_DEPTH)
    for part in glyphs + stop:
        vertices = part.V[np.unique(part.T)]
        assert np.all(vertices[:, 2] > top.z(vertices[:, :2]))
    assert max(g.V[np.unique(g.T), 1].max() for g in glyphs) < min(p.V[:, 1].min() for p in stop)


def test_putry_glazing_has_a_dark_base_and_spares_other_noise_walls():
    region = pipeline.load_region(REGION)
    origin = np.array([region["origin"]["x"], region["origin"]["y"]])
    overrides = pipeline.load_overrides(REGION)
    rule = next(o for o in overrides if o["id"] == PREFIX + "noise-barrier-glazed")
    path = pipeline.REGIONS / REGION / "generated" / "streetscape_sources.json"
    bdot = json.loads(path.read_text(encoding="utf-8"))["bdot10k"]["OT_OIKM_L"]
    zone = rule["zones"][0]
    circle = Point(*zone["center_epsg2180"]).buffer(zone["radius_m"])
    affected = {f["id"] for f in bdot if LineString(f["geometry"]["coordinates"]).intersects(circle)}
    assert affected == {EAST_WALL, LINK_WALL}
    local = [f for f in bdot if f["id"] in affected]
    src = {"bdot10k": {"OT_OIKM_L": local}, "osm": {"ways": []}}

    buf = MeshBuf()
    lin = furniture.Lin(buf, lambda e, n: np.zeros_like(e))
    report = {}
    styles = [o for o in overrides if o["id"] in {rule["id"], "andersa-ne-noise-barrier-glazed"}]
    furniture.noise_barriers(lin, src, origin, None, report, overrides=styles)
    assert rule["id"] not in report["noise_barriers"]["zones_stale"]
    for ident in affected:
        parts = [p for p in buf.parts if p.src == f"bdot:{ident}"]
        glass = [p for p in parts if p.mat == "noise_glass"]
        assert any(p.V[:, 2].min() == pytest.approx(1.6) for p in glass)
        assert any(p.mat == "noise_panel_dark" and p.V[:, 2].max() == pytest.approx(1.6) for p in parts)
        assert any(p.layer == "collision" and p.V[:, 2].max() == pytest.approx(standards.NOISE_BARRIER_H) for p in parts)
        if ident == EAST_WALL:
            assert any(p.V[:, 2].max() == pytest.approx(5.2) for p in glass)
            zones, _ = furniture._noise_style_overrides(styles, origin)
            inside_overlap = np.array([[-529.5, 80.0], [-529.4, 81.0]])
            _, style = furniture._noise_runs(inside_overlap, zones, {})[0]
            assert style["height_m"] == 5.2

    tinted = materials.M["noise_glass"]
    r, g, b = tinted["color"]
    assert g > max(r, b)
    assert tinted["blend"] and 0 < tinted["alpha"] < 1
    # RegionImporter selects World Car Glass by shader and enables _SCREEN_SHEET
    # only when the screen dictionary survives export.
    assert tinted["shader"] == "car_glass"
    assert isinstance(tinted["screen"], dict)
    for panel in ("noise_panel_dark", "noise_panel"):
        assert not materials.M[panel].get("blend", False)

    # Same BDOT geometry without the local glazing zones is the opaque control.
    control = MeshBuf()
    furniture.noise_barriers(furniture.Lin(control, lambda e, n: np.zeros_like(e)),
                             src, origin, None, {}, overrides=[])
    for ident in affected:
        parts = [p for p in control.parts if p.src == f"bdot:{ident}"]
        assert not any(p.mat == "noise_glass" for p in parts)
        assert any(p.mat == "noise_panel_dark" and
                   p.V[:, 2].max() == pytest.approx(standards.NOISE_BARRIER_H) for p in parts)
