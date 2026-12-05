"""Regression tests for comparisons with matching camera IDs."""

import json
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def save_frames(directory, images):
    directory.mkdir()
    for filename, shade in images.items():
        Image.new("RGB", (64, 64), (shade,) * 3).save(directory / filename)
    return directory


def run_frames(monkeypatch, report, *directories, strict=True):
    args = [str(SCRIPT), "frames", *map(str, directories), "--json", str(report)]
    if strict:
        args.append("--require-same-cameras")
    monkeypatch.setattr(sys, "argv", args)
    runpy.run_path(str(SCRIPT), run_name="__main__")


@pytest.mark.parametrize("order, expected", [
    (("clear", "overcast"), [("overcast", "route-b", "route-c")]),
    (("overcast", "clear"), [("clear", "route-c", "route-b")]),
    (("clear", "matching", "overcast"), [("overcast", "route-b", "route-c")]),
    (("clear", "overcast", "third"), [
        ("overcast", "route-b", "route-c"), ("third", "route-b", "route-d"),
    ]),
])
def test_strict_frames_reject_equal_count_with_different_ids(
    tmp_path, monkeypatch, capsys, order, expected
):
    for directory, second in (
        ("clear", "b"), ("matching", "b"), ("overcast", "c"), ("third", "d"),
    ):
        save_frames(tmp_path / directory, {"route-a.png": 80, f"route-{second}.png": 160})
    report = tmp_path / "metrics.json"
    previous = b'[{"previous": true}]\n'
    report.write_bytes(previous)

    with pytest.raises(SystemExit) as exc:
        run_frames(monkeypatch, report, *(tmp_path / name for name in order))

    diagnostics = str(exc.value.code).splitlines()
    assert diagnostics == [
        f"{tmp_path / directory} (reference: {tmp_path / order[0]}): "
        f"missing camera IDs: {[missing]}; extra camera IDs: {[extra]}"
        for directory, missing, extra in expected
    ]
    assert not capsys.readouterr().out
    assert report.read_bytes() == previous


def test_strict_frames_match_ids_with_different_file_order_and_keep_json(tmp_path, monkeypatch, capsys):
    clear = save_frames(tmp_path / "clear", {"route-a.jpg": 80, "route-a.middle.png": 160})
    overcast = save_frames(tmp_path / "overcast", {
        "route-a.middle.png": 160, "route-a.png": 80, "route-b_mask.png": 0,
    })
    third = save_frames(tmp_path / "third", {"route-a.png": 80, "route-a.middle.jpg": 160})
    report = tmp_path / "metrics.json"
    run_frames(monkeypatch, report, clear, overcast, third, strict=False)
    independent = report.read_bytes()
    independent_output = capsys.readouterr()

    run_frames(monkeypatch, report, clear, overcast, third)
    assert report.read_bytes() == independent
    assert capsys.readouterr() == independent_output
    rows = json.loads(independent)
    assert [row["mean"]["p50"] for row in rows] == [47.06] * 3
    assert [list(row["frames"]) for row in rows[:2]] == [
        ["route-a", "route-a.middle"], ["route-a.middle", "route-a"],
    ]


def test_single_and_independent_frames_keep_working(tmp_path, monkeypatch):
    clear = save_frames(tmp_path / "clear", {"route-a.png": 80, "route-b.png": 160})
    overcast = save_frames(tmp_path / "overcast", {"route-a.png": 80, "route-c.png": 240})
    report = tmp_path / "metrics.json"

    run_frames(monkeypatch, report, clear)
    [single] = json.loads(report.read_bytes())
    run_frames(monkeypatch, report, clear, overcast, strict=False)
    rows = json.loads(report.read_bytes())
    assert rows[0] == single
    assert [row["mean"]["p50"] for row in rows] == [47.06, 62.75]
