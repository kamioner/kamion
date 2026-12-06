import json
import sys

import pytest

from tools.ui import build_nav_trips as nav
from tools.ui.build_nav_trips import joins_of


@pytest.mark.parametrize("change", [{"x": 9}, {"y": 2.0001}, {"side": "N"}])
def test_conflicting_join_rejected_in_both_input_orders(change):
    first = {"from": "a", "to": "b", "side": "E", "x": 1, "y": 2}
    second = first | change

    for joins in ([first, second], [second, first]):
        with pytest.raises(SystemExit) as exc:
            joins_of({"id": "test-corridor", "joins": joins}, ["a", "b"])
        assert str(exc.value) == "conflicting joins a -> b in corridor test-corridor"


def test_joins_preserve_direction_and_round_output():
    first = {"from": "a", "to": "b", "side": "E", "x": 1.23456, "y": 2}
    back = {"from": "b", "to": "a", "side": "W", "x": 7, "y": 4}
    expected = first | {"x": 1.235}

    assert joins_of({"id": "test-corridor", "joins": [first]}, ["a", "b"]) == [expected]
    assert joins_of({"id": "test-corridor", "joins": [back, first]}, ["a", "b", "a"]) == [expected, back]
    assert joins_of({"id": "test-corridor", "joins": [first, first.copy()]}, ["a", "b"]) == [expected]
    with pytest.raises(SystemExit) as exc:
        joins_of({"id": "test-corridor", "joins": [back]}, ["a", "b"])
    assert str(exc.value) == "no join a -> b in corridor test-corridor"


@pytest.mark.parametrize("short_first", [True, False])
@pytest.mark.parametrize("args", [[], ["--check"]])
def test_conflicting_goal_links_preserve_output(tmp_path, monkeypatch, short_first, args):
    data = json.loads(nav.LINKS.read_text(encoding="utf-8"))
    index = next(i for i, link in enumerate(data["links"]) if link["id"] == "tykocin-dw671-to-rynek")
    original = data["links"][index]
    short = original | {"id": "test-short", "endX": 751848.236, "endY": 600218.802}
    data["links"].insert(index if short_first else index + 1, short)
    links = tmp_path / "route_links.json"
    links.write_text(json.dumps(data), encoding="utf-8")
    output = tmp_path / "nav_trips.json"
    previous = nav.OUT.read_bytes()
    output.write_bytes(previous)
    monkeypatch.setattr(nav, "LINKS", links)
    monkeypatch.setattr(nav, "OUT", output)
    monkeypatch.setattr(sys, "argv", ["build_nav_trips.py", *args])

    with pytest.raises(SystemExit) as exc:
        nav.main()

    message = str(exc.value)
    assert "trip tykocin in tile tykocin" in message
    for link in (original, short):
        assert f"{link['id']} ({link['endX']}, {link['endY']})" in message
    assert output.read_bytes() == previous


@pytest.mark.parametrize("first_role, second_role", [
    ("replacesRoute", "replacesRoute"),
    ("afterRoute", "afterRoute"),
    ("replacesRoute", "afterRoute"),
])
def test_goal_links_agree_before_output_rounding(first_role, second_role):
    first = {"id": "first", "tile": "tykocin", "destination": "tykocin",
             first_role: "tykocin", "endX": 751818.470, "endY": 600215.225}
    equal = first.copy()
    del equal[first_role]
    equal.update({"id": "equal", second_role: "tykocin"})
    different = equal | {"id": "different", "endY": 600215.2251}
    expected = (751818.470, 600215.225)

    assert nav.goal_of({"links": [first]}, "tykocin", "tykocin") == expected
    assert nav.goal_of({"links": [first, equal]}, "tykocin", "tykocin") == expected
    with pytest.raises(SystemExit, match=r"first .* vs different"):
        nav.goal_of({"links": [first, equal, different]}, "tykocin", "tykocin")


def test_unrelated_links_fall_back_to_control_route():
    base = {"id": "unrelated", "tile": "tykocin", "destination": "tykocin",
            "replacesRoute": "tykocin", "endX": 1, "endY": 2}
    links = [base | {"tile": "other"}, base | {"destination": "other"}, base | {"replacesRoute": "other"}]

    assert nav.goal_of({"links": links}, "tykocin", "tykocin") == nav.end_of_route("tykocin")
