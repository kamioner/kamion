import json
import runpy
import sys
from pathlib import Path

from PIL import Image, ImageDraw


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "hedge-metrics.py"


def write_pair(directory, camera, mask_size, hedge_area=None):
    Image.new("RGB", (128, 64), (90, 60, 50)).save(directory / f"{camera}.png")
    mask = Image.new("RGB", mask_size)
    if hedge_area is not None:
        ImageDraw.Draw(mask).rectangle(hedge_area, fill=(255, 0, 255))
    mask.save(directory / f"{camera}_mask.png")


def test_dimension_mismatch_keeps_later_camera_measurements(tmp_path, monkeypatch, capsys):
    write_pair(tmp_path, "bad", (128, 32), (0, 0, 127, 31))
    write_pair(tmp_path, "bad_same_aspect", (64, 32))
    write_pair(tmp_path, "sparse", (128, 64), (62, 31, 62, 31))
    write_pair(tmp_path, "valid", (128, 64), (8, 8, 119, 55))
    output = tmp_path / "metrics.json"
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(tmp_path), "bad", "bad_same_aspect",
                                     "sparse", "valid", "--json", str(output)])

    runpy.run_path(str(SCRIPT), run_name="__main__")

    report = json.loads(output.read_text(encoding="utf-8"))
    for camera, size in [("bad", [128, 32]), ("bad_same_aspect", [64, 32])]:
        assert report[camera] == {"status": "dimension_mismatch", "frame_size": [128, 64], "mask_size": size}
    assert report["sparse"] == {"px": 16}
    assert report["valid"] == {"px": 338960, "share": 64.65, "p50": 25.7,
                               "sigma": 0.0, "r_b": 15.7, "sat": 44.4}

    diagnostic, *_ = capsys.readouterr().out.splitlines()
    assert "bad" in diagnostic.split()
    assert "dimension_mismatch" in diagnostic
    assert "[128, 64]" in diagnostic and "[128, 32]" in diagnostic
