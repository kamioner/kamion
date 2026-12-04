import pytest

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
