import hashlib
import json
import shutil
import subprocess
from pathlib import Path

import pytest

SWEEP = Path(__file__).resolve().parents[1] / "sweep" / "run.ps1"
PWSH = shutil.which("pwsh")
pytestmark = pytest.mark.skipif(not PWSH, reason="PowerShell 7 required")


@pytest.mark.parametrize("valid_variant", ["valid", "truncated_frames", "empty_frames", "legacy"])
def test_sweep_resume_plan_checks_report_build_and_launch(tmp_path, valid_variant):
    exe = tmp_path / "synthetic-player.exe"
    exe.write_bytes(b"offline sweep resume")
    points = {
        "c-300": ("bialystok-industrial-c", 300, valid_variant),
        "c-1500": ("bialystok-industrial-c", 1500, "missing_report"),
        "dojlidy-400": ("bialystok-dojlidy", 400, "invalid"),
        "maczka-400": ("bialystok-maczka", 400, "wrong_duration"),
        "kleeberga-400": ("bialystok-kleeberga", 400, "wrong_build"),
        "knyszynska-400": ("bialystok-knyszynska", 400, "failed_player"),
        "knyszyn-300": ("knyszyn", 300, "incomplete"),
        "tykocin-300": ("dw671-tykocin-01", 300, "corrupt"),
        "monki-300": ("dk65-monki-01", 300, "over_budget"),
        "dk65-03-500": ("dk65-03", 500, "wrong_class"),
        "knyszyn-w-500": ("knyszyn-w", 500, "missing_frames"),
    }

    for point, (scene, route_s, variant) in points.items():
        run = tmp_path / "runs" / f"{point}__min-Low-30"
        run.mkdir(parents=True)
        (run / "run.json").write_text("{}", encoding="utf-8")
        for filename in ("frames.csv", "memory.csv"):
            (run / filename).write_text("header\nsample1\nsample2\n", encoding="utf-8")
        if variant == "missing_report":
            continue
        meta = {
            "exeSha256": "wrong" if variant == "wrong_build" else hashlib.sha256(exe.read_bytes()).hexdigest(),
            "playerExitCode": 3 if variant == "failed_player" else 0,
            "playerTimedOut": False,
            "class": "zalecany" if variant == "wrong_class" else "min",
            "arguments": [
                "-metrics", str(run), "-metricsSeconds", "20" if variant == "wrong_duration" else "40",
                "-metricsWarmup", "8", "-metricsTimeout", "300", "-logFile", str(run / "Player.log"),
                "-screen-width", "1920", "-screen-height", "1080", "-screen-fullscreen", "1",
                "-window-mode", "borderless", "-metricsLabel", f"pcbudget-{point}-min-Low-30",
                "-tier", "Low", "-fps", "30", "-scene", scene,
                "-route_s", str(route_s), "-metricsMaxFps", "1000",
            ],
        }
        report = {
            "format": "kamion/pc-report/1",
            "verdict": {"invalid": "INVALID", "incomplete": "INCOMPLETE", "over_budget": "FAIL"}.get(variant, "PASS"),
            "player_process": {"exit_code": 0, "timed_out": False},
            "class": {"name": "min"},
        }
        (run / "pc-metrics-meta.json").write_text(json.dumps(meta), encoding="utf-8")
        if variant != "legacy":
            report["inputs_sha256"] = {
                name: hashlib.sha256((run / name).read_bytes()).hexdigest() if (run / name).exists() else None
                for name in ("run.json", "frames.csv", "memory.csv", "process.csv", "pc-metrics-meta.json", "Player.log")
            }
        (run / "pc-report.json").write_text("{" if variant == "corrupt" else json.dumps(report), encoding="utf-8")
        frames = run / "frames.csv"
        if variant == "missing_frames":
            frames.unlink()
        elif variant == "empty_frames":
            frames.write_bytes(b"")
        elif variant == "truncated_frames":
            frames.write_text("header\nsample1\n", encoding="utf-8")

    result = subprocess.run(
        [PWSH, "-NoProfile", "-File", str(SWEEP), "-DryRun", "-Exe", str(exe), "-OutDir", str(tmp_path)],
        capture_output=True, encoding="utf-8", timeout=30,
    )
    assert result.returncode == 0, result.stderr
    expected = [
        f"{'reuse' if variant in ('valid', 'over_budget') else 'archive and retry'} {point} min-Low-30"
        for point, (_, _, variant) in points.items()
    ]
    assert result.stdout.splitlines()[:len(points)] == expected
    assert len(list((tmp_path / "runs").iterdir())) == len(points)
    assert not (tmp_path / "previous-attempts").exists()
    assert not (tmp_path / "run.status").exists()

    driver = tmp_path / "run-offline.ps1"
    driver.write_text(r"""
param($Sweep, $Exe, $OutDir)
function Get-CimInstance { }
function Get-Process { }
function Start-Sleep { }
function pwsh {
    $target = $args[[Array]::IndexOf($args, '-OutDir') + 1]
    if (Test-Path -LiteralPath $target) { throw "measurement target occupied: $target" }
    [IO.Directory]::CreateDirectory($target) | Out-Null
    Set-Content -LiteralPath (Join-Path $target 'run.json') -Value 'offline wrapper called'
    $global:LASTEXITCODE = 0
}
& $Sweep -Exe $Exe -OutDir $OutDir
""", encoding="utf-8")
    result = subprocess.run(
        [PWSH, "-NoProfile", "-File", str(driver), str(SWEEP), str(exe), str(tmp_path)],
        capture_output=True, encoding="utf-8", timeout=30,
    )
    assert result.returncode == 0 and not result.stderr, result.stderr
    archived = list((tmp_path / "previous-attempts").iterdir())
    assert len(archived) == (9 if valid_variant == "valid" else 10)
    for point, (_, _, variant) in points.items():
        name = f"{point}__min-Low-30"
        active = tmp_path / "runs" / name / "run.json"
        previous = [folder for folder in archived if folder.name.startswith(f"{name}-")]
        if variant in ("valid", "over_budget"):
            assert active.read_text(encoding="utf-8") == "{}"
            assert not previous
        else:
            assert active.read_text(encoding="utf-8").strip() == "offline wrapper called"
            assert len(previous) == 1
            assert (previous[0] / "run.json").read_text(encoding="utf-8") == "{}"
