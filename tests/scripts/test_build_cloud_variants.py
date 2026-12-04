import hashlib
import json
import shutil
import subprocess

import numpy as np
import pytest

from tools.rendering import build_cloud_variants as clouds


ASSET = "test-sky"
HDR_HEADER = b"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 2 +X 4\n"
HDR_A = HDR_HEADER + bytes((128, 64, 32, 131)) * 8
HDR_B = HDR_HEADER + bytes((32, 64, 128, 131)) * 8


def write_hdr(directory, data):
    source = directory / f"{ASSET}_4k.hdr"
    source.write_bytes(data)
    (directory / "files.json").write_text(json.dumps({"hdri": {"4k": {"hdr": {
        "size": len(data), "md5": hashlib.md5(data).hexdigest(),
    }}}}), encoding="utf-8")
    (directory / "info.json").write_text("{}", encoding="utf-8")
    return source


@pytest.fixture
def sky(tmp_path, monkeypatch):
    directory = tmp_path / ASSET
    directory.mkdir()
    monkeypatch.setattr(clouds, "RAW", tmp_path)
    return directory


@pytest.fixture
def conversions(monkeypatch):
    if shutil.which("magick") is None:
        pytest.skip("ImageMagick is required for offline HDR conversion")
    run = subprocess.run
    conversions = []

    def count_conversion(args, *positional, **kwargs):
        if args == clouds.HDR_TO_RGB:
            conversions.append(kwargs["input"])
        return run(args, *positional, **kwargs)

    monkeypatch.setattr(subprocess, "run", count_conversion)
    return conversions


def test_cache_follows_verified_hdr_and_conversion_options(sky, conversions, monkeypatch):
    assert len(HDR_A) == len(HDR_B)
    write_hdr(sky, HDR_A)
    # A same-size legacy cache cannot establish the provenance of these pixels.
    np.full((2, 4, 3), 9, dtype="<f4").tofile(sky / "linear_rgb.f32")
    rgb_a, _, _, sha_a = clouds.load_hdr_linear(ASSET)
    np.testing.assert_array_equal(clouds.load_hdr_linear(ASSET)[0], rgb_a)
    assert conversions == [HDR_A]
    assert np.all(rgb_a[..., 0] > rgb_a[..., 2])

    write_hdr(sky, HDR_B)
    rgb_b, _, _, sha_b = clouds.load_hdr_linear(ASSET)
    np.testing.assert_array_equal(clouds.load_hdr_linear(ASSET)[0], rgb_b)
    assert conversions == [HDR_A, HDR_B]
    assert np.all(rgb_b[..., 2] > rgb_b[..., 0])
    assert sha_a == hashlib.sha256(HDR_A).hexdigest()
    assert sha_b == hashlib.sha256(HDR_B).hexdigest()

    flags = clouds.HDR_TO_RGB
    monkeypatch.setattr(clouds, "HDR_TO_RGB", (flags[0], "-quiet", *flags[1:]))
    np.testing.assert_array_equal(clouds.load_hdr_linear(ASSET)[0], rgb_b)
    np.testing.assert_array_equal(clouds.load_hdr_linear(ASSET)[0], rgb_b)
    assert conversions == [HDR_A, HDR_B, HDR_B]


def test_conversion_reads_the_verified_snapshot(sky, conversions, monkeypatch):
    source = write_hdr(sky, HDR_A)
    identify = subprocess.check_output

    def replace_before_identify(*args, **kwargs):
        source.write_bytes(HDR_B)
        return identify(*args, **kwargs)

    monkeypatch.setattr(subprocess, "check_output", replace_before_identify)
    rgb, _, _, sha = clouds.load_hdr_linear(ASSET)
    assert sha == hashlib.sha256(HDR_A).hexdigest()
    assert conversions == [HDR_A]
    assert np.all(rgb[..., 0] > rgb[..., 2])
    with pytest.raises(ValueError, match="does not match Poly Haven metadata"):
        clouds.load_hdr_linear(ASSET)


def test_failed_conversion_leaves_no_cache_and_truncated_cache_is_rebuilt(sky, conversions, monkeypatch):
    write_hdr(sky, HDR_A)
    run = subprocess.run

    def fail_conversion(args, *positional, **kwargs):
        if args == clouds.HDR_TO_RGB:
            kwargs["stdout"].write(b"partial output")
            raise subprocess.CalledProcessError(1, args)
        return run(args, *positional, **kwargs)

    with monkeypatch.context() as patch:
        patch.setattr(subprocess, "run", fail_conversion)
        with pytest.raises(subprocess.CalledProcessError):
            clouds.load_hdr_linear(ASSET)
    assert sorted(path.name for path in sky.iterdir()) == [
        "files.json", "info.json", f"{ASSET}_4k.hdr",
    ]

    rgb = clouds.load_hdr_linear(ASSET)[0]
    cache, = sky.glob("linear_rgb-*.f32")
    cache.write_bytes(b"partial output")
    np.testing.assert_array_equal(clouds.load_hdr_linear(ASSET)[0], rgb)
    assert conversions == [HDR_A, HDR_A]
