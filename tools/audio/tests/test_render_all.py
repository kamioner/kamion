"""A trial render must preserve the manifest of a full bank."""

import json
import sys

import pytest

import render_all


@pytest.mark.parametrize("folder", ["generated", "generated/child", "custom"])
def test_quick_rejects_full_bank_destination(tmp_path, monkeypatch, capsys, folder):
    full_bank = tmp_path / "generated"
    out = tmp_path / folder
    out.mkdir(parents=True)
    manifest = out / "manifest.json"
    if folder == "custom":
        original = json.dumps({"rpm_grid": render_all.RPM_GRID, "ebrake_rpm_grid": render_all.EBRAKE_GRID})
        manifest.write_text(original, encoding="utf-8")
    original_files = {path.name: path.read_bytes() for path in out.iterdir()}
    monkeypatch.setattr(render_all, "ROOT", tmp_path)
    monkeypatch.setattr(render_all, "OUT", full_bank)
    monkeypatch.setattr(sys, "argv", ["render_all.py", "--quick", "--out", str(out)])

    with pytest.raises(SystemExit) as exc:
        render_all.main()

    assert exc.value.code == 2
    assert "--quick" in capsys.readouterr().err
    assert {path.name: path.read_bytes() for path in out.iterdir()} == original_files
