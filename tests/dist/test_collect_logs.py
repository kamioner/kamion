"""Exercise the shipped PowerShell collector on two builds and an isolated LocalLow."""

import json
import os
import shutil
import subprocess
from pathlib import Path
from zipfile import ZipFile

import pytest

from test_postbuild_windows import SHA, make_build, pb


COLLECTOR = Path(__file__).resolve().parents[2] / "scripts" / "collect-logs.ps1"
SHELLS = [shell for name in ("powershell", "pwsh") if (shell := shutil.which(name))]

FAULT_WRAPPER = r"""
param([string]$Collector, [string]$OutDir, [string]$Fault)

function Copy-Item {
    param([string]$LiteralPath, [string]$Destination, [switch]$Recurse, [switch]$Force)
    if ($Fault -eq 'copy' -and [IO.Path]::GetFileName($LiteralPath) -eq 'Player-prev.log') {
        if (-not (Test-Path -LiteralPath (Join-Path (Split-Path $Destination) 'Player.log'))) {
            throw 'Test setup failed: Player.log has not been copied'
        }
        throw 'fixture-copy-failure'
    }
    Microsoft.PowerShell.Management\Copy-Item @PSBoundParameters
}

function New-Object {
    param([string]$TypeName, [object[]]$ArgumentList)
    if ($Fault -eq 'anonymize' -and $TypeName -eq 'Text.UTF8Encoding') {
        throw 'fixture-anonymize-failure'
    }
    Microsoft.PowerShell.Utility\New-Object @PSBoundParameters
}

& $Collector -OutDir $OutDir -NoCrashes
exit $LASTEXITCODE
"""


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


def run_collector(root, shell, build, current, previous, fault=None, *,
                  username="fixture-user", computername="fixture-pc", diagnostics=None,
                  crashes=None, no_crashes=True, log_file=None):
    env = dict(os.environ, USERNAME=username, COMPUTERNAME=computername)
    # Each engine initializes its own module path (the caller may be another PowerShell version).
    env.pop("PSMODULEPATH", None)
    env.pop("PSModulePath", None)
    for name in ("USERPROFILE", "TEMP", "LOCALAPPDATA"):
        folder = root / name
        folder.mkdir(parents=True)
        env[name] = str(folder)
    low = Path(env["USERPROFILE"]) / "AppData" / "LocalLow" / "woogitsugames" / "Kamion"
    (low / "diag").mkdir(parents=True)
    for name, content in (diagnostics or {"summary.json": "{}"}).items():
        (low / "diag" / name).write_bytes(content.encode("utf-8"))
    for name, log in (("Player.log", current), ("Player-prev.log", previous)):
        if log is not None:
            (low / name).write_bytes(log.encode("utf-8"))
    for relative, data in (crashes or {}).items():
        path = root / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    out = root / "out"
    out.mkdir()
    script = build / "collect-logs.ps1"
    shutil.copyfile(COLLECTOR, script)
    args = ["-File", str(script), "-OutDir", str(out)]
    if no_crashes:
        args.append("-NoCrashes")
    if log_file is not None:
        args.extend(["-LogFile", str(log_file)])
    if fault:
        wrapper = root / "inject-fault.ps1"
        wrapper.write_text(FAULT_WRAPPER, encoding="ascii")
        args = ["-File", str(wrapper), "-Collector", str(script), "-OutDir", str(out), "-Fault", fault]
    result = subprocess.run(
        [shell, "-NoProfile", "-ExecutionPolicy", "Bypass", *args],
        env=env, cwd=root, capture_output=True, timeout=60,
    )
    return result


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("marker", ["A", "B", "missing"])
def test_launcher_log(tmp_path, shell, marker):
    build, _, boot, _ = build_pair(tmp_path)
    for session in ("A", "B"):
        path = tmp_path / f"private session [{session}].txt"
        path.write_bytes(f"{boot}{session} fixture-user FIXTURE-PC\n".encode())
    selected = tmp_path / f"private session [{marker}].txt"
    root = tmp_path / "session"
    result = run_collector(root, shell, build, boot + "old\n", None, log_file=selected)
    assert result.returncode == 0, (result.stdout, result.stderr)
    [bundle] = (root / "out").glob("*.zip")
    with ZipFile(bundle) as archive:
        report = archive.read("system.txt").decode("utf-8-sig")
        assert "private session" not in report
        assert archive.read("logs/Player.log") == (boot + "old\n").encode()
        name = "logs/Launcher.log"
        if marker == "missing":
            assert name not in archive.namelist()
            assert "Brak logu sesji (-logFile)" in report
            assert b"Brak logu sesji (-logFile)" in result.stdout
        else:
            assert archive.read(name) == f"{boot}{marker} <user> <pc>\n".encode()
            assert "logs/Launcher.log (-logFile)" in report
            assert f"FILE_BUILD {name} : git {SHA} content " in report


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("no_crashes", [True, False])
@pytest.mark.parametrize("case", ["text-dump", "dump", "empty"])
def test_missing_session(tmp_path, shell, no_crashes, case):
    build = make_build(tmp_path / "private-build")
    root = tmp_path / "private-session"
    unity = "TEMP/woogitsugames/Kamion/Crashes/Crash_private"
    crashes = {}
    expected = {"system.txt", "logs/diag/summary.json"}
    if case != "empty":
        crashes[f"{unity}/crash.dmp"] = b"fixture-user"
        crashes["LOCALAPPDATA/CrashDumps/Kamion.exe.1.dmp"] = b"wer"
        if case == "text-dump":
            crashes[f"{unity}/error.log"] = b"fixture-user"
        if not no_crashes:
            expected.update({"crashes/Crash_private/crash.dmp", "crashdumps/Kamion.exe.1.dmp"})
            if case == "text-dump":
                expected.add("crashes/Crash_private/error.log")
    result = run_collector(root, shell, build, None, None, crashes=crashes, no_crashes=no_crashes)
    assert result.returncode == 0, (result.stdout, result.stderr)
    [bundle] = (root / "out").glob("*.zip")
    with ZipFile(bundle) as archive:
        assert {f.filename for f in archive.infolist() if not f.is_dir()} == expected
        report = archive.read("system.txt").decode("utf-8-sig")
        if no_crashes:
            for private in (str(tmp_path), "private-build", "private-session", "Crash_private", "fixture-user"):
                assert private not in report
        elif case == "text-dump":
            assert archive.read("crashes/Crash_private/error.log") == b"<user>"
            assert archive.read("crashes/Crash_private/crash.dmp") == b"fixture-user"
    for output in (result.stdout.decode("ascii", errors="replace"), report):
        assert "Brak Player.log" in output and "danych z sesji" in output
        assert ("tekst raportu Unity" in output) == no_crashes
        assert ("Zbierz-logi.cmd bez -NoCrashes" in output) == no_crashes
        if no_crashes:
            assert "nieanonimizowane zrzuty" in output


def collect(root, shell, build, current, previous):
    result = run_collector(root, shell, build, current, previous)
    assert result.returncode == 0, (result.stdout, result.stderr)
    [bundle] = (root / "out").glob("*.zip")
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


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("fault", ["copy", "anonymize", None], ids=["copy", "anonymize", "success"])
def test_log_bundle_staging(tmp_path, shell, fault):
    build = tmp_path / "build"
    build.mkdir()
    root = tmp_path / "session"
    log = "fixture-user on FIXTURE-PC\n"
    result = run_collector(root, shell, build, log, log, fault=fault)
    stages = list((root / "TEMP").glob("kamion-logs-*"))
    bundles = list((root / "out").glob("*.zip"))
    if fault:
        message = f"fixture-{fault}-failure".encode("ascii")
        assert message in result.stdout + result.stderr, (result.stdout, result.stderr)
        assert (result.returncode, len(stages), len(bundles)) == (1, 0, 0)
        assert b"Nie uda" in result.stdout and message in result.stdout
    else:
        assert (result.returncode, len(stages), len(bundles)) == (0, 0, 1)
        with ZipFile(bundles[0]) as archive:
            assert archive.testzip() is None
            assert "system.txt" in archive.namelist()
            for name in ("Player.log", "Player-prev.log"):
                assert archive.read(f"logs/{name}") == b"<user> on <pc>\n"


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("username,computername", [
    ("fixture-user", "fixture-pc"),
    ("12345", "fixture-pc"),
    ("abc12345def0", "frames"),
])
def test_log_bundle_anonymization_preserves_telemetry(tmp_path, shell, username, computername):
    build = make_build(tmp_path / "build")
    sha, content = "abc12345def00fedcba", "abc12345def0"
    identity = {"schema": "kamion/build-id/1", "gitSha": sha, "contentHash": content}
    (build / pb.BUILD_ID).write_text(json.dumps(identity), encoding="utf-8")
    boot = boot_line(identity)
    path = rf"C:\Users\{username.upper()}\AppData\LocalLow\Kamion"
    unc = rf"\\{computername.upper()}\share"
    log = f"{boot}open {path} on {unc}\n"
    summary = {"frames": 12345, "path": path, "share": unc}
    frametimes = "frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab\n12345,123.4500,10.000,5.000,8.000,1.00,2,\n"
    session = tmp_path / "session"
    result = run_collector(
        session, shell, build, log, log, username=username, computername=computername,
        diagnostics={"summary.json": json.dumps(summary), "frametimes.csv": frametimes},
    )
    assert result.returncode == 0, (result.stdout, result.stderr)
    assert not list((session / "TEMP").glob("kamion-logs-*"))
    [bundle] = (session / "out").glob("*.zip")
    with ZipFile(bundle) as archive:
        assert archive.testzip() is None
        masked_path = path.replace(username.upper(), "<user>")
        masked_unc = unc.replace(computername.upper(), "<pc>")
        for name in ("Player.log", "Player-prev.log"):
            assert archive.read(f"logs/{name}").decode("utf-8") == f"{boot}open {masked_path} on {masked_unc}\n"
        report = archive.read("system.txt").decode("utf-8-sig").splitlines()
        assert f"COLLECTOR_BUILD git {sha} content {content}" in report
        for name in ("Player.log", "Player-prev.log"):
            assert f"FILE_BUILD logs/{name} : git {sha} content {content} (matches collector)" in report
        assert json.loads(archive.read("logs/diag/summary.json")) == {
            "frames": 12345, "path": masked_path, "share": masked_unc,
        }
        assert archive.read("logs/diag/frametimes.csv").decode("utf-8") == frametimes
