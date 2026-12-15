"""Próby syntetyczne WORKING_VALUE. Uruchom jako skrypt, aby zapisać parę."""
import json
from pathlib import Path
import struct
import sys

import pytest

from tools.tilelab.wave25_b616 import compare


def sample(folder, duplicate=False):
    scene = folder / "WORKING_VALUE.glb"
    tile = scene.with_suffix(".ktl")
    doc = {
        "asset": {"version": "2.0"},
        "nodes": [{"mesh": i, "extras": {"id": key}} for i, key in
                  [(0, "a"), (1, "b"), (1, "c"), (2, "a" if duplicate else "d")]],
        "meshes": [{"primitives": [{"attributes": {"POSITION": i}}]} for i in range(3)],
        "accessors": [{"bufferView": i, "componentType": 5126, "type": "VEC3",
                       "count": 3, "min": [0]*3, "max": [0]*3} for i in range(3)],
        "bufferViews": [{"buffer": 0, "byteOffset": p, "byteLength": 36}
                        for p in (0, 24, 60)],
        "buffers": [{"byteLength": 97}],
    }
    raw = json.dumps(doc).encode()
    raw += b" " * (-len(raw) % 4)
    chunks = struct.pack("<I4s", len(raw), b"JSON") + raw
    chunks += struct.pack("<I4s", 100, b"BIN\0") + bytes(100)
    scene.write_bytes(struct.pack("<4sII", b"glTF", 2, 12 + len(chunks)) + chunks)
    tile.write_bytes(
        struct.pack("<4sI4H", b"KTL1", 1, 0, 1, 640, 2) + bytes(12)
        + (bytes([8]) + bytes(162)) * 1023 + bytes([2]) + bytes(2178)
        + struct.pack("<I", 2) + bytes(30)
        + struct.pack("<IBBBH", 1, 0, 0, 3, 1) + b"oak" + bytes(10 + 72))
    return scene, tile


IDS = {"houses:0": "a", "houses:1": "d"}


def test_balance_shared_overlap(tmp_path):
    a, b = sample(tmp_path)
    rows = compare(a, b, IDS)
    assert sum(x for _, x, _, _ in rows) == a.stat().st_size
    assert sum(y for _, _, y, _ in rows) == b.stat().st_size
    assert all(x - y == z for _, x, y, z in rows)
    assert rows == sorted(rows, key=lambda row: -abs(row[3]))
    values = {k: (x, y) for k, x, y, _ in rows}
    assert values["shared/geometry"] == (36, 0)
    assert values["object/a"] == (24, 15)
    assert values["object/d"] == (36, 15)
    assert values["unassigned/bin"] == (1, 0)
    assert values["alignment"][0] >= 3
    assert values["shared/models"] == (0, 3)
    assert values["header"] == (28, 1053)


def test_no_guess(tmp_path):
    pair = sample(tmp_path, True)
    for ids in (None, {"houses:0": "a", "houses:1": "a"}):
        rows = compare(*pair, ids)
        assert not any(k.startswith("object/") for k, *_ in rows)
        assert ("unassigned/houses", 0, 30, -30) in rows


@pytest.mark.parametrize("side", [0, 1])
def test_short_and_missing(tmp_path, side):
    pair = sample(tmp_path)
    path = pair[side]
    path.write_bytes(path.read_bytes()[:-1])
    with pytest.raises(ValueError):
        compare(*pair)
    path.unlink()
    with pytest.raises(FileNotFoundError):
        compare(*pair)


def test_wrong_tile(tmp_path):
    a, b = sample(tmp_path)
    with pytest.raises(ValueError):
        compare(a, b.with_stem("other"))


if __name__ == "__main__":
    folder = Path(sys.argv[1])
    folder.mkdir(parents=True, exist_ok=True)
    sample(folder)
    (folder / "ids.json").write_text(json.dumps(IDS), encoding="utf8")
