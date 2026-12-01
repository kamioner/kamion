import numpy as np
import pytest
from rasterio.io import MemoryFile
from rasterio.transform import from_origin

from tools.worldgen import powiaty
from tools.worldgen.navgraph.build_route_graph import audit_unmapped
from tools.worldgen.regions import get
from tools.worldgen.wave_corridors import matches


def test_corridor_rejects_different_links_inside_tile_and_the_wrong_crossing():
    tiles = {
        rid: {"id": rid, "xmin": x, "ymin": 0, "xmax": x + 20, "ymax": 20}
        for rid, x in zip("abc", (0, 20, 40))
    }
    plan = [("a", "b", [(20, 5)]), ("b", "c", [(40, 5)])]
    endpoints = {
        "a": ({}, {"route": (20, 5)}),
        "b": ({"link:main": (20, 5)}, {"link:main": (40, 5), "link:other": (40, 5)}),
        "c": ({"route": (40, 5)}, {}),
    }
    joins = [
        {"from": "a", "to": "b", "side": "E", "exit": "route", "entry": "link:main", "gapM": 0},
        {"from": "b", "to": "c", "side": "E", "exit": "link:main", "entry": "route", "gapM": 0},
    ]
    assert matches(joins, plan, tiles, endpoints)
    assert not matches([joins[0], dict(joins[1], exit="link:other")], plan, tiles, endpoints)
    wrong_crossing = [plan[0], ("b", "c", [(40, 18)])]
    assert not matches(joins, wrong_crossing, tiles, endpoints)


def test_local_prg_extension_covers_pilot_and_dw670_but_rejects_an_uncovered_box():
    for tile in ("dk65-grajewo-09", "dw670-01", "dw670-21"):
        assert powiaty.powiaty_for_bbox(powiaty.ring_bbox(get(tile).origin))
    with pytest.raises(ValueError, match="uncovered"):
        powiaty.powiaty_for_bbox((700000, 640000, 702000, 642000))


def test_restrictions_audit_flags_the_local_loss_and_reports_clipped_reference():
    graph = {"nodes": [{"osm_node": 42}], "edges": [{"osm_way": 3}]}
    rows = [{"id": 1, "from_way": 3, "to_way": 4, "via_node": 42},
            {"id": 2, "from_way": 3, "to_way": 5, "via_node": 43},
            {"id": 3, "from_way": 6, "to_way": 7, "via_ways": [3]}]
    assert audit_unmapped({1, 2, 3}, rows, graph) == ([1, 3], [2])


def test_ortho_coverage_counts_source_mask_even_for_black_pixels():
    from tools.worldgen.build_region import ortho_mask_coverage

    profile = dict(driver="GTiff", width=2, height=2, count=3, dtype="uint8",
                   transform=from_origin(20, 30, 1, 1), crs="EPSG:2180")
    bounds = (20, 28, 22, 30)
    with MemoryFile() as first, MemoryFile() as second:
        for file, mask in ((first, [[0, 255], [255, 255]]), (second, [[255, 0], [0, 0]])):
            with file.open(**profile) as dst:
                dst.write(np.zeros((3, 2, 2), dtype="uint8"))
                dst.write_mask(np.array(mask, dtype="uint8"))
        with first.open() as a, second.open() as b:
            assert ortho_mask_coverage([a], bounds, resolution=1) == (1, 4)
            assert ortho_mask_coverage([a, b], bounds, resolution=1) == (0, 4)
