"""Offline tests of the measurement wrapper with local player and parser doubles."""

import hashlib
import json
import shutil
import subprocess
from pathlib import Path

import pytest


REPO = Path(__file__).resolve().parents[2]
PWSH = shutil.which("pwsh")
pytestmark = pytest.mark.skipif(not PWSH, reason="PowerShell 7 required")


@pytest.fixture
def measure(tmp_path):
    exe = tmp_path / "offline-player-b285.exe"
    exe.write_bytes(b"synthetic executable identity")
    driver = tmp_path / "measure-double.ps1"
    driver.write_text(r"""
param($Wrapper, $Exe, $Out, [switch]$Interrupt, [switch]$NoPlayerOutput, [string[]]$Extra = @())
function Start-Process($FilePath, $ArgumentList, [switch]$PassThru) {
    Write-Host 'PLAYER_DOUBLE_CALLED'
    if ($Interrupt) { throw 'PLAYER_DOUBLE_INTERRUPTED_BEFORE_OUTPUT' }
    if ($ArgumentList -notmatch '^-metrics "([^"]+)" ') { throw "unexpected player arguments" }
    $target = $Matches[1]
    if (-not $NoPlayerOutput) {
        Set-Content -LiteralPath (Join-Path $target 'run.json') -Value '{"source":"player double"}'
        Set-Content -LiteralPath (Join-Path $target 'frames.csv') -Value 'frame'
        Set-Content -LiteralPath (Join-Path $target 'memory.csv') -Value 'memory'
    }
    $process = [pscustomobject]@{HasExited = $true; ExitCode = 0}
    $process | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value {}
    $process
}
function uv {
    Write-Host 'PARSER_DOUBLE_CALLED'
    Set-Content -LiteralPath (Join-Path $args[-1] 'pc-report.json') -Value '{"source":"parser double"}'
    & cmd /c exit 0
}
& $Wrapper -Exe $Exe -OutDir $Out -NoNvidiaSmi -NoSysload -Extra $Extra
exit $LASTEXITCODE
""", encoding="utf-8")

    def run(out, *, interrupt=False, no_player_output=False, extra=None):
        argv = [PWSH, "-NoProfile", "-File", str(driver),
                str(REPO / "scripts/pc-metrics.ps1"), str(exe), str(out)]
        if interrupt:
            argv.append("-Interrupt")
        if no_player_output:
            argv.append("-NoPlayerOutput")
        if extra:
            argv.extend(["-Extra", extra])
        return subprocess.run(argv, capture_output=True, text=True, encoding="utf-8", timeout=30)

    return run, exe


def snapshot(directory):
    return {entry.name: entry.read_bytes() for entry in directory.iterdir()}


def assert_rejected(result):
    assert result.returncode != 0, result.stdout
    assert "use a fresh -OutDir" in result.stderr, result.stderr
    assert "PLAYER_DOUBLE_CALLED" not in result.stdout
    assert "PARSER_DOUBLE_CALLED" not in result.stdout


@pytest.mark.parametrize("precreated", [False, True])
def test_fresh_run_and_reuse(measure, tmp_path, precreated):
    run, exe = measure
    out = tmp_path / "one measurement"
    if precreated:
        out.mkdir()
    result = run(out, extra="metricsMaxFps=120")
    assert result.returncode == 0, result.stderr
    assert "PARSER_DOUBLE_CALLED" in result.stdout
    assert json.loads((out / "run.json").read_bytes())["source"] == "player double"
    meta = json.loads((out / "pc-metrics-meta.json").read_bytes())
    assert meta["arguments"][:2] == ["-metrics", str(out)]
    assert meta["exeSha256"] == hashlib.sha256(exe.read_bytes()).hexdigest()
    before = snapshot(out)
    reused = run(out)
    assert snapshot(out) == before
    assert_rejected(reused)


@pytest.mark.parametrize("filename", ["run.json", "Player.log", "pc-metrics.stdout.txt"])
def test_existing_partial_run_is_untouched(measure, tmp_path, filename):
    run, _ = measure
    out = tmp_path / "previous measurement"
    out.mkdir()
    (out / filename).write_bytes(b"prior session\r\n")
    before = snapshot(out)
    result = run(out, no_player_output=True)
    assert snapshot(out) == before
    assert_rejected(result)


def test_interrupted_start_consumes_directory(measure, tmp_path):
    run, _ = measure
    out = tmp_path / "interrupted measurement"
    interrupted = run(out, interrupt=True)
    assert interrupted.returncode != 0
    assert "PLAYER_DOUBLE_INTERRUPTED_BEFORE_OUTPUT" in interrupted.stderr
    assert "PARSER_DOUBLE_CALLED" not in interrupted.stdout
    assert snapshot(out) == {".pc-metrics-run": b""}
    assert_rejected(run(out))
    assert snapshot(out) == {".pc-metrics-run": b""}


def test_missing_player_output_cannot_match_neighboring_run(measure, tmp_path):
    run, _ = measure
    old = tmp_path / "measurement a"
    old.mkdir()
    (old / "run.json").write_bytes(b"prior session\r\n")
    before = snapshot(old)
    out = tmp_path / "measurement [ab]"
    result = run(out, no_player_output=True)
    assert result.returncode == 2, result.stderr
    assert "PLAYER_DOUBLE_CALLED" in result.stdout
    assert "PARSER_DOUBLE_CALLED" not in result.stdout
    assert (out / "process.csv").is_file()
    assert snapshot(old) == before


@pytest.mark.parametrize("flag", ["METRICS", "logFile"])
def test_extra_cannot_redirect_output(measure, tmp_path, flag):
    run, _ = measure
    out = tmp_path / "measurement with redirect"
    result = run(out, extra=f"{flag}=elsewhere")
    assert result.returncode != 0
    assert "use -OutDir" in result.stderr
    assert "PLAYER_DOUBLE_CALLED" not in result.stdout
    assert not out.exists()
