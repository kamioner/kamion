import runpy
import shutil
import sys
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/map-audit-near.py"
POINT = ("-81", "-340")


@pytest.mark.parametrize(
    "args, diagnostic",
    [
        ([], "missing required argument(s): E and N"),
        ([POINT[0]], "missing required argument(s): N"),
        ([*POINT, "30", "extra"], "unexpected argument(s) after R: extra"),
        ([*POINT, "0"], "R:"),
        ([*POINT, "-1"], "R:"),
        ([*POINT, "-0.0"], "R:"),
    ]
    + [
        (args, diagnostic)
        for value in ("nan", "inf", "-inf", "1e999", "invalid")
        for args, diagnostic in (
            ([value, POINT[1], "30"], "E:"),
            ([POINT[0], value, "30"], "N:"),
            ([*POINT, value], "R:"),
        )
    ],
)
def test_invalid_arguments_are_rejected_before_graph_read(tmp_path, monkeypatch, capsys, args, diagnostic):
    # The copied script resolves its graph under tmp_path, where no graph exists.
    script_dir = tmp_path / "scripts"
    script_dir.mkdir()
    script = shutil.copyfile(SCRIPT, script_dir / SCRIPT.name)
    monkeypatch.setattr(sys, "argv", [str(script), *args])

    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")

    assert exc.value.code == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    assert diagnostic in captured.err


def test_local_coordinates_and_default_radius_on_region_c(monkeypatch, capsys):
    def run(*args):
        monkeypatch.setattr(sys, "argv", [str(SCRIPT), *POINT, *args])
        runpy.run_path(str(SCRIPT), run_name="__main__")
        captured = capsys.readouterr()
        assert captured.err == ""
        return captured.out

    explicit = run("30")
    assert run() == explicit
    assert [line.split()[0] for line in explicit.splitlines()] == ["0.5", "10.8", "23.7"]
    assert run("0.1") == ""
