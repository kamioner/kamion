"""APK identity + duplicate-frame checks of scripts/gate3_meta.py and gate3_evidence.py (r7 section 7 / 14 #1). Synthetic data only.

    uv run --project tools/worldgen --with pillow --with pytest pytest tests/gate3 -q
"""
from __future__ import annotations

import importlib.util
import json
import os
import subprocess
import sys
from pathlib import Path

import pytest


REPO = Path(__file__).resolve().parents[2]


def load(name: str):
    spec = importlib.util.spec_from_file_location(name, REPO / "scripts" / f"{name}.py")
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


gm = load("gate3_meta")


def make_apk(d: Path, name: str, payload: bytes = b"apk") -> Path:
    p = d / name
    p.write_bytes(payload)
    return p


def test_parse_apk_name_variants():
    assert gm.parse_apk_name("kamion-0.1.0-e3671b4309-high.apk") == {"version": "0.1.0", "sha": "e3671b4309", "dirty": False, "high": True, "dev": False}
    i = gm.parse_apk_name("kamion-0.1.0-f6abb8b001-dirty.apk")
    assert i["dirty"] and not i["high"]
    i = gm.parse_apk_name("kamion-0.1.0-f6abb8b001-dirty-high-dev.apk")
    assert i["dirty"] and i["high"] and i["dev"]
    assert gm.parse_apk_name("something.apk") is None


def test_apk_meta_uses_name_sha_not_head(tmp_path):
    apk = make_apk(tmp_path, "kamion-0.1.0-e3671b4309-high.apk", b"hello")
    m = gm.apk_meta(apk, head="dcb9064a4a" + "0" * 30)
    assert m["gitSha"] == "e3671b4309"
    assert m["apkFile"] == apk.name
    assert m["apkSha256"] == "2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824"
    assert any("NOT of HEAD" in w for w in m["warnings"])
    assert not m["dirty"] and m["high"]


def test_apk_meta_matching_head_no_warning(tmp_path):
    apk = make_apk(tmp_path, "kamion-0.1.0-e3671b4309.apk")
    m = gm.apk_meta(apk, head="e3671b4309" + "f" * 30)
    assert m["warnings"] == []


def test_apk_meta_dirty_warns(tmp_path):
    apk = make_apk(tmp_path, "kamion-0.1.0-e3671b4309-dirty.apk")
    m = gm.apk_meta(apk, head="e3671b4309" + "f" * 30)
    assert m["dirty"] is True
    assert any("-dirty" in w for w in m["warnings"])


def test_apk_meta_sidecar_mismatch(tmp_path):
    apk = make_apk(tmp_path, "kamion-0.1.0-e3671b4309.apk", b"x")
    (tmp_path / (apk.name + ".sha256")).write_text("0" * 64 + "  " + apk.name)
    m = gm.apk_meta(apk, head="e3671b4309aa")
    assert any("declares" in w for w in m["warnings"])


def test_pick_apk_separates_low_and_high(tmp_path):
    low = make_apk(tmp_path, "kamion-0.1.0-aaaaaaa111.apk")
    high = make_apk(tmp_path, "kamion-0.1.0-bbbbbbb222-high.apk")
    dev = make_apk(tmp_path, "kamion-0.1.0-ccccccc333-dev.apk")
    os.utime(low, (1, 1))
    os.utime(high, (2, 2))
    os.utime(dev, (3, 3))   # newest of all: must still not be picked
    assert gm.pick_apk(tmp_path, high=False) == low
    assert gm.pick_apk(tmp_path, high=True) == high
    assert gm.pick_apk(tmp_path, high=True, dev=True) is None


@pytest.mark.parametrize(("high", "dev"), [(False, False), (False, True), (True, False), (True, True)])
@pytest.mark.parametrize("older_payload", [b"apk", b""], ids=["fallback", "no-selection"])
def test_pick_cli_skips_empty_apks(tmp_path, high, dev, older_payload):
    suffix = ("-high" if high else "") + ("-dev" if dev else "")
    older = make_apk(tmp_path, f"kamion-0.1.0-aaaaaaa111{suffix}.apk", older_payload)
    newer = make_apk(tmp_path, f"kamion-0.1.0-bbbbbbb222{suffix}.apk", b"")
    os.utime(older, (1, 1))
    os.utime(newer, (2, 2))
    for other_suffix in {"", "-high", "-dev", "-high-dev"} - {suffix}:
        other = make_apk(tmp_path, f"kamion-0.1.0-ccccccc333{other_suffix}.apk")
        os.utime(other, (3, 3))

    result = subprocess.run(
        [sys.executable, "-B", str(REPO / "scripts" / "gate3_meta.py"), "pick",
         "--dir", str(tmp_path), "--high", str(int(high)), "--dev", str(int(dev))],
        capture_output=True, text=True,
    )

    assert result.returncode == (0 if older_payload else 1)
    assert result.stdout.strip() == (str(older) if older_payload else "")
    assert set(result.stderr.splitlines()) == {
        f"Skipping empty APK (0 bytes): {p.name}"
        for p in ([newer] if older_payload else [older, newer])
    }


def test_duplicate_frames_detected(tmp_path):
    (tmp_path / "g3b_eye_s1482.png").write_bytes(b"same")
    (tmp_path / "g3b_eye_s1532.png").write_bytes(b"same")
    (tmp_path / "g3b_eye_s1582.png").write_bytes(b"other")
    assert gm.duplicate_frames(tmp_path) == [["g3b_eye_s1482.png", "g3b_eye_s1532.png"]]


def test_no_duplicates(tmp_path):
    (tmp_path / "a.png").write_bytes(b"1")
    (tmp_path / "b.png").write_bytes(b"2")
    assert gm.duplicate_frames(tmp_path) == []


def test_evidence_check_unique_frames(tmp_path):
    from PIL import Image

    ge = load("gate3_evidence")
    a, b, c = tmp_path / "a.png", tmp_path / "b.png", tmp_path / "c.png"
    Image.new("RGB", (6, 4), "gray").save(a)
    b.write_bytes(a.read_bytes())
    Image.new("RGB", (4, 6), "gray").save(c)
    r = ge.check_unique_frames({"phone a": a, "phone b": b, "phone c": c})
    assert r["verdict"] == "FAIL" and r["duplicate_groups"] == 1
    assert r["duplicates"][0]["frames"] == ["phone a", "phone b"]
    assert ge.check_unique_frames({"phone a": a, "phone c": c})["verdict"] == "PASS"


def test_evidence_unique_frames_preserves_native_png16_samples(tmp_path):
    from PIL import Image

    ge = load("gate3_evidence")
    a, b = tmp_path / "a.png", tmp_path / "b.png"
    Image.new("L", (4, 4), 128).save(a)
    Image.new("I;16", (4, 4), 128 * 257).save(b)
    files = {"phone a": a, "phone b": b}
    assert ge.check_unique_frames(files)["duplicate_groups"] == 1
    Image.new("I;16", (4, 4), 128 * 257 + 1).save(b)
    result = ge.check_unique_frames(files)
    assert result["verdict"] == "PASS" and result["duplicate_groups"] == 0


def test_evidence_apk_info_from_results(tmp_path):
    ge = load("gate3_evidence")
    d = tmp_path / "run"
    d.mkdir()
    (d / "gate3-result.json").write_text(json.dumps({
        "gitSha": "dcb9064a4a", "apkFile": "kamion-0.1.0-e3671b4309-high.apk", "apkSha256": "ab" * 32}), encoding="utf-8")
    info = ge.discover_apk_info(tmp_path, None, tmp_path)
    assert info["git_sha"] == "e3671b4309"
    assert any("not the APK's build sha" in w for w in info["warnings"])
    assert info["apks"][0]["apkSha256"] == "ab" * 32


def test_evidence_apk_info_legacy_and_dirty(tmp_path):
    ge = load("gate3_evidence")
    (tmp_path / "gate3-result-G3-B.json").write_text(json.dumps({
        "gitSha": "c24042a", "apk": {"path": "C:\\x\\apk\\kamion-0.1.0-f6abb8b001-dirty.apk", "sha256": "cd" * 32}}), encoding="utf-8")
    info = ge.discover_apk_info(tmp_path, None, tmp_path)
    assert info["git_sha"] == "f6abb8b001"
    text = " ".join(info["warnings"])
    assert "-dirty" in text and "old format" in text


def test_evidence_apk_info_none(tmp_path):
    ge = load("gate3_evidence")
    info = ge.discover_apk_info(tmp_path, None, tmp_path)
    assert info["git_sha"] is None and info["warnings"]


@pytest.mark.parametrize("case", ["conflict", "same", "unknown-first", "unknown-last", "override"])
@pytest.mark.usefixtures("valid_audit")
def test_evidence_cli_reports_apk_identity(tmp_path, case):
    import hashlib

    from PIL import Image

    name = "kamion-0.1.0-e3671b4309-high.apk"
    first = "ab" * 32
    second = "cd" * 32
    phone = tmp_path / "phone"
    a = {"apkFile": name, "apkSha256": first}
    b = {"apkFile": name, "apkSha256": first.upper() if case == "same" else second}
    legacy = {"apk": {"path": "C:\\archive\\" + name}}
    if case == "unknown-first":
        a, b = legacy, a
    elif case == "unknown-last":
        b = legacy
    for folder, data, color in [("A", a, (120, 120, 120)), ("B", b, (145, 145, 145))]:
        run = phone / folder
        run.mkdir(parents=True)
        (run / "gate3-result.json").write_text(json.dumps(data), encoding="utf-8")
        Image.new("RGB", (4, 4), color).save(run / "route-a.png")

    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "route-a"}]}', encoding="utf-8")
    for lighting in ("clear", "overcast"):
        render = tmp_path / "renders" / f"High-{lighting}"
        render.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray" if lighting == "clear" else "silver").save(render / "route-a.png")

    paths = ["A/gate3-result.json", "B/gate3-result.json"]
    expected = [(first, [paths[0]]), (second, [paths[1]])]
    extra_args = []
    if case == "same":
        expected = [(first, paths)]
    elif case == "unknown-first":
        expected = [(None, [paths[0]]), (first, [paths[1]])]
    elif case == "unknown-last":
        expected = [(first, [paths[0]]), (None, [paths[1]])]
    elif case == "override":
        apk = make_apk(tmp_path, name)
        extra_args = ["--apk", str(apk)]
        expected = [(hashlib.sha256(apk.read_bytes()).hexdigest(), [])]

    cli = subprocess.run(
        [sys.executable, "-B", str(REPO / "scripts/gate3_evidence.py"), "--repo", str(tmp_path),
         "--out", str(tmp_path), "--phone-dir", str(phone), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast", *extra_args],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == (1 if case == "conflict" else 0), cli.stderr
    report = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    assert report["overall"] == ("FAIL" if case == "conflict" else "PASS")
    assert report["checks"]["editor_renders_complete"]["rendered"] == 2
    assert report["checks"]["unique_phone_frames"]["verdict"] == "PASS"
    assert {apk["apkFile"] for apk in report["apk"]} == {name}
    assert [(apk["apkSha256"], apk.get("results", [])) for apk in report["apk"]] == expected
    markdown = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    for sha256, results in expected:
        line, = [line for line in markdown.splitlines() if line.startswith(f"- `{name}`, SHA-256: `{sha256 or 'unknown'}`")]
        assert all(f"`{path}`" in line for path in results)


def test_evidence_apk_info_unreadable_result_warns(tmp_path):
    """GR-L: an unreadable gate3-result*.json used to be skipped silently; now it warns and FAILs the identity."""
    ge = load("gate3_evidence")
    (tmp_path / "gate3-result-ok.json").write_text(json.dumps({
        "apkFile": "kamion-0.1.0-e3671b4309-high.apk", "apkSha256": "ab" * 32}), encoding="utf-8")
    (tmp_path / "gate3-result-bad.json").write_text("{not json", encoding="utf-8")
    info = ge.discover_apk_info(tmp_path, None, tmp_path)
    assert info["unreadable_results"] == ["gate3-result-bad.json"]
    assert any("gate3-result-bad.json" in w and "unreadable" in w for w in info["warnings"])
    check = ge.apk_identity_check(info)
    assert check["verdict"] == "FAIL"
    assert check["unreadable_results"] == ["gate3-result-bad.json"]


@pytest.mark.parametrize("content", ["{not json", "[1, 2]", '"text"'], ids=["broken", "not-object", "string"])
def test_evidence_apk_info_unreadable_variants(tmp_path, content):
    ge = load("gate3_evidence")
    (tmp_path / "gate3-result-x.json").write_text(content, encoding="utf-8")
    info = ge.discover_apk_info(tmp_path, None, tmp_path)
    assert info["unreadable_results"] == ["gate3-result-x.json"]
    assert ge.apk_identity_check(info)["verdict"] == "FAIL"


def test_evidence_apk_info_readable_still_passes(tmp_path):
    ge = load("gate3_evidence")
    (tmp_path / "gate3-result-ok.json").write_text(json.dumps({
        "apkFile": "kamion-0.1.0-e3671b4309-high.apk", "apkSha256": "ab" * 32}), encoding="utf-8")
    info = ge.discover_apk_info(tmp_path, None, tmp_path)
    assert info["unreadable_results"] == []
    assert ge.apk_identity_check(info)["verdict"] == "PASS"


@pytest.mark.usefixtures("valid_audit")
def test_evidence_cli_fails_on_unreadable_result(tmp_path):
    """GR-L end-to-end: a corrupt gate3-result*.json makes the report FAIL phone_apk_identity."""
    from PIL import Image

    name = "kamion-0.1.0-e3671b4309-high.apk"
    phone = tmp_path / "phone"
    phone.mkdir()
    (phone / "gate3-result.json").write_text(json.dumps({"apkFile": name, "apkSha256": "ab" * 32}), encoding="utf-8")
    (phone / "gate3-result-corrupt.json").write_text("{oops", encoding="utf-8")
    Image.new("RGB", (4, 4), (120, 120, 120)).save(phone / "route-a.png")

    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "route-a"}]}', encoding="utf-8")
    for lighting in ("clear", "overcast"):
        render = tmp_path / "renders" / f"High-{lighting}"
        render.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray" if lighting == "clear" else "silver").save(render / "route-a.png")

    cli = subprocess.run(
        [sys.executable, "-B", str(REPO / "scripts/gate3_evidence.py"), "--repo", str(tmp_path),
         "--out", str(tmp_path), "--phone-dir", str(phone), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == 1, cli.stderr
    assert "gate3-result-corrupt.json" in cli.stderr
    report = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    assert report["overall"] == "FAIL"
    identity = report["checks"]["phone_apk_identity"]
    assert identity["verdict"] == "FAIL"
    assert identity["unreadable_results"] == ["gate3-result-corrupt.json"]
