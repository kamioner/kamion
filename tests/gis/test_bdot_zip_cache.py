"""Offline regression tests for the BDOT10k GPKG extraction cache (B-195)."""

import os
import zipfile

import pytest

from build_region import extract_from_zip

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
