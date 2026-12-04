"""Exercise the shipped PowerShell collector on two builds and an isolated LocalLow."""

import os
import shutil
import subprocess
from pathlib import Path
from zipfile import ZipFile

import pytest

from test_postbuild_windows import SHA, make_build, pb


COLLECTOR = Path(__file__).resolve().parents[2] / "scripts" / "collect-logs.ps1"
SHELLS = [shell for name in ("powershell", "pwsh") if (shell := shutil.which(name))]


def build_pair(root):
    a = make_build(root / "a")
    b = make_build(root / "b", {"Kamion_Data/level0": b"different contents"})
    id_a = pb.build_id(pb.data_manifest(a), SHA)
    id_b = pb.build_id(pb.data_manifest(b), f"{SHA}-dirty")
    for build, identity in ((a, id_a), (b, id_b)):
        pb.write_build_id(build, pb.data_manifest(build), identity["gitSha"])
    return a, b, boot_line(id_a), boot_line(id_b)


def boot_line(identity):
    return (f"[BOOT] Kamion 0.1.0 ({identity['gitSha']}) content={identity['contentHash']}"
            " unity=6000.3.28f1 platform=Windows\n")


def collect(root, shell, build, current, previous, collector=COLLECTOR):
    env = dict(os.environ, USERNAME="fixture-user", COMPUTERNAME="fixture-pc")
    # Each engine initializes its own module path (the caller may be another PowerShell version).
    env.pop("PSMODULEPATH", None)
    env.pop("PSModulePath", None)
    for name in ("USERPROFILE", "TEMP", "LOCALAPPDATA"):
        folder = root / name
        folder.mkdir(parents=True)
        env[name] = str(folder)
    low = Path(env["USERPROFILE"]) / "AppData" / "LocalLow" / "woogitsugames" / "Kamion"
    (low / "diag").mkdir(parents=True)
    (low / "diag" / "summary.json").write_text("{}", encoding="utf-8")
    for name, log in (("Player.log", current), ("Player-prev.log", previous)):
        if log is not None:
            (low / name).write_bytes(log.encode("utf-8"))
    out = root / "out"
    out.mkdir()
    script = build / "collect-logs.ps1"
    shutil.copyfile(collector, script)
    result = subprocess.run(
        [shell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script),
         "-OutDir", str(out), "-NoCrashes"],
        env=env, cwd=root, capture_output=True, timeout=60,
    )
    assert result.returncode == 0, (result.stdout, result.stderr)
    [bundle] = out.glob("*.zip")
    with ZipFile(bundle) as archive:
        for name, log in (("Player.log", current), ("Player-prev.log", previous)):
            path = f"logs/{name}"
            if log is None:
                assert path not in archive.namelist()
            else:
                assert archive.read(path).decode("utf-8") == log
        return archive.read("system.txt").decode("utf-8-sig")


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("case", ["same", "mixed", "unknown", "conflict", "invalid-package"])
def test_log_bundle_build_identity(tmp_path, shell, case):
    build_a, build_b, boot_a, boot_b = build_pair(tmp_path)
    content_a = boot_a.split("content=")[1].split()[0]
    content_b = boot_b.split("content=")[1].split()[0]
    assert content_a != content_b
    identity_a = f"git {SHA} content {content_a}"
    identity_b = f"git {SHA} content {content_b}"
    if case == "invalid-package":
        (build_b / pb.BUILD_ID).write_text('{"schema":"kamion/build-id/1"}', encoding="utf-8")
    build, current, previous, package, expected_current, expected_previous = {
        "same": (build_a, boot_a, boot_a, identity_a,
                 f"{identity_a} (matches collector)", f"{identity_a} (matches collector)"),
        "mixed": (build_b, boot_a, boot_b.replace(content_b, content_b.upper()), identity_b,
                  f"{identity_a} (differs from collector)", f"{identity_b} (matches collector)"),
        "unknown": (build_b, "crash before bootstrap\n", boot_b.replace(content_b, "none"), identity_b,
                    "unknown (no [BOOT] identity)", "unknown (incomplete or invalid [BOOT] identity)"),
        "conflict": (build_b, boot_a + boot_b, None, identity_b,
                     "unknown (conflicting [BOOT] identities)", "missing"),
        "invalid-package": (build_b, boot_b, None, "unknown (build-id.json unreadable or invalid)",
                            f"{identity_b} (collector build unknown)", "missing"),
    }[case]
    report = collect(tmp_path / "session", shell, build, current, previous)
    assert [line for line in report.splitlines() if line.startswith(("COLLECTOR_BUILD", "FILE_BUILD"))] == [
        f"COLLECTOR_BUILD {package}",
        f"FILE_BUILD logs/Player.log : {expected_current}",
        f"FILE_BUILD logs/Player-prev.log : {expected_previous}",
        "FILE_BUILD logs/diag/summary.json : unknown (no verified link to a Player log)",
    ]


POWERSHELL = shutil.which("powershell.exe") if os.name == "nt" else None
needs_windows_powershell = pytest.mark.skipif(POWERSHELL is None, reason="requires Windows PowerShell")


def collect_crashes(root: Path, case: str, *, no_crashes: bool, script: Path = COLLECTOR):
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


@needs_windows_powershell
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
    files = collect_crashes(tmp_path, case, no_crashes=True)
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


@needs_windows_powershell
def test_no_crashes_preserves_regular_text_logs_and_telemetry(tmp_path):
    files = collect_crashes(tmp_path, "regular-logs", no_crashes=True)
    assert set(files) == {"system.txt", "logs/Player.log", "logs/Player-prev.log",
                          "logs/diag/summary.json", "logs/diag/frametimes.csv"}
    assert files["logs/Player.log"] == b"<user>"
    assert files["logs/Player-prev.log"] == b"<pc>"


@needs_windows_powershell
def test_default_collector_still_keeps_unfiltered_unity_reports_and_wer_dump(tmp_path):
    files = collect_crashes(tmp_path, "text-and-dumps", no_crashes=False)
    assert set(files) == {"system.txt", "crashes/Crash_fixture/Player.log", "crashes/Crash_fixture/crash.dmp",
                          "crashes/Crash_fixture/details/error.txt", "crashes/Crash_fixture/details/extra.bin",
                          "crashdumps/Kamion.exe.123.dmp"}
    assert files["crashdumps/Kamion.exe.123.dmp"] == b"MDMP\x00"
