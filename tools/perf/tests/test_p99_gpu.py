import csv

import pytest

import p99_gpu


HEADER = "frame,t_s,frame_ms,cpu_main_ms,gpu_ms\n"
WARMUP = "1,0,16,5,99\n2,24.9,100,99,99\n"


@pytest.mark.parametrize(
    ("gpu_ms", "gpu_summary", "spike_summary"),
    [
        ((0, 0, 0), "0/3 samples (no GPU timing)", "0/2 gpu0 2"),
        (
            (34, 0, 20),
            "2/3 samples p50 27.00 ms p90 32.60 ms p95 33.30 ms"
            " >33.3 ms: 50.0% >34 ms: 0.0%",
            "1/2 gpu0 0",
        ),
        (
            (34, 40, 20),
            "3/3 samples p50 34.00 ms p90 38.80 ms p95 39.40 ms"
            " >33.3 ms: 66.7% >34 ms: 33.3%",
            "1/2 gpu0 0",
        ),
    ],
)
def test_gpu_coverage_keeps_cpu_and_spike_metrics(tmp_path, capsys, gpu_ms, gpu_summary, spike_summary):
    path = tmp_path / "frametimes.csv"
    path.write_text(
        HEADER + WARMUP + f"3,25,50,35,{gpu_ms[0]}\n4,26,19,5,{gpu_ms[1]}\n5,27,45,7,{gpu_ms[2]}\n",
        encoding="utf-8",
    )

    p99_gpu.main([str(path)])

    assert capsys.readouterr().out == (
        f"{path} gpu {gpu_summary} | cpu p50 7.0 ms p95 32.2 ms"
        f" | spikes gpu>33.3 {spike_summary} cpu>30 1"
        f" | gpu0 frames total {gpu_ms.count(0)}\n"
    )


def test_empty_window_and_legacy_gate3_run_id(tmp_path, monkeypatch, capsys):
    empty = tmp_path / "empty.csv"
    empty.write_text(HEADER, encoding="utf-8")
    path = tmp_path / "saved-run" / "RFGL34SJYDZ" / "drive" / "frametimes.csv"
    path.parent.mkdir(parents=True)
    path.write_text(HEADER + WARMUP, encoding="utf-8")
    monkeypatch.setattr(p99_gpu, "BASE", tmp_path)

    p99_gpu.main([str(empty), "saved-run"])

    assert capsys.readouterr().out.splitlines() == [
        f"{empty} no frame samples",
        "saved-run no frame samples after warm-up",
    ]


@pytest.mark.parametrize("position", [0, 1, 2])
@pytest.mark.parametrize("is_run_id", [False, True])
def test_missing_input_keeps_all_valid_summaries(tmp_path, monkeypatch, capsys, position, is_run_id):
    gate3 = tmp_path / "gate3"
    monkeypatch.setattr(p99_gpu, "BASE", gate3)
    relative_csv = "RFGL34SJYDZ/drive/frametimes.csv"
    saved_run = "saved-run.csv"
    legacy_csv = gate3 / saved_run / relative_csv
    legacy_csv.parent.mkdir(parents=True)
    legacy_csv.write_text(HEADER + WARMUP + "3,25,50,7,45\n", encoding="utf-8")
    direct_csv = tmp_path / "direct.csv"
    direct_csv.write_text(HEADER + WARMUP + "3,25,33,12,30\n", encoding="utf-8")
    good_args = [str(direct_csv), saved_run]

    assert p99_gpu.main(good_args) is None
    control = capsys.readouterr()
    assert len(control.out.splitlines()) == 2
    assert control.err == ""

    missing_csv = tmp_path / "missing" / "trace.CSV"
    missing_arg = "missing-run" if is_run_id else str(missing_csv)
    expected_csv = gate3 / missing_arg / relative_csv if is_run_id else missing_csv
    good_args.insert(position, missing_arg)

    assert p99_gpu.main(good_args) == 1
    captured = capsys.readouterr()
    assert captured.out == control.out
    assert captured.err.startswith(f"{missing_arg!r}: cannot read CSV {expected_csv}: ")
    assert len(captured.err.splitlines()) == 1


def test_timing_report_is_independent_of_column_order(tmp_path, capsys):
    rows = list(csv.reader(
        (HEADER + WARMUP + "3,25,50,8,36\n4,26,19,9,18\n5,27,45,10,38\n").splitlines()
    ))
    expected = (
        "gpu 3/3 samples p50 36.00 ms p90 37.60 ms p95 37.80 ms"
        " >33.3 ms: 66.7% >34 ms: 66.7% | cpu p50 9.0 ms p95 9.9 ms"
        " | spikes gpu>33.3 2/2 gpu0 0 cpu>30 0 | gpu0 frames total 0"
    )
    for columns in [(0, 1, 2, 3, 4), (0, 1, 2, 4, 3), (4, 3, 0, 2, 1)]:
        path = tmp_path / "frametimes.csv"
        with path.open("w", encoding="utf-8", newline="") as stream:
            csv.writer(stream).writerows([row[index] for index in columns] for row in rows)

        assert p99_gpu.main([str(path)]) is None
        assert capsys.readouterr().out == f"{path} {expected}\n"


@pytest.mark.parametrize(
    ("gpu_columns", "problem"),
    [("render_scale", "missing"), ("gpu_ms,gpu_ms", "duplicate")],
)
def test_rejects_missing_or_duplicate_gpu_field(tmp_path, capsys, gpu_columns, problem):
    path = tmp_path / "frametimes.csv"
    path.write_text(f"frame,t_s,frame_ms,cpu_main_ms,{gpu_columns}\n", encoding="utf-8")

    assert p99_gpu.main([str(path)]) == 1
    captured = capsys.readouterr()
    assert captured.out == ""
    assert captured.err == f"{path}: {problem} CSV field 'gpu_ms'\n"


@pytest.mark.parametrize("value", ["NaN", "inf", "-inf", "-1", ""])
def test_invalid_gpu_timing_in_window_suppresses_summary(tmp_path, capsys, value):
    path = tmp_path / "frametimes.csv"
    path.write_text(HEADER + WARMUP + f"3,25,50,7,{value}\n4,26,45,11,40\n", encoding="utf-8")

    assert p99_gpu.main([str(path)]) == 1
    captured = capsys.readouterr()
    assert captured.out == ""
    assert f"{path}: line 4: invalid gpu_ms {value!r}" in captured.err


def test_invalid_gpu_timing_before_window_is_ignored(tmp_path, capsys):
    path = tmp_path / "frametimes.csv"
    path.write_text(HEADER + "1,10,16,5,NaN\n2,34.9,100,99,-1\n3,35,50,7,45\n", encoding="utf-8")

    assert p99_gpu.main([str(path)]) is None
    captured = capsys.readouterr()
    assert "gpu 1/1 samples" in captured.out
    assert "spikes gpu>33.3 1/1" in captured.out
    assert captured.err == ""


@pytest.mark.parametrize(("field", "index"), [("frame_ms", 2), ("cpu_main_ms", 3)])
@pytest.mark.parametrize("value", ["NaN", "inf", "-inf", "-1", "n/a", "", None])
def test_invalid_frame_or_cpu_timing_rejects_run_and_keeps_later_runs(
    tmp_path, capsys, field, index, value
):
    bad = tmp_path / "bad.csv"
    row = ["3", "25", "50", "7", "45"]
    if value is None:
        row = row[:index]
    else:
        row[index] = value
    bad.write_text(
        HEADER.rstrip("\n") + ',note\n1,0,16,5,0,"warm\nup"\n2,24.9,19,8,0\n'
        + ",".join(row) + "\n",
        encoding="utf-8",
    )
    good = tmp_path / "good.csv"
    good.write_text(HEADER + WARMUP + "3,25,50,7,45\n", encoding="utf-8")

    p99_gpu.main([str(good)])
    control = capsys.readouterr()

    assert p99_gpu.main([str(bad), str(good)]) == 1
    captured = capsys.readouterr()
    assert captured.out == control.out
    assert captured.err.startswith(f"{bad}: line 5: invalid {field} {value!r} (")
    assert len(captured.err.splitlines()) == 1


def test_zero_frame_and_cpu_times_with_invalid_warmup(tmp_path, capsys):
    path = tmp_path / "frametimes.csv"
    path.write_text(HEADER + "1,10,NaN,n/a,0\n2,34.9,-1,inf,0\n3,35,0,0,45\n", encoding="utf-8")

    assert p99_gpu.main([str(path)]) is None
    captured = capsys.readouterr()
    assert "gpu 1/1 samples" in captured.out
    assert "cpu p50 0.0 ms p95 0.0 ms" in captured.out
    assert "spikes gpu>33.3 0/0" in captured.out
    assert captured.err == ""


@pytest.mark.parametrize(
    ("prefix", "bad_row", "line", "raw"),
    [
        ("", "1,NaN,16,5,0\n", 2, "'NaN'"),
        (WARMUP, "3,NaN,50,7,45\n", 4, "'NaN'"),
        (WARMUP, "3,inf,50,7,45\n", 4, "'inf'"),
        ("1,0,16,5,0,\"warm\nup\"\n", "2,n/a,50,7,45\n", 4, "'n/a'"),
        (WARMUP, "3\n", 4, "None"),
        (WARMUP, "3,,50,7,45\n", 4, "''"),
        (WARMUP + "3,25,50,7,NaN\n", "4,-inf,16,5,0\n", 5, "'-inf'"),
    ],
)
def test_invalid_elapsed_time_rejects_run_and_keeps_later_runs(
    tmp_path, capsys, prefix, bad_row, line, raw
):
    bad = tmp_path / "bad.csv"
    bad.write_text(HEADER.rstrip("\n") + ",note\n" + prefix + bad_row, encoding="utf-8")
    good = tmp_path / "good.csv"
    good.write_text(HEADER + WARMUP + "3,25,50,7,45\n", encoding="utf-8")

    p99_gpu.main([str(good)])
    control = capsys.readouterr()

    assert p99_gpu.main([str(bad), str(good)]) == 1
    captured = capsys.readouterr()
    assert captured.out == control.out
    assert captured.err == f"{bad}: line {line}: invalid t_s {raw} (expected a finite time)\n"


@pytest.mark.parametrize(
    ("previous", "current"),
    [("24.9000", "24.8000"), ("27.3673", "27.3600"), ("27.3673", "24.9000")],
)
def test_elapsed_order_rejects_backwards_time_and_keeps_later_runs(
    tmp_path, capsys, previous, current
):
    bad = tmp_path / "bad.csv"
    bad.write_text(
        HEADER.rstrip("\n") + ',note\n1,0,16,5,0,"warm\nup"\n'
        f"2,{previous},50,7,45\n3,{current},50,7,45\n4,28,16,5,30\n",
        encoding="utf-8",
    )
    good = tmp_path / "good.csv"
    good.write_text(HEADER + WARMUP + "3,25,50,7,45\n", encoding="utf-8")

    p99_gpu.main([str(good)])
    control = capsys.readouterr()

    assert p99_gpu.main([str(bad), str(good)]) == 1
    captured = capsys.readouterr()
    assert captured.out == control.out
    assert captured.err == (
        f"{bad}: line 5: t_s moved backwards from {previous!r} to {current!r}\n"
    )


def test_elapsed_order_accepts_equal_times_after_csv_rounding(tmp_path, capsys):
    path = tmp_path / "frametimes.csv"
    path.write_text(
        HEADER + WARMUP + "3,24.9000,16,5,0\n4,25.0000,50,7,45\n5,25.0000,16,5,30\n",
        encoding="utf-8",
    )

    assert p99_gpu.main([str(path)]) is None
    captured = capsys.readouterr()
    assert "gpu 2/2 samples" in captured.out
    assert "spikes gpu>33.3 1/1" in captured.out
    assert captured.err == ""
