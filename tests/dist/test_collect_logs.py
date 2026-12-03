"""Exercise the packaged collector in Windows PowerShell, without starting the game."""
import os
from pathlib import Path
import shutil
import subprocess
from zipfile import ZipFile

import pytest


COLLECTOR = Path(__file__).resolve().parents[2] / "scripts" / "collect-logs.ps1"
POWERSHELL = shutil.which("powershell.exe") if os.name == "nt" else None
pytestmark = pytest.mark.skipif(POWERSHELL is None, reason="requires Windows PowerShell")


def collect(root: Path, case: str, *, no_crashes: bool, script: Path = COLLECTOR):
    profile, temp, local, output = (root / name for name in ("profile", "temp", "local", "zip"))
    log_dir = profile / "AppData" / "LocalLow" / "FixtureStudio" / "Kamion"
    crash = temp / "FixtureStudio" / "Kamion" / "Crashes" / "Crash_fixture"
    wer = local / "CrashDumps"
    for folder in (log_dir, temp, local, output):
        folder.mkdir(parents=True)

    def write(path: Path, content: bytes):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)

    if case in {"text-and-dumps", "dumps-only"}:
        write(crash / "crash.dmp", b"MDMP\x00")
        write(wer / "Kamion.exe.123.dmp", b"MDMP\x00")
    if case == "text-and-dumps":
        write(crash / "Player.log", b"Crash at startup for FixtureUser on FixturePC")
        write(crash / "details" / "error.txt", b"Error for FixtureUser")
        write(crash / "details" / "extra.bin", b"\x00\x01")
    if case == "regular-logs":
        write(log_dir / "Player.log", b"FixtureUser")
        write(log_dir / "Player-prev.log", b"FixturePC")
        write(log_dir / "diag" / "summary.json", b"{}")
        write(log_dir / "diag" / "frametimes.csv", b"frame")
        write(log_dir / "diag" / "unexpected.bin", b"\x00\x01")
    if case == "wer-only":
        write(wer / "Kamion.exe.123.dmp", b"MDMP\x00")

    command = [POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script),
               "-Company", "FixtureStudio", "-OutDir", str(output)]
    if no_crashes:
        command.append("-NoCrashes")
    result = subprocess.run(
        command, cwd=root,
        env={**os.environ, "USERPROFILE": str(profile), "TEMP": str(temp), "TMP": str(temp),
             "LOCALAPPDATA": str(local), "USERNAME": "FixtureUser", "COMPUTERNAME": "FixturePC"},
        capture_output=True, timeout=60,
    )
    assert result.returncode == 0, (result.stdout, result.stderr)
    archive_path, = output.glob("kamion-logi-*.zip")
    with ZipFile(archive_path) as archive:
        return {entry.filename.replace("\\", "/"): archive.read(entry)
                for entry in archive.infolist() if not entry.is_dir()}


@pytest.mark.parametrize(
    ("case", "reports", "report_status", "wer_status"),
    [
        ("text-and-dumps", {"crashes/Crash_fixture/Player.log",
                            "crashes/Crash_fixture/details/error.txt"}, "text report collected", "dump omitted"),
        ("dumps-only", set(), "no text report", "dump omitted"),
        ("wer-only", set(), "missing ", "dump omitted"),
        ("empty", set(), "missing ", "missing "),
    ],
)
def test_no_crashes_keeps_text_and_explains_missing_material(tmp_path, case, reports, report_status, wer_status):
    files = collect(tmp_path, case, no_crashes=True)
    assert set(files) == {"system.txt", *reports}
    system = files["system.txt"].decode("utf-8-sig")
    assert any(report_status in line and ("Crash_fixture" in line or "Crashes" in line)
               for line in system.splitlines())
    assert any(wer_status in line and ("Kamion.exe.123.dmp" in line or "CrashDumps" in line)
               for line in system.splitlines())
    assert any("missing " in line and line.endswith("Player.log") for line in system.splitlines())
    if reports:
        assert files["crashes/Crash_fixture/Player.log"] == b"Crash at startup for <user> on <pc>"
        assert files["crashes/Crash_fixture/details/error.txt"] == b"Error for <user>"


def test_no_crashes_preserves_regular_text_logs_and_telemetry(tmp_path):
    files = collect(tmp_path, "regular-logs", no_crashes=True)
    assert set(files) == {"system.txt", "logs/Player.log", "logs/Player-prev.log",
                          "logs/diag/summary.json", "logs/diag/frametimes.csv"}
    assert files["logs/Player.log"] == b"<user>"
    assert files["logs/Player-prev.log"] == b"<pc>"


def test_default_collector_still_keeps_unfiltered_unity_reports_and_wer_dump(tmp_path):
    files = collect(tmp_path, "text-and-dumps", no_crashes=False)
    assert set(files) == {"system.txt", "crashes/Crash_fixture/Player.log", "crashes/Crash_fixture/crash.dmp",
                          "crashes/Crash_fixture/details/error.txt", "crashes/Crash_fixture/details/extra.bin",
                          "crashdumps/Kamion.exe.123.dmp"}
    assert files["crashdumps/Kamion.exe.123.dmp"] == b"MDMP\x00"
