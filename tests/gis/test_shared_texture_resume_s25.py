"""Offline checks for shared world-texture import before the 81-region pass.

Mirrors RegionImporter.SharedTexture keying and the resume guard. Does not start Unity.
"""
from __future__ import annotations

import base64
import hashlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
IMPORTER = ROOT / "game/Assets/_Project/World/Import/RegionImporter.cs"


def shared_key(settings: str, data: bytes) -> str:
    digest = hashlib.sha256(settings.encode("utf-8") + b"\0" + data).digest()
    return base64.b64encode(digest).decode("ascii").rstrip("=").replace("+", "-").replace("/", "_")


def test_same_sign_name_different_bytes_get_different_shared_keys() -> None:
    a = ROOT / "Data/raw/derived/bialystok-porosly/signs/E-2_27981.png"
    b = ROOT / "Data/raw/derived/dw669-starosielce/signs/E-2_27981.png"
    assert a.is_file() and b.is_file()
    settings = "instance|True|False|False"
    key_a = shared_key(settings, a.read_bytes())
    key_b = shared_key(settings, b.read_bytes())
    assert a.read_bytes() != b.read_bytes()
    assert key_a != key_b
    assert len(key_a) == 43 and len(key_b) == 43
    dst_a = f"Assets/_Generated/World/_Shared/{key_a}/Textures/E-2_27981.png"
    dst_b = f"Assets/_Generated/World/_Shared/{key_b}/Textures/E-2_27981.png"
    assert dst_a != dst_b


def test_shared_texture_reimports_when_meta_is_missing() -> None:
    src = IMPORTER.read_text(encoding="utf-8")
    start = src.index("internal static string SharedTexture")
    end = src.index("public static readonly string[] Tiers", start)
    body = src[start:end]
    assert 'full + ".meta"' in body
    assert "AssetImporter.GetAtPath(dst) == null" in body
    assert "AssetDatabase.ImportAsset" in body
    # Matching bytes alone must not skip the importer.
    assert "unimported" in body
