import csv
import sys

import pytest

from tools.telemetry import plot_input_feel


def write_trace(directory, case, value=0, times=(0,)):
    directory.mkdir(exist_ok=True)
    with (directory / f"{case}.csv").open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["t", "target_m", *(key for key, _ in plot_input_feel.PANELS)])
        for time in times:
            writer.writerow([time, 0, *[value] * len(plot_input_feel.PANELS)])


def run_plot(monkeypatch, dirs, cases, out, *options):
    monkeypatch.setattr(sys, "argv", ["plot_input_feel.py", *map(str, dirs),
                                     "--cases", cases, "--out", str(out), *options])
    plot_input_feel.main()


def test_missing_comparison_traces_block_the_entire_batch(tmp_path, monkeypatch, capsys):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    write_trace(before, "complete")
    write_trace(after, "complete")
    write_trace(before, "missing_after")
    write_trace(after, "missing_before")

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [before, after], "complete,missing_after,missing_before", out)

    assert result.value.code == 2
    error = capsys.readouterr().err
    assert f"missing_after (po): {after / 'missing_after.csv'}" in error
    assert f"missing_before (przed): {before / 'missing_before.csv'}" in error
    assert not list(out.glob("*.png"))


def test_missing_single_trace_does_not_produce_an_empty_plot(tmp_path, monkeypatch, capsys):
    single, out = tmp_path / "single", tmp_path / "out"
    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [single], "missing", out)

    assert result.value.code == 2
    assert "missing (pojedynczy)" in capsys.readouterr().err
    assert not list(out.glob("*.png"))


@pytest.mark.parametrize(("column", "bad_value", "diagnostic"), [
    ("articulation_deg", "NaN", "CSV line 102: column articulation_deg has non-finite value"),
    ("target_m", "inf", "CSV line 102: column target_m has non-finite value"),
    ("kmh", "-inf", "CSV line 102: column kmh has non-finite value"),
    ("t", "nan", "CSV line 102: column t has non-finite value"),
    ("cmd", "", "CSV line 102: column cmd has invalid value"),
    ("target_m", None, "CSV header at line 1 missing required columns: target_m"),
    ("column_deg", None, "CSV header at line 1 missing required columns: column_deg"),
])
def test_invalid_plot_values_block_the_entire_batch(tmp_path, monkeypatch, capsys, column, bad_value, diagnostic):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for directory in (before, after):
        write_trace(directory, "complete", times=(0, 1))
        write_trace(directory, "invalid", times=range(102))
    invalid_path = after / "invalid.csv"
    with invalid_path.open(newline="") as stream:
        rows = list(csv.reader(stream))
    index = rows[0].index(column)
    if bad_value is None:
        for row in rows:
            del row[index]
    else:
        rows[101][index] = bad_value
        rows[102][index] = bad_value
    with invalid_path.open("w", newline="") as stream:
        csv.writer(stream).writerows(rows)

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [before, after], "complete,invalid", out)

    assert result.value.code == 2
    assert f"invalid (po): {invalid_path}: {diagnostic}" in capsys.readouterr().err
    assert not out.exists()


@pytest.mark.parametrize(("bad_field", "side", "line"), [
    ('"0', "po", 1501),
    ('"0"0', "po", 1501),
    ('"0\n', "pojedynczy", 1501),
    ('"kmh"0', "przed", 1),
])
def test_invalid_csv_syntax_blocks_the_entire_batch(tmp_path, monkeypatch, capsys, bad_field, side, line):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    dirs = [before] if side == "pojedynczy" else [before, after]
    for directory in dirs:
        write_trace(directory, "complete", times=(0, 1))
        write_trace(directory, "invalid", times=range(1500))
    path = (after if side == "po" else before) / "invalid.csv"
    records = path.read_text().splitlines()
    prefix, _ = records[line - 1].rsplit(",", 1)
    records[line - 1] = f"{prefix},{bad_field}"
    path.write_text("\n".join(records) + "\n")

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, dirs, "complete,invalid", out)

    assert result.value.code == 2
    error = capsys.readouterr().err
    assert f"invalid ({side}): {path}: CSV line {line}: invalid CSV syntax:" in error
    assert "Traceback" not in error
    assert not out.exists()


@pytest.mark.parametrize(("column", "side", "duplicate_first"), [
    ("articulation_deg", "po", False),
    ("articulation_deg", "po", True),
    ("articulation_deg", "przed", False),
    ("t", "po", False),
    ("target_m", "pojedynczy", False),
])
def test_duplicate_required_header_blocks_the_entire_batch(
    tmp_path, monkeypatch, capsys, column, side, duplicate_first
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    dirs = [before] if side == "pojedynczy" else [before, after]
    for directory in dirs:
        write_trace(directory, "complete", times=(0, 1))
        write_trace(directory, "ambiguous", value=1, times=(0, 1))

    invalid_dir = after if side == "po" else before
    invalid_path = invalid_dir / "ambiguous.csv"
    with invalid_path.open(newline="") as stream:
        header, *rows = csv.reader(stream)
    index = header.index(column)
    position = index if duplicate_first else len(header)
    header.insert(position, column)
    for row in rows:
        row.insert(position, row[index] if column == "t" else "0")
    with invalid_path.open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(header)
        writer.writerows(rows)

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, dirs, "complete,ambiguous", out)

    assert result.value.code == 2
    assert (f"ambiguous ({side}): {invalid_path}: CSV header at line 1 has "
            f"duplicate required columns: {column}") in capsys.readouterr().err
    assert not out.exists()


@pytest.mark.parametrize(("mutation", "declared_extra", "field_delta"), [
    ("before_angle", False, 1),
    ("trailing", False, 1),
    ("missing", False, -1),
    ("before_angle", True, 1),
    ("trailing", True, 1),
    ("missing", True, -1),
])
def test_record_width_must_match_full_header(
    tmp_path, monkeypatch, capsys, mutation, declared_extra, field_delta
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for directory in (before, after):
        write_trace(directory, "complete", times=(0, 1))
        write_trace(directory, "wrong_width", times=(0, 1))

    path = after / "wrong_width.csv"
    with path.open(newline="") as stream:
        header, first, second = csv.reader(stream)
    if declared_extra:
        header.append("notes")
        first.append("quoted, first line\nsecond line")
        second.append("unused")
    if mutation == "before_angle":
        second.insert(header.index("articulation_deg"), "0")
    elif mutation == "trailing":
        second.append("0")
    else:
        second.pop()
    with path.open("w", newline="") as stream:
        csv.writer(stream).writerows([header, first, [], second])

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [before, after], "complete,wrong_width", out)

    assert result.value.code == 2
    expected = len(header)
    line = 5 if declared_extra else 4
    assert (f"wrong_width (po): {path}: CSV line {line}: "
            f"expected {expected} fields, got {expected + field_delta}") in capsys.readouterr().err
    assert not out.exists()


@pytest.mark.parametrize(("before_times", "after_times", "side", "ranges"), [
    ((0, 1, 2), (0, 1), "po", "przed [0.0, 2.0] s, po [0.0, 1.0] s"),
    ((1, 2), (0, 1, 2), "przed", "przed [1.0, 2.0] s, po [0.0, 2.0] s"),
    ((0, 1), (1, 2), "przed, po", "przed [0.0, 1.0] s, po [1.0, 2.0] s"),
])
def test_incomplete_time_coverage_blocks_the_entire_batch(
    tmp_path, monkeypatch, capsys, before_times, after_times, side, ranges
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    write_trace(before, "complete", times=(0, 1, 2))
    write_trace(after, "complete", times=(0, 1, 2))
    write_trace(before, "truncated", times=before_times)
    write_trace(after, "truncated", times=after_times)

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [before, after], "complete,truncated", out)

    assert result.value.code == 2
    assert f"truncated ({side}): {ranges}" in capsys.readouterr().err
    assert not list(out.glob("*.png"))


@pytest.mark.parametrize(("side", "times", "current_time"), [
    ("po", (0, 2, 1, 3), "1.0"),
    ("przed", (0, 2, 2, 3), "2.0"),
    ("pojedynczy", (0, 2, 1, 3), "1.0"),
    ("pojedynczy", (0, 2, 2, 3), "2.0"),
])
def test_non_increasing_timestamps_block_the_entire_batch(
    tmp_path, monkeypatch, capsys, side, times, current_time
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    dirs = [before] if side == "pojedynczy" else [before, after]
    invalid_dir = after if side == "po" else before
    for directory in dirs:
        write_trace(directory, "complete", times=(0, 1, 2, 3))
        write_trace(directory, "invalid", times=times if directory == invalid_dir else (0, 1, 2, 3))
    invalid_path = invalid_dir / "invalid.csv"
    lines = invalid_path.read_text().splitlines()
    lines.insert(3, "")
    invalid_path.write_text("\n".join(lines) + "\n")

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, dirs, "complete,invalid", out)

    assert result.value.code == 2
    error = capsys.readouterr().err
    assert f"invalid ({side}): {invalid_path}:" in error
    assert f"CSV line 5 has {current_time} s, previous sample at line 3 has 2.0 s" in error
    assert not list(out.glob("*.png"))


@pytest.mark.parametrize(("before_times", "after_times", "invalid_sides"), [
    ((0,), (0,), ("przed", "po")),
    ((0,), range(1500), ("przed",)),
    (range(1500), (0,), ("po",)),
    ((), (0, 1), ("przed",)),
])
def test_too_few_comparison_samples_block_the_entire_batch(
    tmp_path, monkeypatch, capsys, before_times, after_times, invalid_sides
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    write_trace(before, "short", times=before_times)
    write_trace(after, "short", times=after_times)
    for directory in (before, after):
        write_trace(directory, "complete", times=(0, 1))

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [before, after], "complete,short", out)

    assert result.value.code == 2
    error = capsys.readouterr().err
    for side in invalid_sides:
        directory, times = (before, before_times) if side == "przed" else (after, after_times)
        assert f"short ({side}): {directory / 'short.csv'}: expected at least 2 samples, got {len(times)}" in error
    assert not out.exists()


@pytest.mark.parametrize(("comparison", "before_times", "after_times"), [
    (False, (0,), (0,)),
    (False, (0, 1, 2), (0, 0.5, 1, 1.5, 2)),
    (True, ("0.01", "0.03"), ("0.01", "0.03")),
    (True, (0, 1, 2), (0, 0.5, 1, 1.5, 2)),
])
def test_complete_traces_publish_the_expected_series(tmp_path, monkeypatch, comparison, before_times, after_times):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    write_trace(before, "case", times=before_times)
    write_trace(after, "case", value=1, times=after_times)
    dirs = [before, after] if comparison else [after]
    savefig = plot_input_feel.plt.Figure.savefig
    observed = []

    def inspect_plot(fig, *args, **kwargs):
        ax = fig.axes[0]
        legend = ax.get_legend()
        observed.append(([line.get_ydata()[0] for line in ax.lines],
                         [label.get_text() for label in legend.get_texts()] if legend else []))
        return savefig(fig, *args, **kwargs)

    monkeypatch.setattr(plot_input_feel.plt.Figure, "savefig", inspect_plot)
    options = ("--max-gap-seconds", "0.02") if comparison and len(before_times) == 2 else ()
    run_plot(monkeypatch, dirs, "case", out, *options)

    assert (out / "case.png").is_file()
    assert observed == ([([0, 1], ["przed", "po"])] if comparison else [([1], [])])


def test_gap_equal_to_limit_preserves_the_png(tmp_path, monkeypatch):
    before, after, baseline, checked = (tmp_path / name for name in ("before", "after", "baseline", "checked"))
    write_trace(before, "case", times=("29.93", "29.95", "29.97", "29.99"))
    write_trace(after, "case", value=1, times=("29.93", "29.94", "29.95", "29.97", "29.99"))

    run_plot(monkeypatch, [before, after], "case", baseline)
    run_plot(monkeypatch, [before, after], "case", checked, "--max-gap-seconds", "0.02")

    assert (baseline / "case.png").read_bytes() == (checked / "case.png").read_bytes()


@pytest.mark.parametrize(("side", "gap"), [("przed", "0.04"), ("po", "0.04"), ("po", "0.020000000000001")])
def test_gap_above_limit_blocks_the_entire_batch(tmp_path, monkeypatch, capsys, side, gap):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    invalid_dir = after if side == "po" else before
    full_times = ("0.01", "0.03", "0.05", "0.07")
    gap_times = ("0.01", "0.05", "0.07") if gap == "0.04" else ("0.01", "0.030000000000001", "0.05", "0.07")
    for directory in (before, after):
        write_trace(directory, "complete", times=full_times)
        write_trace(directory, "gap", times=gap_times if directory == invalid_dir else full_times)
    invalid_path = invalid_dir / "gap.csv"
    lines = invalid_path.read_text().splitlines()
    lines.insert(2, "")
    invalid_path.write_text("\n".join(lines) + "\n")

    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [before, after], "complete,gap", out, "--max-gap-seconds", "0.02")

    assert result.value.code == 2
    assert (f"gap ({side}): {invalid_path}: timestamp gap {gap} s exceeds limit 0.02 s: "
            f"CSV line 2 has 0.01 s, CSV line 4 has {gap_times[1]} s") in capsys.readouterr().err
    assert not out.exists()


@pytest.mark.parametrize("limit", ["invalid", "0", "-1", "NaN", "Infinity"])
def test_invalid_gap_limit_is_rejected(tmp_path, monkeypatch, capsys, limit):
    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [tmp_path, tmp_path], "case", tmp_path / "out", f"--max-gap-seconds={limit}")

    assert result.value.code == 2
    assert "--max-gap-seconds: expected a finite positive number of seconds" in capsys.readouterr().err


def test_gap_limit_requires_an_ab_comparison(tmp_path, monkeypatch, capsys):
    with pytest.raises(SystemExit) as result:
        run_plot(monkeypatch, [tmp_path], "case", tmp_path / "out", "--max-gap-seconds", "0.02")

    assert result.value.code == 2
    assert "--max-gap-seconds requires two directories" in capsys.readouterr().err
