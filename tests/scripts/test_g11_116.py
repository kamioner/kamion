"""B-116: run a standalone copy so any attempt to load env.ps1 fails."""

import shutil
import subprocess
from pathlib import Path

import pytest


@pytest.fixture
def invoke(tmp_path):
    script = "gate12-phone.ps1"
    shutil.copyfile(Path(__file__).resolve().parents[2] / "scripts" / script, tmp_path / script)

    def run(*args, command=None):
        cli = ["-Command", command] if command else ["-File", script, *args]
        return subprocess.run(
            ["pwsh", "-NoProfile", "-NonInteractive", *cli],
            cwd=tmp_path, capture_output=True, text=True, encoding="utf-8", timeout=30,
        )

    return run


def test_csv_matches_array(invoke):
    csv = invoke("-PlanOnly", "-Only", "boot_idle,c50_40t")
    array = invoke(command="& ./gate12-phone.ps1 -PlanOnly -Only @('boot_idle','c50_40t')")
    csv.check_returncode()
    array.check_returncode()
    assert csv.stdout == array.stdout
    assert [row.split()[2] for row in csv.stdout.splitlines()] == ["boot_idle", "c50_40t"]


def test_full_plan(invoke):
    result = invoke("-PlanOnly")
    result.check_returncode()
    assert [row.split()[2] for row in result.stdout.splitlines()] == [
        "boot_idle", "park_flat_solo", "c50_solo_1", "c50_solo_2", "c50_solo_3",
        "c25_solo", "c50_empty", "c50_40t", "s080_solo_1", "s080_solo_2",
        "s080_solo_3", "s080_empty", "s080_40t",
    ]


@pytest.mark.parametrize("args", [
    ("-Only", "boot_idle,unknown_run"),
    ("-PlanOnly", "-Only", "boot_idle,unknown_run"),
    ("-PlanOnly", "-S24Only", "-Only", "boot_idle"),
])
def test_invalid_before_environment(invoke, args):
    result = invoke(*args)
    assert result.returncode != 0
    assert "Unknown -Only maneuver" in result.stderr
    assert args[-1].split(",")[-1] in result.stderr
    assert "env.ps1" not in result.stderr


def test_skip_empty_device(invoke):
    result = invoke("-PlanOnly", "-IncludeS24", "-Only", " boot_idle,BOOT_IDLE ")
    result.check_returncode()
    assert result.stdout.splitlines() == ["A16 Low/30 boot_idle 75s"]
