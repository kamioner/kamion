import csv
from decimal import Decimal
from fractions import Fraction
from pathlib import Path
import sys

import pytest

from tools.pcperf import boot_memory


FIXTURES = Path(__file__).parent / "fixtures" / "b226"
EVENTS = FIXTURES / "events.csv"


@pytest.mark.parametrize(
    "fixture,ram,vram,expected",
    [
        ("cache", [800, 912, 916, 914], [300, 380, 382, 381], "WARMUP_PLATEAU"),
        ("wzrost", [800, 912, 1008, 1104], [300, 380, 460, 540], "PERSISTENT_GROWTH"),
    ],
)
def test_identical_peaks_distinguished_by_boot_levels(fixture, ram, vram, expected):
    process = FIXTURES / f"{fixture}.csv"
    levels = boot_memory.analyze(process, EVENTS)
    assert levels == {"private_mb": ram, "gpu_dedicated_mb": vram}
    assert {boot_memory.classify(values) for values in levels.values()} == {expected}
    rows = boot_memory.read_csv(process)
    assert max(float(row["private_mb"]) for row in rows) == 1240
    assert max(float(row["gpu_dedicated_mb"]) for row in rows) == 680


@pytest.mark.parametrize("sample_count", [10, 11])
@pytest.mark.parametrize(
    "levels,expected_deltas,pattern",
    [
        (("800.1", "912.1", "976.1", "1040"), ("112", "64", "63.9"), "INCONCLUSIVE"),
        (("800.1", "912.1", "976.1", "1040.1"), ("112", "64", "64"), "PERSISTENT_GROWTH"),
        (("800.1", "912.1", "976.1", "1040.2"), ("112", "64", "64.1"), "PERSISTENT_GROWTH"),
        (("800.1", "976.1", "1000.1", "1040"), ("176", "24", "39.9"), "WARMUP_PLATEAU"),
        (("800.1", "976.1", "1000.1", "1040.1"), ("176", "24", "40"), "INCONCLUSIVE"),
        (("800.1", "976.1", "1000.1", "1040.2"), ("176", "24", "40.1"), "INCONCLUSIVE"),
        (("976.1", "1040", "1040", "1040"), ("63.9", "0", "0"), "STABLE"),
        (("976.1", "1040.1", "1040.1", "1040.1"), ("64", "0", "0"), "WARMUP_PLATEAU"),
        (("976.1", "1040.2", "1040.2", "1040.2"), ("64.1", "0", "0"), "WARMUP_PLATEAU"),
    ],
)
def test_cli_exact_memory_thresholds(levels, expected_deltas, pattern, sample_count, tmp_path, monkeypatch, capsys):
    process = tmp_path / "process.csv"
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["t_s", *boot_memory.METRICS])
        for start, level in zip((22, 75, 128, 181), levels):
            midpoint = Decimal(level)
            samples = [midpoint - Decimal("0.1")] * 5
            if sample_count == 11:
                samples.append(midpoint)
            samples.extend([midpoint + Decimal("0.1")] * 5)
            writer.writerows((start + index, sample, 300) for index, sample in enumerate(samples))

    assert boot_memory.analyze(process, EVENTS)["private_mb"] == [Fraction(level) for level in levels]
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(EVENTS)])
    assert boot_memory.main() == 0
    _, _, ram, vram = capsys.readouterr().out.splitlines()
    assert ram.split(" | ") == ["private_mb", *levels, *expected_deltas, pattern]
    assert vram == "gpu_dedicated_mb | 300 | 300 | 300 | 300 | 0 | 0 | 0 | STABLE"


def test_blank_gpu_counter_does_not_replace_valid_ram(tmp_path):
    process = tmp_path / "process.csv"
    rows = boot_memory.read_csv(FIXTURES / "cache.csv")
    for row in rows:
        if 181 <= int(row["t_s"]) <= 191:
            row["gpu_dedicated_mb"] = ""
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)
    levels = boot_memory.analyze(process, EVENTS)
    assert boot_memory.classify(levels["private_mb"]) == "WARMUP_PLATEAU"
    assert boot_memory.classify(levels["gpu_dedicated_mb"]) == "INCOMPLETE"


@pytest.mark.parametrize("field", boot_memory.METRICS)
@pytest.mark.parametrize("raw", ["NaN", "n/a", "-1", "Inf"])
def test_cli_preserves_other_boot_medians_for_invalid_counter(field, raw, tmp_path, monkeypatch, capsys):
    process = tmp_path / "process.csv"
    rows = boot_memory.read_csv(FIXTURES / "wzrost.csv")
    sample_index = next(index for index, row in enumerate(rows) if row["t_s"] == "185")
    rows[sample_index][field] = raw
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=[*rows[0], "note"])
        writer.writeheader()
        writer.writerow(dict(rows[0], note="synthetic\ntrace"))
        writer.writerows(rows[1:])
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(EVENTS)])

    assert boot_memory.main() == 2
    output = capsys.readouterr()
    assert f"{process}: wiersz {sample_index + 3}: kolumna {field!r}:" in output.err
    assert repr(raw) in output.err
    _, _, ram, vram = output.out.splitlines()
    for report, metric, levels in [
        (ram, "private_mb", ["800", "912", "1008", "1104"]),
        (vram, "gpu_dedicated_mb", ["300", "380", "460", "540"]),
    ]:
        pattern = "PERSISTENT_GROWTH"
        if metric == field:
            levels[-1] = "-"
            pattern = "INCOMPLETE"
        assert report.split(" | ")[:5] == [metric, *levels]
        assert report.endswith(pattern)


def test_gap_can_invalidate_dense_window(tmp_path):
    process = tmp_path / "process.csv"
    rows = boot_memory.read_csv(FIXTURES / "cache.csv")
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(row for row in rows if int(row["t_s"]) not in (184, 185, 186))
    levels = boot_memory.analyze(process, EVENTS)
    assert all(values[-1] is None for values in levels.values())


@pytest.mark.parametrize("position", ["interior", "start", "end"])
@pytest.mark.parametrize("gap_ms,exit_code", [(2999, 0), (3000, 0), (3001, 2)])
def test_cli_boot_gap_boundary(position, gap_ms, exit_code, tmp_path, monkeypatch, capsys):
    boot = {"interior": "2.010", "start": "9.002", "end": "2.002"}[position]
    events = tmp_path / "events.csv"
    events.write_text(
        "cycle,enter_s,lab_ready_s,return_s,boot_ready_s\n"
        f"0,,,,{boot}\n"
        "1,45,48,50,55\n2,88,93,103,108\n3,141,146,156,161\n",
        encoding="utf-8",
    )
    if position == "end":
        times = [23002, 24002, 25002, 26002, 27002, 28002, 32002 - gap_ms]
    else:
        moving_sample = 29002 + gap_ms
        times = (
            [23002, 24002, 25002, 26002, 27002, 28002, 29002, moving_sample]
            if position == "interior"
            else [moving_sample, 33002, 34002, 35002, 36002, 37002, 38002]
        )
    process = tmp_path / "process.csv"
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["t_s", *boot_memory.METRICS])
        for time_ms in times:
            writer.writerow([f"{time_ms // 1000}.{time_ms % 1000:03d}", 800, 300])
        for start, ram, vram in [(75, 912, 380), (128, 1008, 460), (181, 1104, 540)]:
            writer.writerows((time, ram, vram) for time in range(start, start + 11))
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(events)])

    assert boot_memory.main() == exit_code
    _, _, ram, vram = capsys.readouterr().out.splitlines()
    pattern = "PERSISTENT_GROWTH" if exit_code == 0 else "INCOMPLETE"
    ram_initial, vram_initial = ("800", "300") if exit_code == 0 else ("-", "-")
    assert ram.split(" | ")[:5] == ["private_mb", ram_initial, "912", "1008", "1104"]
    assert vram.split(" | ")[:5] == ["gpu_dedicated_mb", vram_initial, "380", "460", "540"]
    assert ram.endswith(pattern) and vram.endswith(pattern)


def test_window_includes_exact_endpoints_and_excludes_samples_just_outside(tmp_path):
    events = tmp_path / "events.csv"
    events.write_text(EVENTS.read_text().replace("0,,,,2", "0,,,,2.002"), encoding="utf-8")
    process = tmp_path / "process.csv"
    times = [
        "22.001999999999999", "22.002", "23", "25", "27", "29", "31",
        "32.002", "32.002000000000001",
    ]
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["t_s", *boot_memory.METRICS])
        writer.writerow([times[0], "", ""])
        writer.writerows((time, "800", "300") for time in times[1:-1])
        writer.writerow([times[-1], "", ""])

    levels = boot_memory.analyze(process, events)
    assert levels["private_mb"][0] == 800
    assert levels["gpu_dedicated_mb"][0] == 300


@pytest.mark.parametrize("next_time", ["2.0", "1.999"])
def test_cli_rejects_non_increasing_sample_times(next_time, tmp_path, monkeypatch, capsys):
    process = tmp_path / "process.csv"
    process.write_text(
        "t_s,private_mb,gpu_dedicated_mb\n2,800,300\n"
        f"{next_time},800,300\n",
        encoding="utf-8",
    )
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(EVENTS)])
    with pytest.raises(SystemExit) as error:
        boot_memory.main()
    assert error.value.code == 2
    assert "czas próbek procesu musi ściśle rosnąć" in capsys.readouterr().err


def test_return_before_lab_ready_is_invalid(tmp_path):
    events = tmp_path / "events.csv"
    events.write_text(EVENTS.read_text().replace(",40,50,", ",50,40,"), encoding="utf-8")
    with pytest.raises(ValueError, match="błędna kolejność"):
        boot_memory.analyze(FIXTURES / "cache.csv", events)


@pytest.mark.parametrize(
    "case,expected_exit,ram_pattern,vram_pattern",
    [
        ("empty", 2, "INCOMPLETE", "INCOMPLETE"),
        ("no_vram", 2, "WARMUP_PLATEAU", "INCOMPLETE"),
        ("cache", 0, "WARMUP_PLATEAU", "WARMUP_PLATEAU"),
        ("wzrost", 0, "PERSISTENT_GROWTH", "PERSISTENT_GROWTH"),
    ],
)
def test_cli_checks_completeness_and_keeps_table(
    case, expected_exit, ram_pattern, vram_pattern, tmp_path, monkeypatch, capsys
):
    process = FIXTURES / f"{case}.csv"
    if case in ("empty", "no_vram"):
        process = tmp_path / "process.csv"
        rows = boot_memory.read_csv(FIXTURES / "cache.csv")
        with process.open("w", newline="", encoding="utf-8") as stream:
            writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
            writer.writeheader()
            if case == "no_vram":
                writer.writerows(dict(row, gpu_dedicated_mb="") for row in rows)

    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(EVENTS)])
    assert boot_memory.main() == expected_exit
    report = capsys.readouterr().out.splitlines()
    assert "Boot 0 | Boot 1 | Boot 2 | Boot 3" in report[1]
    assert [(row.split(" | ")[0], row.split(" | ")[-1]) for row in report[2:]] == [
        ("private_mb", ram_pattern),
        ("gpu_dedicated_mb", vram_pattern),
    ]


def append_csv_column(source, target, field):
    with source.open(newline="", encoding="utf-8-sig") as original:
        rows = csv.reader(original)
        header = next(rows)
        with target.open("w", newline="", encoding="utf-8-sig") as modified:
            writer = csv.writer(modified)
            writer.writerow([*header, field])
            if field in header:
                index = header.index(field)
                writer.writerows([*row, row[index]] for row in rows)
            else:
                notes = ('synthetic, "quoted"\nsecond line', "")
                writer.writerows([*row, notes[index % len(notes)]] for index, row in enumerate(rows))


@pytest.mark.parametrize(
    "filename,field",
    [
        ("wzrost.csv", "t_s"),
        ("wzrost.csv", "private_mb"),
        ("wzrost.csv", "gpu_dedicated_mb"),
        ("events.csv", "cycle"),
        ("events.csv", "enter_s"),
        ("events.csv", "lab_ready_s"),
        ("events.csv", "return_s"),
        ("events.csv", "boot_ready_s"),
    ],
)
def test_cli_rejects_duplicate_measurement_header(filename, field, tmp_path, monkeypatch, capsys):
    modified = tmp_path / filename
    append_csv_column(FIXTURES / filename, modified, field)
    if filename == "events.csv":
        process, events = FIXTURES / "wzrost.csv", modified
    else:
        process, events = modified, EVENTS
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(events)])

    with pytest.raises(SystemExit) as error:
        boot_memory.main()
    assert error.value.code == 2
    output = capsys.readouterr()
    assert not output.out
    assert str(modified) in output.err
    assert repr(field) in output.err


def test_analyze_accepts_extra_columns_in_both_csvs(tmp_path):
    process = tmp_path / "process.csv"
    events = tmp_path / "events.csv"
    append_csv_column(FIXTURES / "wzrost.csv", process, "source")
    append_csv_column(EVENTS, events, "source")

    assert boot_memory.analyze(process, events) == boot_memory.analyze(FIXTURES / "wzrost.csv", EVENTS)


@pytest.mark.parametrize("filename,source", [("process.csv", "wzrost.csv"), ("events.csv", "events.csv")])
@pytest.mark.parametrize(
    "remove_at,extra",
    [(None, ["380"]), (2, []), (-1, [])],
    ids=["extra-field", "missing-middle", "missing-final"],
)
def test_cli_rejects_wrong_record_width(filename, source, remove_at, extra, tmp_path, monkeypatch, capsys):
    with (FIXTURES / source).open(newline="", encoding="utf-8-sig") as stream:
        rows = list(csv.reader(stream))
    expected = len(rows[0])
    if remove_at is not None:
        del rows[-1][remove_at]
    rows[-1].extend(extra)
    modified = tmp_path / filename
    with modified.open("w", newline="", encoding="utf-8") as stream:
        csv.writer(stream).writerows(rows)
    process, events = (modified, EVENTS) if filename == "process.csv" else (FIXTURES / "wzrost.csv", modified)
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(events)])

    with pytest.raises(SystemExit) as error:
        boot_memory.main()

    assert error.value.code == 2
    output = capsys.readouterr()
    assert not output.out
    assert (
        f"{modified}: wiersz {len(rows)}: oczekiwano {expected} pól, odczytano {len(rows[-1])}"
        in output.err
    )


@pytest.mark.parametrize(
    "filename,source,row_index,original,replacement,reason",
    [
        ("process.csv", "wzrost.csv", 127, ",460,", ',"38"0,', "expected after"),
        ("events.csv", "events.csv", 4, ",161", ',"16"1', "expected after"),
        ("events.csv", "events.csv", 4, ",161", ',"161', "unexpected end of data"),
        ("events.csv", "events.csv", 0, "cycle,", '"cycl"e,', "expected after"),
    ],
)
def test_cli_rejects_malformed_quoting(
    filename, source, row_index, original, replacement, reason, tmp_path, monkeypatch, capsys
):
    rows = (FIXTURES / source).read_text(encoding="utf-8-sig").splitlines()
    assert original in rows[row_index]
    rows[row_index] = rows[row_index].replace(original, replacement, 1)
    modified = tmp_path / filename
    modified.write_text("\n".join(rows), encoding="utf-8")
    process, events = (modified, EVENTS) if filename == "process.csv" else (FIXTURES / "wzrost.csv", modified)
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(events)])

    with pytest.raises(SystemExit) as error:
        boot_memory.main()
    assert error.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert f"{modified}: wiersz {row_index + 1}: błąd składni CSV:" in output.err
    assert reason in output.err


def test_cli_accepts_quoted_vram_plateau(tmp_path, monkeypatch, capsys):
    process = tmp_path / "process.csv"
    original = (FIXTURES / "wzrost.csv").read_text(encoding="utf-8-sig")
    process.write_text(
        original.replace(",1008,460,", ',1008,"380",').replace(",1104,540,", ',1104,"380",'),
        encoding="utf-8",
    )
    monkeypatch.setattr(sys, "argv", ["boot_memory.py", str(process), str(EVENTS)])

    assert boot_memory.main() == 0
    output = capsys.readouterr()
    assert output.err == ""
    assert "private_mb | 800 | 912 | 1008 | 1104 | 112 | 96 | 96 | PERSISTENT_GROWTH" in output.out
    assert "gpu_dedicated_mb | 300 | 380 | 380 | 380 | 80 | 0 | 0 | WARMUP_PLATEAU" in output.out
