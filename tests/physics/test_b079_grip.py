import csv
import json
import subprocess

import pytest

import b079_grip as grip


HEADER = ["t", "x", "y", "z", "v_fwd", "brake_in", "platform",
          "tractor_0_slip", "trailer_0_slip"]


def samples(deceleration=5, peak_slip=0.4, platform="WindowsPlayer"):
    """A straight stop from 20 m/s at constant deceleration."""
    steps = 2000 // deceleration
    return [
        [f"{0.5 + step / 100:.2f}", 0, 0,
         20 * (step / 100) - deceleration * (step / 100) ** 2 / 2,
         (2000 - deceleration * step) / 100, int(step > 0),
         platform, 0.1, -peak_slip if step == 100 else 0.05]
        for step in range(steps + 1)
    ]


def write_csv(path, rows, header=HEADER):
    with path.open("w", newline="", encoding="utf-8") as file:
        csv.writer(file).writerows([header, *rows])


def read_csv(path):
    with path.open(newline="", encoding="utf-8") as file:
        return list(csv.DictReader(file))


def test_compare_player_reports_known_stop_and_signed_differences(tmp_path):
    runner, player = (tmp_path / name for name in ("raw", "player"))
    runner.mkdir()
    player.mkdir()
    for scenario in grip.PLAYER_CASES:
        for driver in grip.DRIVERS:
            write_csv(runner / f"{grip.player_case_id(scenario, driver)}.csv",
                      samples(platform=""))
            player_rows = samples() if driver == "timeline" else samples(4, 0.6)
            write_csv(player / f"{scenario}_{driver}@laden40.csv", player_rows)

    grip.compare_player(runner, player, tmp_path)

    comparisons = read_csv(tmp_path / "win64-vs-runner.csv")
    deltas = read_csv(tmp_path / "win64-pilot-vs-timeline.csv")
    assert len(comparisons) == 32
    assert len(deltas) == 16
    assert len(list(tmp_path.glob("win64-*.png"))) == 8
    timeline = (72, 40, 5, 0.4)
    # At -4 m/s², the first |v| < 0.05 sample is at 4.99 s and 0.04 m/s.
    pilot = (72, 49.9998, 4, 0.6)
    for row in comparisons:
        index = grip.METRICS.index(row["metric"])
        ref = timeline[index]
        actual = (pilot if row["driver"] == "pilot" else timeline)[index]
        assert [float(row[key]) for key in ("runner", "win64", "win64_minus_runner")] == (
            pytest.approx((ref, actual, actual - ref))
        )
    expected_delta = dict(zip(grip.METRICS, (0, 9.9998, -1, 0.2)))
    for row in deltas:
        delta = expected_delta[row["metric"]]
        assert [float(row[key]) for key in ("runner_delta", "win64_delta", "delta_difference")] == (
            pytest.approx((0, delta, delta))
        )


@pytest.mark.parametrize(("damage", "message"), [
    ("no-entry", "sample before braking"),
    ("no-stop", "no stop"),
    ("gap", "0.01 s"),
    ("no-slip", "wheel slip"),
    ("foreign-platform", "WindowsPlayer"),
    ("short-stop-row", "expected .* columns"),
    ("non-finite", "non-finite"),
    ("zero-mfdd-distance", "MFDD distance"),
    ("empty", "missing CSV header"),
])
def test_measure_rejects_bad_recording_with_its_path(tmp_path, damage, message):
    path = tmp_path / "damaged@laden40.csv"
    rows = samples()
    header = HEADER
    if damage == "no-entry":
        rows.pop(0)
    elif damage == "no-stop":
        rows.pop()
    elif damage == "gap":
        rows.pop(100)
    elif damage == "no-slip":
        header = header[:-2]
        rows = [row[:-2] for row in rows]
    elif damage == "foreign-platform":
        rows[-1][6] = "WindowsEditor"
    elif damage == "short-stop-row":
        rows[-1].pop()
    elif damage == "non-finite":
        rows[-1][-1] = "NaN"
    elif damage == "zero-mfdd-distance":
        rows[360][3] = rows[80][3]
    if damage == "empty":
        path.touch()
    else:
        write_csv(path, rows, header)

    with pytest.raises(ValueError, match=message) as error:
        grip.measure(path, "WindowsPlayer")
    assert str(path) in str(error.value)


def test_laden_lab_coast_and_stop_against_dry_asphalt(tmp_path):
    """B-079, ADR 0082. Grass is a proxy for loose island fill on a flat slab."""
    scenarios = tmp_path / "scenarios"
    scenarios.mkdir()
    raw = tmp_path / "raw"
    profiles = {
        "dry_ref": "dry_asphalt",
        "cobbles_lab": "lab_cobbles",
        "gravel_lab": "lab_gravel",
        "grass_lab": "lab_grass",
    }
    grip.build_scenarios(scenarios)
    selected = tmp_path / "selected"
    selected.mkdir()
    for name, surface in profiles.items():
        path = scenarios / f"{name}.json"
        case = json.loads(path.read_text(encoding="utf-8"))
        assert case["ground"] == {"gradePercent": 0, "surface": surface}
        assert case["initial"]["speedKmh"] == 80
        assert case["overrides"]["absEnabled"] is True
        assert "laden40" in case["variants"]
        case["variants"] = ["laden40"]
        (selected / path.name).write_text(json.dumps(case), encoding="utf-8")

    subprocess.run(
        ["dotnet", "run", "-c", "Release", "--project", "tools/physics-runner/Runner",
         "--", "--no-multi", "--scenarios", str(selected), "--out", str(raw)],
        cwd=grip.ROOT, check=True,
    )
    # Relative ordering of current model profiles, no new calibration bands.
    results = {}
    for name in profiles:
        path = raw / f"{name}@laden40.csv"
        rows, _ = grip._read_samples(path, None)
        _, (entry, speed, distance, mfdd, _) = grip.measure(path)
        assert rows[0]["t"] == grip.SAMPLE_INTERVAL_S
        assert entry == 0.5
        with path.open(encoding="utf-8-sig") as file:
            assert all(float(row["throttle_in"]) == 0 for row in csv.DictReader(file)
                       if float(row["t"]) <= entry)
        results[name] = speed, distance, mfdd

    for faster, slower in zip(profiles, list(profiles)[1:]):
        speed, distance, mfdd = results[faster]
        other_speed, other_distance, other_mfdd = results[slower]
        assert speed > other_speed, (faster, slower)
        assert distance < other_distance, (faster, slower)
        assert mfdd > other_mfdd, (faster, slower)


def test_reject_gap_during_coast(tmp_path):
    path = tmp_path / "dry_ref@laden40.csv"
    coast = [[t, 0, 0, z, 20, 0, "WindowsPlayer", 0, 0]
             for t, z in [(0.47, -0.6), (0.49, -0.2)]]
    write_csv(path, coast + samples())
    with pytest.raises(ValueError, match="0.01 s") as error:
        grip.measure(path, "WindowsPlayer")
    assert str(path) in str(error.value)
