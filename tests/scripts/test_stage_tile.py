import csv
import hashlib
import json
from pathlib import Path
import subprocess

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "artifacts/codex-bialystok-prep-s25/stage-tile.ps1"


@pytest.mark.parametrize("sizes, valid_sha, expected", [
    ((1, 1), True, "ok"),
    ((1, 2), True, "mismatch"),
    ((2, 1), True, "mismatch"),
    ((1, 1), False, "mismatch"),
    ((True, 1), True, "invalid"),
    ((1, 1.4), True, "invalid"),
    ((1, "1"), True, "invalid"),
    ((1, 1.0), True, "invalid"),
    ((0, 1), True, "invalid"),
    ((-1, 1), True, "invalid"),
    ((2**63, 1), True, "invalid"),
])
def test_duplicate_sizes(tmp_path, sizes, valid_sha, expected):
    rel = prepare_plan(tmp_path, sizes, valid_sha)
    result = check_plan(tmp_path)
    if expected == "ok":
        assert result.returncode == 0, result.stderr
        summary = json.loads(result.stdout)
        assert (summary["Files"], summary["Bytes"]) == (1, 1)
    else:
        assert result.returncode != 0
        message = result.stderr + result.stdout
        assert rel in message
        assert ("size_bytes" in message) == (expected == "invalid")


@pytest.mark.parametrize("required, declared", [("NMT", "ORTO"), ("ORTO", None)])
def test_sheet_product(tmp_path, required, declared):
    prepare_plan(tmp_path)
    manifest = f"gugik-{required.lower()}-test"
    path = tmp_path / "Data/SourceManifests" / f"{manifest}.json"
    data = json.loads(path.read_text())
    if declared is None:
        del data["product"]
    else:
        data["product"] = declared
    path.write_text(json.dumps(data))

    result = check_plan(tmp_path)
    assert result.returncode != 0
    assert manifest in result.stderr
    assert f"oczekiwano product={required}" in result.stderr


@pytest.mark.parametrize("declared", ["gugik-bdot10k-2002", "gugik-bdot10k-2001", None])
def test_package_manifest_id(tmp_path, declared):
    prepare_plan(tmp_path)
    expected = "gugik-bdot10k-2002"
    path = tmp_path / "Data/SourceManifests" / f"{expected}.json"
    data = json.loads(path.read_text())
    if declared is None:
        del data["id"]
    else:
        data["id"] = declared
    path.write_text(json.dumps(data))

    result = check_plan(tmp_path)
    if declared == expected:
        assert result.returncode == 0, result.stderr
    else:
        assert result.returncode != 0
        assert f"oczekiwano id={expected}" in result.stderr
        assert f"odczytano id={declared or '<brak>'}" in result.stderr


@pytest.mark.parametrize("suffix", ["", "+", "\n", "\r\n"], ids=["valid", "plus", "LF", "CRLF"])
def test_raw_path_end(tmp_path, suffix):
    sample = tmp_path / prepare_plan(tmp_path)
    sample.with_name("test.zip").write_bytes(sample.read_bytes())
    manifest = tmp_path / "Data/SourceManifests/osm-geofabrik-podlaskie.json"
    record = json.loads(manifest.read_text())
    record["local_path"] = "Data/raw/osm/test.zip" + suffix
    manifest.write_text(json.dumps(record))

    result = check_plan(tmp_path)
    if suffix:
        assert result.returncode != 0
        assert "rekord stagingu: Data/raw/osm/test.zip" in result.stderr
    else:
        assert result.returncode == 0, result.stderr


@pytest.mark.parametrize("field, declared", [
    ("region", "test"),
    ("region", "monki"),
    ("region", None),
    ("id", "gugik-nmt-monki-gap-fill"),
    ("id", "GUGIK-nmt-test-gap-fill"),
    ("id", None),
    ("id", ["gugik-nmt-test-gap-fill"]),
])
def test_nmt_fallback(tmp_path, field, declared):
    prepare_plan(tmp_path)
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    manifest = "gugik-nmt-test-gap-fill"
    (region / "sources.authored.json").write_text(json.dumps({"pins": {"nmt_fallback_manifest": manifest}}))
    rel = "Data/raw/gugik/fill.bin"
    (tmp_path / rel).parent.mkdir()
    (tmp_path / rel).write_bytes(b"F")
    record = dict(local_path=rel, sha256=hashlib.sha256(b"F").hexdigest(), size_bytes=1)
    data = {"id": manifest, "region": "test", "product": "NMT", "files": [record]}
    expected = data[field]
    if declared is None:
        del data[field]
    else:
        data[field] = declared
    (tmp_path / "Data/SourceManifests" / f"{manifest}.json").write_text(json.dumps(data))

    result = check_plan(tmp_path)
    if declared == expected:
        assert result.returncode == 0, result.stderr
        summary = json.loads(result.stdout)
        assert (summary["Files"], summary["Bytes"]) == (2, 2)
    else:
        assert result.returncode != 0
        actual = json.dumps(declared) if isinstance(declared, list) else declared or "<brak>"
        assert f"oczekiwano {field}={expected}" in result.stderr
        assert f"odczytano {field}={actual}" in result.stderr


def prepare_plan(tmp_path, sizes=(1, 1), valid_sha=True):
    (tmp_path / "approved.csv").write_text("region,teryt,paczka\ntest,2002,bdot10k\n")
    scripts = tmp_path / "scripts"
    scripts.mkdir()
    (scripts / "worktree-paths.ps1").write_text("function Get-RegisteredWorktreePaths($Repo) { $Repo }")
    catalog = tmp_path / "Data/SourceManifests"
    catalog.mkdir(parents=True)
    rel = "Data/raw/osm/sample.bin"
    sample = tmp_path / rel
    sample.parent.mkdir(parents=True)
    sample.write_bytes(b"*")
    sha = hashlib.sha256(sample.read_bytes() if valid_sha else b"!").hexdigest()
    record = dict(local_path=rel, sha256=sha, size_bytes=1, godlo="A")
    (tmp_path / "queue.csv").write_text("tile\ntest\n")
    (tmp_path / "paczki-powiatowe.csv").write_text("region,status,paczka,teryt\ntest,LOKALNIE,bdot10k,2002\n")
    (tmp_path / "arkusze.csv").write_text(
        "region,produkt,godło_1_5000,status\ntest,NMT,A,LOKALNIE\ntest,ORTO,A,LOKALNIE\n", encoding="utf-8"
    )
    (tmp_path / "approved-sheets.csv").write_bytes((tmp_path / "arkusze.csv").read_bytes())
    pins = ["godlo,manifest,local_path,sha256"]
    for product, size in zip(("nmt", "orto"), sizes):
        manifest = f"gugik-{product}-test"
        pins.append(f"A,{manifest},{rel},{sha}")
        data = {"product": product.upper(), "files": [dict(record, size_bytes=size)]}
        (catalog / f"{manifest}.json").write_text(json.dumps(data))
    (tmp_path / "cache.csv").write_text("\n".join(pins))
    package = "gugik-bdot10k-2002"
    (catalog / f"{package}.json").write_text(json.dumps({"id": package, "files": [record]}))
    (catalog / "osm-geofabrik-podlaskie.json").write_text(json.dumps(record))

    return rel


def check_plan(tmp_path, region="test"):
    return subprocess.run(
        ["pwsh", "-NoProfile", "-Command", "$ErrorActionPreference='Stop'; & '" +
         str(SCRIPT).replace("'", "''") + "' -Region " + region + " -ApprovedPackages approved.csv -ApprovedSheets approved-sheets.csv -Root . -Plan . -CacheRoot . -CheckOnly | ConvertTo-Json"],
        cwd=tmp_path, capture_output=True, encoding="utf-8", errors="replace",
    )


PAIRS = [(code, name) for code in ("2002", "2061") for name in ("bdot10k", "lod1-2024", "lod2-2017")]


@pytest.mark.parametrize("removed", PAIRS + [None])
def test_bagnowka_packages(tmp_path, removed):
    check_county_packages(tmp_path, "bialystok-bagnowka", PAIRS, removed)


def test_single_county(tmp_path):
    check_county_packages(tmp_path, "dw676-suprasl-06", PAIRS[:3], None)


BAGNOWKA = [
    ("NMT", "N-34-107-A-d-4-3"),
    ("NMT", "N-34-107-C-b-2-1"),
    ("NMT", "N-34-107-C-b-2-2"),
    ("ORTO", "N-34-107-C-b-2-1"),
    ("ORTO", "N-34-107-C-b-2-2"),
]


@pytest.mark.parametrize("missing", BAGNOWKA)
def test_missing_sheet(tmp_path, missing):
    check_county_packages(tmp_path, "bialystok-bagnowka", PAIRS, None, missing)


def check_county_packages(tmp_path, region, pairs, removed, missing=None):
    prepare_plan(tmp_path)
    (tmp_path / "queue.csv").write_text(f"tile\n{region}\n")
    catalog = tmp_path / "Data/SourceManifests"
    plan = SCRIPT.parent / "wejscia" if region.startswith("bialystok") else SCRIPT.parents[2] / "Data/Plans/d67-etap4"
    with (plan / "arkusze.csv").open(encoding="utf-8-sig") as source:
        sheets = [(r["produkt"], r["godło_1_5000"]) for r in csv.DictReader(source) if r["region"] == region]
    if region == "bialystok-bagnowka":
        assert sorted(sheets) == sorted(BAGNOWKA)
    rows = ["region,produkt,godło_1_5000,status"]
    pins = ["godlo,manifest,local_path,sha256"]
    for product in ("NMT", "ORTO"):
        manifest = f"gugik-{product.lower()}-test"
        path = catalog / f"{manifest}.json"
        data = json.loads(path.read_text())
        record = data["files"][0]
        data["files"] = []
        for pair in sheets:
            if pair[0] != product:
                continue
            godlo = pair[1]
            if pair != missing:
                rows.append(f"{region},{product},{godlo},LOKALNIE")
            data["files"].append(dict(record, godlo=godlo))
            pins.append(f"{godlo},{manifest},{record['local_path']},{record['sha256']}")
        path.write_text(json.dumps(data))
    (tmp_path / "arkusze.csv").write_text("\n".join(rows), encoding="utf-8")
    (tmp_path / "cache.csv").write_text("\n".join(pins))
    sample = json.loads((catalog / "gugik-bdot10k-2002.json").read_text())
    rows = ["region,teryt,paczka,status"]
    for code, name in pairs:
        if (code, name) != removed:
            rows.append(f"{region},{code},{name},LOKALNIE")
            package = f"gugik-{name}-{code}"
            (catalog / f"{package}.json").write_text(json.dumps(dict(sample, id=package)))
    (tmp_path / "paczki-powiatowe.csv").write_text("\n".join(rows))
    result = check_plan(tmp_path, region)
    if missing:
        assert result.returncode != 0
        assert "/".join(missing) in result.stderr
    elif removed:
        assert result.returncode != 0
        assert "/".join(removed) in result.stderr
    else:
        assert result.returncode == 0, result.stderr
