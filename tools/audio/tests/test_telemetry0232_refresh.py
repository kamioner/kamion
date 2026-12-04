"""Refresh failures must leave the entire previous ADR 0232 CSV set intact."""

import csv
import hashlib
import shutil
from pathlib import Path

import pytest

import telemetry0232 as tel


@pytest.mark.parametrize("failure, error", [
    ("missing", FileNotFoundError),
    ("column", ValueError),
    ("replace", PermissionError),
    ("first_publish", PermissionError),
])
def test_refresh_preserves_previous_set_then_publishes_all(tmp_path, monkeypatch, failure, error):
    dest = tmp_path / "telemetry"
    dest.mkdir()
    names = [f"{sc.scenario.replace('@', '_')}.csv" for sc in tel.SCENES]
    original = {name: (tel.TELE_DIR / name).read_bytes() for name in names}
    if failure != "first_publish":
        for name, data in original.items():
            (dest / name).write_bytes(data)
    monkeypatch.setattr(tel, "TELE_DIR", dest)
    monkeypatch.setattr(tel, "ROOT", tmp_path)
    monkeypatch.setenv("DOTNET", "synthetic-runner")

    def hashes():
        return {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in dest.glob("*.csv")}

    before = hashes()
    mode = failure
    expected = {}

    def runner(cmd, **kwargs):
        assert kwargs["check"]
        runner_out = Path(cmd[cmd.index("--out") + 1])
        for i, (sc, name) in enumerate(zip(tel.SCENES, names)):
            if i == 1 and mode == "missing":
                continue
            lines = original[name].decode("utf-8").splitlines()
            row = lines[1].split(",")
            row[tel.COLUMNS.index("rpm")] = "601"
            lines[1] = ",".join(row)
            expected[name] = hashlib.sha256(("\n".join(lines) + "\n").encode()).hexdigest()
            if i == 1 and mode == "column":
                lines[0] = lines[0].replace(",rpm,", ",unknown,")
            (runner_out / f"{sc.scenario}.csv").write_text("\n".join(lines) + "\n", encoding="utf-8")

    replace = tel.os.replace

    def fail_third(source, target):
        if mode in {"replace", "first_publish"} and Path(target) == dest / names[2]:
            raise PermissionError("injected replacement error")
        return replace(source, target)

    monkeypatch.setattr(tel.subprocess, "run", runner)
    monkeypatch.setattr(tel.os, "replace", fail_third)
    try:
        with pytest.raises(error):
            tel.refresh()
    finally:
        after = hashes()
        changed = sum(before.get(name) != after.get(name) for name in names)
        print(f"{failure}: changed={changed}/{len(names)} after failed refresh")
    assert after == before

    mode = None
    tel.refresh()
    assert hashes() == expected
    assert all(before.get(name) != expected[name] for name in names)
    for sc, name in zip(tel.SCENES, names):
        with (dest / name).open(newline="", encoding="utf-8") as f:
            assert next(csv.reader(f)) == tel.COLUMNS
        assert len(tel.load(sc.name)) > 0
    print(f"{failure}: published={len(expected)}/{len(names)} on retry")
