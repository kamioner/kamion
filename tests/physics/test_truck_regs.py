"""ADR 0175: the appearance of the TRAKT tractor + curtainsider trailer agrees with the artist table of
docs/reports/REVIEW-2026-11-13-s17-mistral-r8-p4.md (UN R48 / R46 / R58 / R70 / R73 / R104, 96/53/EC, WT).

art-source/truck/regs/{tractor,trailer}.json are the measured dumps of the generators (no bake):
    blender -b --factory-startup --python tools/blender/truck/regs_audit.py -- --what tractor --out art-source/truck/regs/tractor.json
    blender -b --factory-startup --python tools/blender/truck/regs_audit.py -- --what trailer --out art-source/truck/regs/trailer.json
Regenerate them after every change of tools/blender/truck/{exterior,trailer}. Run: pytest tests/physics/test_truck_regs.py
"""
from copy import deepcopy
import json
import pathlib
import sys

import pytest

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/blender/truck"))
import regs_check  # noqa: E402

REGS = ROOT / "art-source/truck/regs"
tractor = json.loads((REGS / "tractor.json").read_text(encoding="utf-8"))["tractor"]
trailer = json.loads((REGS / "trailer.json").read_text(encoding="utf-8"))["trailer"]
dims = json.loads((ROOT / "art-source/truck/dims.json").read_text(encoding="utf-8"))["values"]


def _fails(rows):
    return [f"{r['vehicle']}: {r['item']} | {r['requirement']} | {r['measured']} | {r['source']}" for r in rows if not r["ok"]]


def test_tractor_rows():
    rows = regs_check.run(tractor=tractor)
    assert len(rows) >= 50
    assert not _fails(rows), "\n".join(_fails(rows))


def test_trailer_rows():
    rows = regs_check.run(trailer=trailer)
    assert len(rows) >= 80
    assert not _fails(rows), "\n".join(_fails(rows))


@pytest.mark.parametrize("side, sign", [("L", -1), ("P", 1)])
def test_trailer_front_position_lamps_check_each_edge(side, sign):
    shifted = deepcopy(trailer)
    bbox = shifted["objects"][f"front_lamp_lens_pos_{sign}"]["bbox"]
    bbox[:2] = [x - sign * 0.2 for x in bbox[:2]]

    rows = regs_check.run(trailer=shifted)
    item = "pozycyjne przód (białe, <= 1500 mm): od krawędzi bocznej"
    assert {row["item"]: (row["measured"], row["ok"]) for row in rows if row["item"].startswith(item)} == {
        f"{item} {label}": ("315 mm", False) if label == side else ("115 mm", True)
        for label in ("L", "P")
    }
    assert [row["item"] for row in rows if not row["ok"]] == [f"{item} {side}"]


def test_tractor_carries_no_trailer_only_equipment():
    names = tractor["objects"]
    for prefix in ("contour", "r70", "rup", "sideguard", "tri_reflector"):
        assert not [n for n in names if n.startswith(prefix)], prefix


def test_checker_catches_a_missing_reversing_lamp():
    broken = json.loads(json.dumps(trailer))
    del broken["objects"]["rear_lens_rev_L"]
    assert any("cofania" in f for f in _fails(regs_check.run(trailer=broken)))


def test_cli_requires_at_least_one_input(tmp_path, monkeypatch, capsys):
    json_out, md_out = tmp_path / "report.json", tmp_path / "report.md"
    monkeypatch.setattr(sys, "argv", ["regs_check.py", "--json", str(json_out), "--md", str(md_out)])

    with pytest.raises(SystemExit) as exc:
        regs_check.main()

    assert exc.value.code == 2
    stdout, stderr = capsys.readouterr()
    assert not stdout
    assert "--tractor" in stderr and "--trailer" in stderr
    assert not json_out.exists() and not md_out.exists()


@pytest.mark.parametrize("vehicle, other", [("tractor", "trailer"), ("trailer", "tractor")])
@pytest.mark.parametrize("with_other", [False, True])
@pytest.mark.parametrize("sample", ['{"vehicle": {}}', '{"vehicle": null}', '{"vehicle": [1]}', '{"meta": {}}',
                                   '{}', 'null', '{'])
def test_cli_rejects_invalid_explicit_input(tmp_path, monkeypatch, capsys, vehicle, other, with_other, sample):
    invalid = tmp_path / "invalid dump.json"
    invalid.write_text(sample.replace('"vehicle"', f'"{vehicle}"'), encoding="utf-8")
    report_paths = (tmp_path / "report.json", tmp_path / "report.md")
    args = ["regs_check.py", f"--{vehicle}", str(invalid),
            "--json", str(report_paths[0]), "--md", str(report_paths[1])]
    if with_other:
        args += [f"--{other}", str(REGS / f"{other}.json")]
        for path in report_paths:
            path.write_bytes(b"existing report")
    monkeypatch.setattr(sys, "argv", args)

    with pytest.raises(SystemExit) as exc:
        regs_check.main()

    assert exc.value.code == 2
    stdout, stderr = capsys.readouterr()
    assert not stdout
    assert f"--{vehicle}" in stderr and str(invalid) in stderr
    for path in report_paths:
        if with_other:
            assert path.read_bytes() == b"existing report"
        else:
            assert not path.exists()


def test_checker_catches_a_side_guard_that_starts_too_far_behind_the_support_axis():
    broken = json.loads(json.dumps(trailer))
    for name, part in broken["objects"].items():
        if name.startswith(("sideguard_-1_", "sideguard_cap_-1_", "sideguard_nose_-1")):
            part["bbox"][3] -= 0.08
    failures = _fails(regs_check.run(trailer=broken))
    assert any("osłona R73 L: przód za osią podpór" in failure for failure in failures)
    assert not any("osłona R73 R: przód za osią podpór" in failure for failure in failures)


def test_checker_catches_a_plate_mounted_right_of_the_tractor_centreline():
    broken = json.loads(json.dumps(tractor))
    plate = broken["objects"]["rear_plate"]["bbox"]
    plate[:2] = [x + 0.68 for x in plate[:2]]
    failures = _fails(regs_check.run(tractor=broken))
    assert any("tablica tył: środek względem osi" in failure for failure in failures)


def test_combination_limits_9653():
    v = {k: x["value"] for k, x in dims.items()}
    assert v["artic_length_m"] <= 16.50 and v["max_width_m"] == 2.55 and v["trailer_overall_height_m"] <= 4.00
    assert trailer["overall"][5] <= 4.00 and tractor["overall"][5] <= 4.00
    assert 2 * trailer["dims"]["half_width"] <= 2.55
