import sys

from PIL import Image
import pytest

from tools.rendering import windscreen_measure


def write_frame(root, case, camera, size, gray=96):
    path = root / case / f"{camera}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.new("RGB", size, (gray, gray, gray)).save(path)
    return path


@pytest.mark.parametrize(
    "size, preview_size, driver_crop, dash_crop",
    [
        ((2340, 1080), (960, 443), (1006, 260), (1006, 260)),
        ((960, 540), (960, 540), (416, 130), (416, 130)),
        ((480, 270), (960, 540), (212, 65), (212, 65)),
    ],
)
def test_native_crops_and_measurement(tmp_path, monkeypatch, size, preview_size, driver_crop, dash_crop):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for camera in ("cab-driver", "cab-dash"):
        write_frame(before, "High-clear", camera, size)
        write_frame(after, "High-clear", camera, size, gray=128)
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out)])

    windscreen_measure.main()

    report = (out / "measure.txt").read_text(encoding="utf-8")
    assert report.count("road mean 37.6->50.2") == 2
    for camera, crop_size in (("cab-driver", driver_crop), ("cab-dash", dash_crop)):
        with Image.open(out / f"diff_High-clear_{camera}.jpg") as diff:
            assert diff.size == preview_size
        with Image.open(out / f"pair_High-clear_{camera}.jpg") as pair:
            assert pair.size == crop_size
            width, height = pair.size
            assert pair.getpixel((width // 4, height // 2)) == (96, 96, 96)
            assert pair.getpixel((3 * width // 4, height // 2)) == (128, 128, 128)


@pytest.mark.parametrize(
    "problem, expected",
    [
        ("mismatch", "size mismatch (before 160x90, after 320x180)"),
        ("aspect", "unsupported aspect ratio (160x100)"),
        ("tiny", "image too small (16x9)"),
        ("missing", "missing paired PNG"),
        ("corrupt", "cannot read PNG"),
    ],
)
def test_invalid_later_pair_leaves_no_partial_output(tmp_path, monkeypatch, capsys, problem, expected):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for root in (before, after):
        write_frame(root, "High-clear", "cab-driver", (160, 90))
    size = {"aspect": (160, 100), "tiny": (16, 9)}.get(problem, (160, 90))
    write_frame(before, "High-overcast", "cab-dash", size)
    if problem != "missing":
        path = write_frame(after, "High-overcast", "cab-dash", (320, 180) if problem == "mismatch" else size)
        if problem == "corrupt":
            path.write_bytes(path.read_bytes()[:50])
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out)])

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    stderr = capsys.readouterr().err
    assert "High-overcast" in stderr and "cab-dash" in stderr
    assert expected in stderr
    assert not out.exists()
