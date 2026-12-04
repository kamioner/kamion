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


