import csv
from pathlib import Path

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


def test_gap_can_invalidate_dense_window(tmp_path):
    process = tmp_path / "process.csv"
    rows = boot_memory.read_csv(FIXTURES / "cache.csv")
    with process.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(row for row in rows if int(row["t_s"]) not in (184, 185, 186))
    levels = boot_memory.analyze(process, EVENTS)
    assert all(values[-1] is None for values in levels.values())


def test_return_before_lab_ready_is_invalid(tmp_path):
    events = tmp_path / "events.csv"
    events.write_text(EVENTS.read_text().replace(",40,50,", ",50,40,"), encoding="utf-8")
    with pytest.raises(ValueError, match="błędna kolejność"):
        boot_memory.analyze(FIXTURES / "cache.csv", events)
