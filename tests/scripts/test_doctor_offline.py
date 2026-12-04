"""Exercise doctor -Offline with a copy of the scripts and fake GIS packages."""

import shutil
import subprocess
import sys
from pathlib import Path

import pytest

pytestmark = pytest.mark.skipif(sys.platform != "win32", reason="Windows .cmd wrapper")
ROOT = Path(__file__).resolve().parents[2]


@pytest.mark.parametrize(
    ("case", "code", "message"),
    [
        ("ready", 0, "[ OK ] GIS: worktree cwd and rasterio/osmium imports"),
        ("missing", 1, "[FAIL] GIS: missing wrapper scripts/cli-jobs/wgpy.cmd"),
        ("rasterio", 1, "[FAIL] GIS: cannot import rasterio through wgpy.cmd"),
        ("osmium", 1, "[FAIL] GIS: cannot import osmium through wgpy.cmd"),
        ("cwd", 1, "[FAIL] GIS: Python cwd does not match the doctor worktree root"),
        ("no-probe", 1, "[FAIL] GIS: wgpy.cmd could not run the Python probe"),
    ],
)
def test_doctor_offline(tmp_path, case, code, message):
    checkout = tmp_path / "test worktree"
    scripts = checkout / "scripts"
    jobs = scripts / "cli-jobs"
    jobs.mkdir(parents=True)
    shutil.copyfile(ROOT / "scripts/doctor.ps1", scripts / "doctor.ps1")
    shutil.copyfile(ROOT / "scripts/cli-jobs/doctor-gis.py", jobs / "doctor-gis.py")
    (scripts / "env.ps1").write_text("exit 99\n", encoding="ascii")

    packages = jobs / "fake-packages"
    packages.mkdir()
    for package in ("rasterio", "osmium"):
        source = "raise ImportError('fixture diagnostics')\n" if case == package else ""
        (packages / f"{package}.py").write_text(source, encoding="ascii")

    if case != "missing":
        wrapper = ["@echo off", "echo fixture diagnostics 1>&2"]
        if case == "no-probe":
            wrapper.append("exit /b 0")
        else:
            if case == "cwd":
                wrapper.append('cd /d "%~dp0"')
            wrapper.extend(
                [
                    'set "PYTHONPATH=%~dp0fake-packages"',
                    "uv run --offline --no-project --python 3.12 --no-python-downloads python -S %*",
                ]
            )
        (jobs / "wgpy.cmd").write_text("\n".join(wrapper) + "\n", encoding="ascii")

    result = subprocess.run(
        ["pwsh", "-NoProfile", "-File", str(scripts / "doctor.ps1"), "-Offline"],
        cwd=tmp_path,
        capture_output=True,
        encoding="utf-8",
        errors="replace",
        timeout=30,
    )
    assert (result.returncode, result.stdout.strip(), result.stderr) == (code, message, "")
    print(f"{case}: exit {code} | {message}")
