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


def run_plot(monkeypatch, dirs, cases, out):
    monkeypatch.setattr(sys, "argv", ["plot_input_feel.py", *map(str, dirs),
                                     "--cases", cases, "--out", str(out)])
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
        write_trace(directory, "complete")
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


@pytest.mark.parametrize("comparison", [False, True])
@pytest.mark.parametrize(("before_times", "after_times"), [
    ((0, 1, 2), (0, 0.5, 1, 1.5, 2)),
    ((0,), (0,)),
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
    run_plot(monkeypatch, dirs, "case", out)

    assert (out / "case.png").is_file()
    assert observed == ([([0, 1], ["przed", "po"])] if comparison else [([1], [])])
