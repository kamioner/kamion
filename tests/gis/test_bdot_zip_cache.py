"""Offline regression tests for the BDOT10k GPKG extraction cache (B-195)."""

import json
import os
import zipfile

import pytest

import build_region
import sources
from build_region import extract_from_zip
from streetscape import far_field

MEMBER = "data/BDOT__OT_BUBD_A.gpkg"
SUFFIX = "__OT_BUBD_A.gpkg"


def write_zip(path, payload):
    with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_STORED) as archive:
        archive.writestr(MEMBER, payload)


def test_replaced_zip_with_same_member_name_and_size(tmp_path):
    source = tmp_path / "bdot.zip"
    replacement = tmp_path / "replacement.zip"
    cache = tmp_path / "cache"
    write_zip(source, b"version 1")
    write_zip(replacement, b"version 2")
    original_stat = source.stat()
    assert replacement.stat().st_size == original_stat.st_size
    os.utime(replacement, ns=(original_stat.st_atime_ns, original_stat.st_mtime_ns))

    first = extract_from_zip(source, SUFFIX, cache)
    replacement.replace(source)
    second = extract_from_zip(source, SUFFIX, cache)

    assert second.read_bytes() == b"version 2"
    assert first.read_bytes() == b"version 1"


def test_legacy_flat_cache_is_ignored_and_repeat_skips_member_open(tmp_path, monkeypatch):
    source = tmp_path / "bdot.zip"
    write_zip(source, b"current")
    cache = tmp_path / "cache"
    cache.mkdir()
    legacy = cache / "BDOT__OT_BUBD_A.gpkg"
    legacy.write_bytes(b"legacy")
    first = extract_from_zip(source, SUFFIX, cache)
    assert first.read_bytes() == b"current"
    assert legacy.read_bytes() == b"legacy"

    def unexpected_open(*args, **kwargs):
        pytest.fail("Cache hit reopened the ZIP member")

    monkeypatch.setattr(zipfile.ZipFile, "open", unexpected_open)
    assert extract_from_zip(source, SUFFIX, cache) == first


@pytest.mark.parametrize("warm_cache", [False, True])
def test_corrupt_member_does_not_publish_or_leave_partial_file(tmp_path, warm_cache):
    source = tmp_path / "bdot.zip"
    cache = tmp_path / "cache"
    if warm_cache:
        write_zip(source, b"valid data")
        valid = extract_from_zip(source, SUFFIX, cache)

    # Keep the ZIP structure readable and change the last payload byte. An
    # earlier chunk can be copied before the ZIP reader detects the CRC error.
    payload = b"x" * (1 << 20)
    write_zip(source, payload)
    archive_bytes = source.read_bytes()
    last_byte = archive_bytes.index(payload) + len(payload) - 1
    source.write_bytes(archive_bytes[:last_byte] + b"y" + archive_bytes[last_byte + 1:])

    with pytest.raises(zipfile.BadZipFile, match="Bad CRC"):
        extract_from_zip(source, SUFFIX, cache)

    files = [path for path in cache.rglob("*") if path.is_file()]
    assert files == ([valid] if warm_cache else [])
    if warm_cache:
        assert valid.read_bytes() == b"valid data"


@pytest.fixture
def bdot_package(tmp_path, monkeypatch):
    teryt = "2061"
    monkeypatch.setattr(sources, "REPO_ROOT", tmp_path)
    monkeypatch.setattr(sources, "RAW_ROOT", tmp_path / "Data" / "raw")
    monkeypatch.setattr(sources, "MANIFEST_DIR", tmp_path / "Data" / "SourceManifests")
    monkeypatch.setattr(far_field.PW, "REPO", tmp_path)
    monkeypatch.setattr(far_field.PW, "powiaty_for_bbox", lambda bbox: (teryt,))
    package_dir = tmp_path / "Data" / "raw" / "gugik" / f"bdot10k-{teryt}"
    cache = package_dir / "gpkg"
    cache.mkdir(parents=True)
    archive = package_dir / "bdot.zip"
    manifest = sources.MANIFEST_DIR / f"gugik-bdot10k-{teryt}.json"
    manifest.parent.mkdir(parents=True)
    manifest.write_text(json.dumps({"files": [{"local_path": archive.relative_to(tmp_path).as_posix()}]}),
                        encoding="utf-8")
    return teryt, archive, cache, manifest


def test_core_and_ring_use_same_member_after_replacement(bdot_package):
    teryt, archive, cache, _ = bdot_package
    member = f"nested/PL.PZGiK.{teryt}.BDOT10k.{teryt}{SUFFIX}"
    legacy = cache / member.rsplit("/", 1)[-1]
    legacy.write_bytes(b"old")
    observed = []

    for payload in (b"old", b"new"):
        replacement = archive.with_suffix(".tmp")
        with zipfile.ZipFile(replacement, "w") as zipped:
            zipped.writestr(member + ".bak", b"backup")
            zipped.writestr(member, payload)
        if archive.exists():
            old_stat = archive.stat()
            assert replacement.stat().st_size == old_stat.st_size
            os.utime(replacement, ns=(old_stat.st_atime_ns, old_stat.st_mtime_ns))
        replacement.replace(archive)
        core = build_region.bdot_layer_files(teryt, ("OT_BUBD_A",), required=True)["OT_BUBD_A"]
        ring = far_field.ring_sources(0, 0)
        ring_file, = ring["bdot"]["OT_BUBD_A"]
        observed.append((core.read_bytes(), ring_file.read_bytes(), core == ring_file))
        assert all(not paths for layer, paths in ring["bdot"].items() if layer != "OT_BUBD_A")
        assert ring["missing"] == [f"lod1-2024-{teryt}"]
    assert observed == [(b"old", b"old", True), (b"new", b"new", True)]
    assert legacy.read_bytes() == b"old"


@pytest.mark.parametrize("missing", ["manifest", "archive"])
def test_ring_records_missing_bdot_despite_flat_cache(bdot_package, missing):
    teryt, archive, cache, manifest = bdot_package
    (cache / f"PL.PZGiK.{teryt}.BDOT10k.{teryt}{SUFFIX}").write_bytes(b"old")
    if missing == "manifest":
        manifest.unlink()
        write_zip(archive, b"unreferenced")

    ring = far_field.ring_sources(0, 0)

    assert ring["bdot"]["OT_BUBD_A"] == []
    assert ring["missing"] == [f"bdot10k-{teryt}", f"lod1-2024-{teryt}"]


def test_core_rejects_missing_required_layer(bdot_package):
    teryt, archive, _, _ = bdot_package
    write_zip(archive, b"buildings")

    with pytest.raises(FileNotFoundError, match="missing BDOT10k layers: OT_SKJZ_L"):
        build_region.bdot_layer_files(teryt, ("OT_BUBD_A", "OT_SKJZ_L"), required=True)
