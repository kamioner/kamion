import csv
import runpy
import sys
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[1] / "p99_spikes.py"


@pytest.fixture
def report(tmp_path, monkeypatch, capsys):
    def run(frames, *options):
        path = tmp_path / "frametimes.csv"
        with path.open("w", newline="", encoding="utf-8") as file:
            writer = csv.writer(file)
            writer.writerow(("frame", "t_s", "frame_ms", "cpu_main_ms", "gpu_ms"))
            for frame, (time_s, frame_ms) in enumerate(frames, start=1):
                writer.writerow((frame, time_s, frame_ms, 7, 3))

        monkeypatch.setattr(sys, "argv", [str(SCRIPT), *options, str(path)])
        runpy.run_path(str(SCRIPT), run_name="__main__")
        return capsys.readouterr().out.splitlines()

    return run


def test_spike_neighbors_use_full_csv_and_summary_uses_window(report):
    frames = [(100, 16), (124.9, 12), (125, 50), (126, 19), (127, 45), (128, 35), (129, 55)]
    lines = report(frames)
    spikes = [line.split() for line in lines if " prev " in line]

    assert [(line[0], line[1], line[7], line[9]) for line in spikes] == [
        ("25.00", "50.0", "12.0", "19.0"),
        ("27.00", "45.0", "19.0", "35.0"),
        ("29.00", "55.0", "35.0", "n/a"),
    ]
    assert lines[-1].strip() == "intervals: [2.0, 2.0]"
    assert "n=5 p50=45.00 p95=54.00 p99=54.80 >40:3" in lines[0]
    assert report(frames, "--summary") == lines[:1]


def test_single_frame_after_warmup(report):
    lines = report([(0, 12), (25, 50)])

    assert "n=1 p50=50.00" in lines[0]
    assert lines[-1].endswith("prev 12.0 next n/a")


@pytest.mark.parametrize("frames", [[], [(0, 50)]])
def test_empty_window_has_no_spike_rows(report, frames):
    lines = report(frames)

    assert len(lines) == 1
    assert lines[0].endswith("n=0 (no frames after warm-up)")
