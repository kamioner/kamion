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


@pytest.mark.parametrize("existing", [True, False], ids=["existing-set", "empty-destination"])
@pytest.mark.parametrize("scene_index, time, mutation, diagnostic", [
    (0, "0.01", "drop", "expected [0.01, 27] s, actual [0.02, 27] s"),
    (1, "0.01", "drop", "expected [0.01, 25] s, actual [0.02, 25] s"),
    (2, "0.01", "drop", "expected [0.01, 26] s, actual [0.02, 26] s"),
    (3, "32", "drop", "expected [32, 60] s, actual [32.01, 60] s"),
    (3, "40", "drop", "expected 100 Hz sample at 40 s, got 40.01 s"),
    (3, "40", "duplicate", "expected 100 Hz sample at 40.01 s, got 40 s"),
    (3, "60", "drop", "expected [32, 60] s, actual [32, 59.99] s"),
])
def test_refresh_validates_staged_windows_before_replacing(
    tmp_path, monkeypatch, existing, scene_index, time, mutation, diagnostic
):
    dest = tmp_path / "telemetry"
    dest.mkdir()
    names = [f"{sc.scenario.replace('@', '_')}.csv" for sc in tel.SCENES]
    original = {name: (tel.TELE_DIR / name).read_bytes() for name in names}
    if existing:
        for name, data in original.items():
            (dest / name).write_bytes(data)

    def hashes():
        return {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in dest.glob("*.csv")}

    before = hashes()
    expected = {}
    affected = tel.SCENES[scene_index]
    inject_fault = True

    def runner(cmd, **kwargs):
        assert kwargs["check"]
        runner_out = Path(cmd[cmd.index("--out") + 1])
        for sc, name in zip(tel.SCENES, names):
            lines = original[name].decode("utf-8").splitlines()
            row = lines[1].split(",")
            row[tel.COLUMNS.index("rpm")] = "601"
            lines[1] = ",".join(row)
            expected[name] = hashlib.sha256(("\n".join(lines) + "\n").encode()).hexdigest()
            if inject_fault and sc == affected:
                index = next(i for i, line in enumerate(lines) if line.split(",", 1)[0] == time)
                lines[index:index + 1] = [lines[index]] * 2 if mutation == "duplicate" else []
            (runner_out / f"{sc.scenario}.csv").write_text("\n".join(lines) + "\n", encoding="utf-8")

    replacements = []
    replace = tel.os.replace

    def record_replace(source, target):
        replacements.append(Path(target).name)
        return replace(source, target)

    monkeypatch.setattr(tel, "TELE_DIR", dest)
    monkeypatch.setenv("DOTNET", "synthetic-runner")
    monkeypatch.setattr(tel.subprocess, "run", runner)
    monkeypatch.setattr(tel.os, "replace", record_replace)
    with pytest.raises(ValueError) as error:
        tel.refresh()
    assert str(error.value) == f"{affected.scenario}: {diagnostic}"
    assert replacements == []
    assert hashes() == before
    assert sorted(p.name for p in dest.iterdir()) == sorted(before)

    inject_fault = False
    tel.refresh()
    assert replacements == names
    assert hashes() == expected
    assert all(before.get(name) != expected[name] for name in names)
    assert [len(tel.load(sc.name)) for sc in tel.SCENES] == [2700, 2500, 2600, 2801]


@pytest.mark.parametrize("existing", [True, False], ids=["existing-set", "empty-destination"])
@pytest.mark.parametrize("value", ["3.9", "7", "2.0000001", "2.00000000000000001", "-1", "nan", "2_", ""])
def test_invalid_amt_state_rejected_before_publication_and_mixing(tmp_path, monkeypatch, existing, value):
    dest = tmp_path / "telemetry"
    dest.mkdir()
    original = tel.TELE_DIR
    if existing:
        for path in original.glob("*.csv"):
            shutil.copyfile(path, dest / path.name)

    def hashes():
        return {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in dest.glob("*.csv")}

    before = hashes()
    # The last scenario is staged after the first three. Its first row falls outside the mix window.
    affected = tel.SCENES[-1]
    mutated = tmp_path / f"{affected.scenario}.csv"
    with (original / f"{affected.scenario.replace('@', '_')}.csv").open(newline="", encoding="utf-8") as stream:
        header, *rows = csv.reader(stream)
    rows[0][header.index("amt_state")] = value
    with mutated.open("w", newline="", encoding="utf-8") as stream:
        csv.writer(stream, lineterminator="\n").writerows([header, *rows])

    def runner(cmd, **kwargs):
        output = Path(cmd[cmd.index("--out") + 1])
        for sc in tel.SCENES[:-1]:
            shutil.copyfile(original / f"{sc.scenario.replace('@', '_')}.csv", output / f"{sc.scenario}.csv")
        shutil.copyfile(mutated, output / mutated.name)

    def unexpected_replace(*args):
        pytest.fail("invalid AMT code reached publication")

    monkeypatch.setattr(tel, "TELE_DIR", dest)
    monkeypatch.setenv("DOTNET", "synthetic-runner")
    monkeypatch.setattr(tel.subprocess, "run", runner)
    monkeypatch.setattr(tel.os, "replace", unexpected_replace)
    with pytest.raises(ValueError) as error:
        tel.refresh()
    assert f"{mutated.name}:2: invalid amt_state {value!r}" in str(error.value)
    assert hashes() == before
    assert sorted(p.name for p in dest.iterdir()) == sorted(before)

    archived = dest / f"{affected.scenario.replace('@', '_')}.csv"
    shutil.copyfile(mutated, archived)
    with pytest.raises(ValueError) as error:
        tel.load(affected.name)
    assert f"{archived.name}:2: invalid amt_state {value!r}" in str(error.value)
