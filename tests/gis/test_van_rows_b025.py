"""B-025: compare displayed van variants with the original parking draws."""

from types import SimpleNamespace

import shapely

from streetscape import life


def _generate(length=200):
    placed = []
    pl = SimpleNamespace(add=lambda proto, center, yaw, src: placed.append((proto, tuple(center), yaw, src)))
    sp = SimpleNamespace(free=lambda *args, **kwargs: True, take=lambda fp: None)
    report = {}
    life.parking(pl, [{"id": "synthetic", "poly": shapely.box(0, 0, length, 10), "parking": True}], sp, report)
    return placed, report


def test_van_rows(monkeypatch):
    # Force exhaustion of all twelve draws in a dense fleet row.
    monkeypatch.setattr(life, "_parking_proto", lambda key, t: ("van_white", 2.5))
    monkeypatch.setattr(life, "OCC_ROW", (1, 1))
    with monkeypatch.context() as old:
        old.setattr(life, "_display_van", lambda proto, *args: proto)
        before, report = _generate()
    after, updated = _generate()
    assert _generate() == (after, updated)
    assert report == updated
    assert [p[1:] for p in before] == [p[1:] for p in after]
    colours = [p[0] for p in after]
    assert set(colours) <= {"van_white", "van_white2", "van_silver"}

    def pairs(items):
        return sum(a[0] == b[0] for a, b in zip(items, items[1:]))

    print(len(after), pairs(before), pairs(after))
    assert pairs(before) > pairs(after) == 0
    for period in range(1, len(colours) // 2 + 1):
        assert colours[period:] != colours[:-period]


def test_mixed_row_preserves_draws(monkeypatch):
    with monkeypatch.context() as old:
        old.setattr(life, "_display_van", lambda proto, *args: proto)
        before, report = _generate(500)
    after, updated = _generate(500)
    assert _generate(500) == (after, updated)
    assert updated == report

    def layout(items):
        return [("van" if p.startswith("van_") else p, *pose) for p, *pose in items]

    def repeats(items):
        vans = [p for p, *_ in items if p.startswith("van_")]
        return sum(a == b for a, b in zip(vans, vans[1:]))

    assert layout(before) == layout(after)
    print(report["parking"], repeats(before), repeats(after))
    assert repeats(before) > repeats(after) == 0
