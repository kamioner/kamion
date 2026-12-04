"""Run the generated CMD from synthetic Windows ZIP contents. No Unity."""

import ctypes
from ctypes import wintypes
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import time
import zipfile

from PIL import ImageGrab


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WINDOW_ARGS = ["-screen-fullscreen", "0", "-screen-width", "1600", "-screen-height", "900"]
EXTRA = ["--label", "próba łódzka"]


def decode_output(raw):
    encoding = "utf-16-le" if b"\0" in raw else "utf-8-sig"
    return raw.decode(encoding, errors="backslashreplace")


def dismiss_missing_dialog(process):
    user32 = ctypes.windll.user32
    callback = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    user32.PostMessageW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM]
    dialogs = []

    @callback
    def find_dialog(window, _):
        pid = wintypes.DWORD()
        user32.GetWindowThreadProcessId(window, ctypes.byref(pid))
        window_class = ctypes.create_unicode_buffer(64)
        user32.GetClassNameW(window, window_class, len(window_class))
        if pid.value == process.pid and window_class.value == "#32770" and user32.IsWindowVisible(window):
            dialogs.append(window)
        return True

    deadline = time.monotonic() + 6
    while process.poll() is None and time.monotonic() < deadline:
        user32.EnumWindows(find_dialog, 0)
        if dialogs:
            window = dialogs[0]
            labels = []

            @callback
            def read_label(child, _):
                label = ctypes.create_unicode_buffer(512)
                user32.GetWindowTextW(child, label, len(label))
                if label.value:
                    labels.append(label.value)
                return True

            read_label(window, 0)
            user32.EnumChildWindows(window, read_label, 0)
            try:
                shot = ImageGrab.grab(window=window)
                if shot.width > 1 and shot.height > 1 and shot.getbbox():
                    shot.save(HERE / "missing-dialog.png")
            except (OSError, SystemError):
                pass
            user32.PostMessageW(window, 0x0111, 1, 0)  # WM_COMMAND / IDOK
            return labels
        time.sleep(0.05)
    return []


def run_case(name, command, cwd, run_dir):
    trace = run_dir / (name + ".trace")
    env = dict(os.environ, KAMION_B215_TRACE=str(trace))
    with subprocess.Popen(command, cwd=cwd, env=env, stdout=subprocess.PIPE,
                          stderr=subprocess.PIPE) as process:
        dialog = dismiss_missing_dialog(process) if name == "missing" else None
        try:
            stdout, stderr = process.communicate(timeout=10)
        except subprocess.TimeoutExpired:
            process.kill()
            stdout, stderr = process.communicate()
            timed_out = True
        else:
            timed_out = False
    # START is asynchronous for a GUI executable. Its independent trace can arrive later.
    deadline = time.monotonic() + 5
    while name != "missing" and not trace.exists() and time.monotonic() < deadline:
        time.sleep(0.025)
    result = {
        "command": [str(part) for part in command],
        "cwd": str(cwd),
        "exit": None if timed_out else process.returncode,
        "stdout": decode_output(stdout),
        "stderr": decode_output(stderr),
        "trace": trace.read_text(encoding="utf-8") if trace.exists() else None,
        "dialog": dialog,
        "timed_out": timed_out,
    }
    print(name, "exit", result["exit"], "trace", bool(result["trace"]), flush=True)
    return result


def main():
    with tempfile.TemporaryDirectory(prefix="run-", dir=HERE) as tmp:
        work = Path(tmp)
        build = work / "synthetic-build"
        data = build / "Kamion_Data"
        data.mkdir(parents=True)
        (data / "synthetic.txt").write_text("B-215\n", encoding="ascii")
        subprocess.run([sys.executable, "-B", ROOT / "scripts/postbuild-windows.py", build],
                       check=True, capture_output=True)
        original = (build / "Kamion-okno.cmd").read_bytes()
        (HERE / "Kamion-okno.cmd").write_bytes(original)

        compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
        exe = build / "Kamion.exe"
        subprocess.run([compiler, "/nologo", "/target:winexe", f"/out:{exe}", HERE / "Stub.cs"],
                       check=True)
        archive = work / "synthetic.zip"
        with zipfile.ZipFile(archive, "w") as bundle:
            bundle.write(build / "Kamion-okno.cmd", "Kamion-okno.cmd")
            bundle.write(exe, "Kamion.exe")
        package = work / "Łódź i żółć"
        missing = work / "Łódź bez EXE"
        foreign = work / "obcy katalog"
        foreign.mkdir()
        with zipfile.ZipFile(archive) as bundle:
            bundle.extractall(package)
            bundle.extract("Kamion-okno.cmd", missing)
        launcher = package / "Kamion-okno.cmd"
        missing_launcher = missing / launcher.name
        assert launcher.read_bytes() == missing_launcher.read_bytes() == original

        cmd = [os.environ["COMSPEC"], "/d", "/u", "/c", "call"]
        rows = {
            "path": run_case("path", [*cmd, launcher, *EXTRA], package, work),
            "foreign-cwd": run_case("foreign-cwd", [*cmd, launcher, *EXTRA], foreign, work),
            "early-error": run_case("early-error", [*cmd, launcher, "--fail-now"], foreign, work),
            "direct-control": run_case("direct-control", [package / "Kamion.exe", *WINDOW_ARGS,
                                                           "--fail-now"], foreign, work),
            "missing": run_case("missing", [*cmd, missing_launcher], foreign, work),
        }
        (HERE / "probe-result.json").write_text(
            json.dumps(rows, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
        for name, cwd in (("path", package), ("foreign-cwd", foreign), ("early-error", foreign)):
            args = ["--fail-now"] if name == "early-error" else EXTRA
            expected = [f"exe={package / 'Kamion.exe'}", f"cwd={cwd}",
                        *(f"arg={arg}" for arg in WINDOW_ARGS + args),
                        f"return={23 if name == 'early-error' else 0}"]
            trace = rows[name]["trace"]
            assert trace and trace.splitlines() == expected, name
            assert rows[name]["exit"] == 0 and not rows[name]["stdout"] and not rows[name]["stderr"], name
        assert rows["missing"]["trace"] is None
        assert rows["missing"]["exit"] == 1 and not rows["missing"]["stdout"]
        assert str(missing / "Kamion.exe") in rows["missing"]["stderr"]
        assert rows["missing"]["dialog"]
        assert rows["direct-control"]["exit"] == 23
        assert rows["direct-control"]["stderr"] == "B-215: synthetic error before Boot\r\n"
        assert rows["direct-control"]["stdout"] == rows["direct-control"]["trace"].replace("\n", "\r\n")
        shutil.copyfile(archive, HERE / "probka-syntetyczna.zip")


if __name__ == "__main__":
    main()
