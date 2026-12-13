"""B-195: refresh extracted layers without changing their public paths."""
import os
import zipfile

import pytest

import build_region


MEMBER = "nested/2061__OT_SKDR_L.gpkg"
LAYER = "__OT_SKDR_L.gpkg"


def archive(path, data):
    with zipfile.ZipFile(path, "w") as zf:
        zf.writestr(MEMBER, data)
    return path


def test_changed_member_same_name_and_size(tmp_path):
    out = tmp_path / "layers"
    first = archive(tmp_path / "first.zip", b"old")
    second = archive(tmp_path / "second.zip", b"new")
    dest = build_region.extract_from_zip(first, LAYER, out)
    assert dest == out / "2061__OT_SKDR_L.gpkg"
    assert dest.read_bytes() == b"old"
    assert build_region.extract_from_zip(second, LAYER, out) == dest
    assert dest.read_bytes() == b"new"


def test_identical_member_keeps_file(tmp_path):
    source = archive(tmp_path / "source.zip", b"same")
    dest = build_region.extract_from_zip(source, LAYER, tmp_path)
    os.utime(dest, (1000000000, 1000000000))
    before = dest.stat().st_mtime_ns
    assert build_region.extract_from_zip(source, LAYER, tmp_path) == dest
    assert dest.stat().st_mtime_ns == before


def test_bad_crc_preserves_previous_copy(tmp_path):
    source = archive(tmp_path / "source.zip", b"old")
    out = tmp_path / "layers"
    dest = build_region.extract_from_zip(source, LAYER, out)
    # ZIP_STORED lets us corrupt the payload without changing the recorded CRC.
    archive(source, b"replacement")
    source.write_bytes(source.read_bytes().replace(b"replacement", b"Replacement"))
    with pytest.raises(zipfile.BadZipFile, match="CRC"):
        build_region.extract_from_zip(source, LAYER, out)
    assert dest.read_bytes() == b"old"
    assert list(out.iterdir()) == [dest]
