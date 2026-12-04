"""Offline tests of the measurement wrapper with local player and parser doubles."""

import hashlib
import json
import shutil
import subprocess
from datetime import datetime, timezone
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
param($Wrapper, $Exe, $Out, [switch]$Interrupt, [switch]$NoPlayerOutput, [switch]$LegacyBytes, [string[]]$Extra = @())
if ($NoPlayerOutput) {
    # Reproduce a Polish console code page even on a UTF-8 test host.
    [Text.Encoding]::RegisterProvider([Text.CodePagesEncodingProvider]::Instance)
    [Console]::OutputEncoding = [Text.Encoding]::GetEncoding(852)
}
function Start-Process($FilePath, $ArgumentList, [switch]$PassThru) {
    Write-Host 'PLAYER_DOUBLE_CALLED'
    if ($LegacyBytes) {
        # A child process can bypass PowerShell's console encoding.
        foreach ($stream in [Console]::OpenStandardOutput(), [Console]::OpenStandardError()) {
            $stream.WriteByte(0xbd)
            $stream.WriteByte(0x0a)
            $stream.Flush()
        }
    }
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

    def run(out, *, interrupt=False, no_player_output=False, legacy_bytes=False, extra=None):
        argv = [PWSH, "-NoProfile", "-File", str(driver),
                str(REPO / "scripts/pc-metrics.ps1"), str(exe), str(out)]
        if interrupt:
            argv.append("-Interrupt")
        if no_player_output:
            argv.append("-NoPlayerOutput")
        if legacy_bytes:
            argv.append("-LegacyBytes")
        if extra:
            argv.extend(["-Extra", extra])
        return subprocess.run(argv, capture_output=True, encoding="utf-8", errors="replace", timeout=30)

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
    launch = datetime.fromisoformat(meta["playerLaunchUtc"])
    exit_observed = datetime.fromisoformat(meta["playerExitObservedUtc"])
    assert launch.tzinfo == exit_observed.tzinfo == timezone.utc
    assert launch <= exit_observed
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


@pytest.mark.parametrize("legacy_bytes", [False, True], ids=["polish-console", "mixed-child-output"])
def test_missing_player_output_cannot_match_neighboring_run(measure, tmp_path, legacy_bytes):
    run, _ = measure
    old = tmp_path / "Żółty pomiar a"
    old.mkdir()
    (old / "run.json").write_bytes(b"prior session\r\n")
    before = snapshot(old)
    out = tmp_path / "Żółty pomiar [ab]"
    result = run(out, no_player_output=True, legacy_bytes=legacy_bytes)
    assert result.returncode == 2, result.stderr
    assert str(out) in result.stdout
    assert "PLAYER_DOUBLE_CALLED" in result.stdout
    assert "missing run.json" in result.stdout
    assert "PARSER_DOUBLE_CALLED" not in result.stdout
    if legacy_bytes:
        assert "\ufffd" in result.stdout.splitlines()
        assert "\ufffd" in result.stderr.splitlines()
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
