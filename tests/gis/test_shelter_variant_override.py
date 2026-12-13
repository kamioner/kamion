"""B-042: synthetic assignments, no claim about the actual shelter models in Dojlidy."""

import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))
from streetscape import furniture as FU  # noqa: E402


@pytest.fixture
def place(monkeypatch):
    line = SimpleNamespace(frame=lambda s: (np.array([1., 0.]), np.array([0., 1.])),
                           offset_point=lambda s, d: np.array([s, d]))
    road = SimpleNamespace(line=line, hw_at=lambda s: 3.)
    monkeypatch.setattr(FU, "nearest_chain", lambda net, q, dist: (0, road, q[0], 1))
    monkeypatch.setattr(FU, "side_surface_offset", lambda *args: (None, 0, 0, 0))

    def run(mapping=None, rural=False):
        nodes = [{"osm_node": key, "geometry": {"coordinates": [x, 5]},
                  "tags": {"highway": "bus_stop", "shelter": tag}}
                 for key, x, tag in [(11, 0, "yes"), (12, 50, "yes"), (3000011324, 100, "no")]]
        src = {"osm": {"nodes": nodes, "ways": []},
               "bdot10k": {"OT_OIKM_P": [{"geometry": {"coordinates": [150, 5]}}], "OT_BUWT_P": []}}
        rules = [{"kind": "bus_stop_rules", "respect_shelter_no": True},
                 {"kind": "facade_rules", "rural_shelters": rural}]
        if mapping is not None:
            rules.append({"kind": "bus_stop_rules", "shelter_variant_by_node": mapping})
        placer = FU.Placer(lambda e, n: np.zeros_like(e))
        FU.misc_points(placer, None, src, (0, 0), {}, set(), rules)
        return placer.items

    return run


@pytest.mark.parametrize("rural", [False, True])
def test_only_mapped_node_changes(place, rural):
    baseline = place(rural=rural)
    expected = [FU.shelter_variant((x, 5), rural) for x in (0, 50, 150)]
    assert [i["p"] for i in baseline if i["src"] == "bus_stop"] == expected
    model = "bus_shelter_9m" if rural else "bus_shelter_rural_green"
    changed = place({"11": model}, rural)
    assert [i["p"] for i in changed if i["src"] == "bus_stop"] == [model, *expected[1:]]
    assert changed[2:] == baseline[2:]  # first shelter and its bin may differ


def test_unknown_model_names_the_node(place):
    with pytest.raises(ValueError, match="waste_bin.*11"):
        place({11: "waste_bin"})


def test_no_shelter_keeps_sign_and_bin(place):
    items = place({3000011324: "bus_shelter_black"})
    assert items == place()
    assert [i["p"] for i in items if i["src"] == "bus_stop:osm:node/3000011324"] == ["sign_post", "plate_D-15"]
