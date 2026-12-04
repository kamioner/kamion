import json
import runpy
import sys
from pathlib import Path

from PIL import Image, ImageDraw


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "paint-contrast.py"


def write_frame(directory, name, asphalt, paint=180):
    directory.mkdir(exist_ok=True)
    area = (35, 54, 64, 82)
    frame = Image.new("RGB", (100, 100), (asphalt,) * 3)
    ImageDraw.Draw(frame).rectangle(area, fill=(paint,) * 3)
    frame.save(directory / f"{name}.png")
    mask = Image.new("RGB", frame.size)
    ImageDraw.Draw(mask).rectangle(area, fill=(255, 0, 255))
    mask.save(directory / f"{name}_mask.png")


def run_report(monkeypatch, output, *directories):
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), *map(str, directories), "--json", str(output)])
    runpy.run_path(str(SCRIPT), run_name="__main__")
    return json.loads(output.read_text(encoding="utf-8"))


def test_wrong_size_alias_does_not_hide_valid_camera(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    write_frame(frames, "g3a_eye_s0262", 90)
    write_frame(frames, "g3a-eye-s0262", 60)
    Image.new("RGB", (99, 100)).save(frames / "g3a-eye-s0262_mask.png")

    report = run_report(monkeypatch, tmp_path / "metrics.json", frames)[str(frames)]

    assert set(report) == {"g3a_eye_s0262", "_summary"}
    frame = report["g3a_eye_s0262"]
    assert (frame["paint_px"], frame["asphalt_px"]) == (650, 1520)
    assert frame["ratio_display"] == 2.0
    assert report["_summary"]["frames"] == 1


def test_first_measured_alias_wins_in_sorted_order(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    write_frame(frames, "g3a_eye_s0262", 90)
    write_frame(frames, "g3a-eye-s0262", 60)

    report = run_report(monkeypatch, tmp_path / "metrics.json", frames)[str(frames)]

    assert set(report) == {"g3a-eye-s0262", "_summary"}
    assert report["_summary"]["frames"] == 1
    assert report["_summary"]["ratio_display_median"] == 3.0


def test_zero_asphalt_keeps_valid_frame_and_next_weather(tmp_path, monkeypatch, capsys):
    clear = tmp_path / "clear"
    overcast = tmp_path / "overcast"
    write_frame(clear, "a_black_asphalt", 0)
    write_frame(clear, "b_valid", 90)
    write_frame(overcast, "valid", 60)

    report = run_report(monkeypatch, tmp_path / "metrics.json", clear, overcast)

    black = report[str(clear)]["a_black_asphalt"]
    assert black["status"] == "zero_asphalt_median"
    assert black["asphalt_median"] == 0
    assert black["paint_median"] == 180
    assert black["ratio_display"] is None
    assert black["ratio_linear"] is None
    assert "zero_asphalt_median" in capsys.readouterr().out
    valid = report[str(clear)]["b_valid"]
    assert valid["ratio_display"] == 2.0
    assert valid["ratio_linear"] == 4.464
    summary = report[str(clear)]["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"], summary["invalid_ratio_frames"]) == (2, 1, 1)
    assert summary["ratio_display_median"] == summary["ratio_display_min"] == 2.0
    assert summary["asphalt_median_median"] == 45.0
    assert report[str(overcast)]["_summary"]["ratio_display_median"] == 3.0


def test_all_zero_asphalt_has_no_ratio_aggregates(tmp_path, monkeypatch):
    overcast = tmp_path / "overcast"
    write_frame(overcast, "all_black", 0, paint=0)

    report = run_report(monkeypatch, tmp_path / "metrics.json", overcast)[str(overcast)]

    assert report["all_black"]["ratio_linear"] is None
    summary = report["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"], summary["invalid_ratio_frames"]) == (1, 0, 1)
    assert summary["ratio_display_median"] is None
    assert summary["ratio_display_min"] is None
    assert summary["paint_median_max"] == 0
