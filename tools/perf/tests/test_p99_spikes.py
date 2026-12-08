import csv
import runpy
import sys
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[1] / "p99_spikes.py"


@pytest.fixture
def write_csv(tmp_path):
    def write(frames, name="frametimes.csv"):
        path = tmp_path / name
        with path.open("w", newline="", encoding="utf-8") as file:
            writer = csv.writer(file)
            writer.writerow(("frame", "t_s", "frame_ms", "cpu_main_ms", "gpu_ms"))
            for frame, (time_s, frame_ms) in enumerate(frames, start=1):
                writer.writerow((frame, time_s, frame_ms, 7, 3))
        return path

    return write


@pytest.fixture
def invoke(monkeypatch, capsys):
    def run(*args):
        monkeypatch.setattr(sys, "argv", [str(SCRIPT), *map(str, args)])
        with pytest.raises(SystemExit) as result:
            runpy.run_path(str(SCRIPT), run_name="__main__")
        return result.value.code, capsys.readouterr()

    return run


@pytest.fixture
def report(write_csv, invoke):
    def run(frames, *options):
        code, output = invoke(*options, write_csv(frames))
        assert code == 0
        assert output.err == ""
        return output.out.splitlines()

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


@pytest.mark.parametrize("frames", [[], [(0, 50)], [(0, "brak"), (24.9, "NaN")]])
def test_empty_window_has_no_spike_rows(report, frames):
    lines = report(frames)

    assert len(lines) == 1
    assert lines[0].endswith("n=0 (no frames after warm-up)")


@pytest.mark.parametrize("options", [(), ("--summary",)])
@pytest.mark.parametrize(("line", "value"), [
    (2, "NaN"),
    (3, "brak"),
    (8, "NaN"),
    (8, "Inf"),
    (8, "-Inf"),
    (8, "brak"),
    (8, ""),
    (8, None),
])
def test_invalid_timestamp_rejects_csv_and_continues(write_csv, invoke, line, value, options):
    frames = [(100, 16), (124.9, 12), (125, 50), (126, 19), (127, 45), (128, 35), (129, 55)]
    invalid = write_csv(frames, "invalid.csv")
    valid = write_csv(frames, "valid.csv")
    lines = invalid.read_text(encoding="utf-8").splitlines()
    fields = lines[line - 1].split(",")
    if value is None:
        lines[line - 1] = fields[0]
    else:
        fields[1] = value
        lines[line - 1] = ",".join(fields)
    invalid.write_text("\n".join(lines) + "\n", encoding="utf-8")

    expected_code, expected_output = invoke(*options, valid)
    code, output = invoke(*options, invalid, valid)

    assert expected_code == 0
    assert code == 1
    assert output.out == expected_output.out
    assert output.out.startswith(f"{valid}: n=5 p50=45.00 p95=54.00 p99=54.80 >40:3")
    assert output.err.splitlines() == [
        f"{invalid}:{line}: t_s must be a finite number (got {(value or '')!r})"
    ]


@pytest.mark.parametrize("options", [(), ("--summary",)])
@pytest.mark.parametrize("value", ["NaN", "brak", "Inf", "-Inf", -1, ""])
def test_invalid_frame_in_window_rejects_csv(write_csv, invoke, value, options):
    path = write_csv([(100, 16), (124.9, 12), (125, value), (126, 50)])

    code, output = invoke(*options, path)

    assert code == 1
    assert output.out == ""
    assert output.err.splitlines() == [
        f"{path}:4: frame_ms must be a finite non-negative number (got {str(value)!r})"
    ]


@pytest.mark.parametrize("options", [(), ("--summary",)])
def test_invalid_warmup_neighbor_rejects_csv(write_csv, invoke, options):
    path = write_csv([(100, 16), (124.9, "brak"), (125, 50)])

    code, output = invoke(*options, path)

    assert code == 1
    assert output.out == ""
    assert f"{path}:3: frame_ms" in output.err


def test_unused_warmup_frame_keeps_valid_window(report):
    lines = report([(100, "brak"), (124.9, 12), (125, 50), (126, 0)])

    assert "n=2 p50=25.00" in lines[0]
    assert lines[-1].endswith("prev 12.0 next 0.0")


def test_batch_keeps_valid_runs_before_and_after_invalid_ones(write_csv, invoke):
    before = write_csv([(0, 15), (25, 45)], "before.csv")
    invalid = write_csv([(0, 15), (25, "NaN")], "invalid.csv")
    neighbor = write_csv([(0, 15), (24.9, "brak"), (25, 50)], "neighbor.csv")
    after = write_csv([(0, 15), (25, 55)], "after.csv")

    code, output = invoke("--summary", before, invalid, neighbor, after)

    assert code == 1
    lines = output.out.splitlines()
    assert len(lines) == 2
    assert lines[0].startswith(f"{before}: n=1 p50=45.00")
    assert lines[1].startswith(f"{after}: n=1 p50=55.00")
    assert [line.split(": frame_ms")[0] for line in output.err.splitlines()] == [
        f"{invalid}:3", f"{neighbor}:3"
    ]


@pytest.mark.parametrize(("fields", "display", "errors"), [
    (",n/a,0", ("n/a", "0.0"), [("cpu_main_ms", "n/a")]),
    (",7,n/a", ("7.0", "n/a"), [("gpu_ms", "n/a")]),
    (",7,NaN", ("7.0", "n/a"), [("gpu_ms", "NaN")]),
    (",Inf,-1", ("n/a", "n/a"), [("cpu_main_ms", "Inf"), ("gpu_ms", "-1")]),
    (",7", ("7.0", "n/a"), [("gpu_ms", "")]),
    ("", ("n/a", "n/a"), [("cpu_main_ms", ""), ("gpu_ms", "")]),
    (",7,0", ("7.0", "0.0"), []),
])
def test_hardware_times_are_only_required_for_displayed_spikes(
    tmp_path, write_csv, invoke, fields, display, errors
):
    path = tmp_path / "hardware.csv"
    path.write_text(
        "frame,t_s,frame_ms,cpu_main_ms,gpu_ms\n"
        "1,0,15,n/a,n/a\n"
        "2,24.9,12\n"
        f"3,25,50{fields}\n"
        "4,26,16,,n/a\n"
        "5,27,45,7,0\n",
        encoding="utf-8",
    )
    after = write_csv([(0, 15), (25, 55)], "after.csv")
    summary_code, summary = invoke("--summary", path, after)
    full_code, full = invoke(path, after)

    assert summary_code == 0
    assert summary.err == ""
    summaries = summary.out.splitlines()
    assert summaries[0].startswith(f"{path}: n=3 p50=45.00 p95=49.50 p99=49.90 >40:2")
    assert summaries[1].startswith(f"{after}: n=1 p50=55.00")
    assert all(line in full.out.splitlines() for line in summaries)
    spikes = [line.split() for line in full.out.splitlines() if " prev " in line]
    assert spikes == [
        ["25.00", "50.0", "cpu", display[0], "gpu", display[1], "prev", "12.0", "next", "16.0"],
        ["27.00", "45.0", "cpu", "7.0", "gpu", "0.0", "prev", "16.0", "next", "n/a"],
        ["25.00", "55.0", "cpu", "7.0", "gpu", "3.0", "prev", "15.0", "next", "n/a"],
    ]
    assert full_code == bool(errors)
    assert full.err.splitlines() == [
        f"{path}:4: {field} must be a finite non-negative number (got {value!r})"
        for field, value in errors
    ]


@pytest.mark.parametrize("options", [(), ("--summary",)])
def test_timing_columns_can_be_reordered_with_short_context_rows(tmp_path, invoke, options):
    canonical = tmp_path / "canonical.csv"
    canonical.write_text(
        "frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab\n"
        "1,0,15,7,3,0.7\n"
        "2,24.9,12,8,4,0.7\n"
        "3,25,50,9,5,0.7\n"
        "4,26,16,6,2,0.7\n",
        encoding="utf-8",
    )
    reordered = tmp_path / "reordered.csv"
    reordered.write_text(
        "t_s,gpu_ms,cpu_main_ms,frame,frame_ms,render_scale,mirror_n,ab\n"
        "0,3,7,1,15,0.7\n"
        "24.9,4,8,2,12,0.7\n"
        "25,5,9,3,50,0.7\n"
        "26,2,6,4,16,0.7\n",
        encoding="utf-8-sig",
    )

    canonical_code, canonical_output = invoke(*options, canonical)
    reordered_code, reordered_output = invoke(*options, reordered)

    assert canonical_code == reordered_code == 0
    assert canonical_output.err == reordered_output.err == ""
    assert reordered_output.out == canonical_output.out.replace(str(canonical), str(reordered))
    assert "n=2 p50=33.00 p95=48.30 p99=49.66 >40:1" in reordered_output.out
    if not options:
        spike = next(line for line in reordered_output.out.splitlines() if " prev " in line)
        assert spike.split() == [
            "25.00", "50.0", "cpu", "9.0", "gpu", "5.0", "prev", "12.0", "next", "16.0",
        ]


@pytest.mark.parametrize(("field", "options"), [
    ("t_s", ()), ("frame_ms", ()), ("cpu_main_ms", ()), ("gpu_ms", ()),
    ("t_s", ("--summary",)), ("frame_ms", ("--summary",)),
])
@pytest.mark.parametrize("problem", ["missing", "duplicate"])
def test_invalid_required_column_rejects_csv_and_continues(
    write_csv, invoke, field, options, problem
):
    invalid = write_csv([(0, 15), (25, 45)], "invalid.csv")
    valid = write_csv([(0, 15), (25, 55)], "valid.csv")
    lines = invalid.read_text(encoding="utf-8").splitlines()
    header = lines[0].split(",")
    if problem == "missing":
        header[header.index(field)] = "unused"
    else:
        header[0] = field
    invalid.write_text(",".join(header) + "\n" + "\n".join(lines[1:]) + "\n", encoding="utf-8")

    expected_code, expected_output = invoke(*options, valid)
    code, output = invoke(*options, invalid, valid)

    assert expected_code == 0
    assert code == 1
    assert output.out == expected_output.out
    assert output.err.splitlines() == [f"{invalid}: {problem} CSV field {field!r}"]


@pytest.mark.parametrize("hardware_header", ["", ",cpu_main_ms,cpu_main_ms"])
def test_summary_ignores_hardware_columns(tmp_path, invoke, hardware_header):
    path = tmp_path / "summary.csv"
    path.write_text(f"t_s,frame_ms{hardware_header}\n0,15\n25,50\n", encoding="utf-8")

    code, output = invoke("--summary", path)

    assert code == 0
    assert output.err == ""
    assert "n=1 p50=50.00 p95=50.00 p99=50.00 >40:1" in output.out
