"""Offline regression tests for the Build #12 reimport preflight."""
import importlib
import io
import json
import struct
import sys
from pathlib import Path
from unittest.mock import Mock

import pytest


ROUTE = Path("Data/Regions/knyszyn/route_start.json")
CHUNK = Path("Data/raw/derived/knyszyn/world/chunk_0_0.glb")
VALID_ROUTE = b'{"points_en": [[0, 0], [3, 4]], "maxspeed_kmh": [null, 50]}'
GLTF_JSON = b'{"asset":{"version":"2.0"}} '
GLB_HEADER = struct.Struct("<4sIII4s")
VALID_GLB = GLB_HEADER.pack(b"glTF", 2, GLB_HEADER.size + len(GLTF_JSON), len(GLTF_JSON), b"JSON") + GLTF_JSON
BIN_CHUNK = struct.pack("<I4s", 4, b"BIN\x00") + b"\xff" * 4


def glb_with_sections(sections):
    payload = GLTF_JSON.ljust(56)
    size = GLB_HEADER.size + len(payload) + len(sections)
    return GLB_HEADER.pack(b"glTF", 2, size, len(payload), b"JSON") + payload + sections


@pytest.fixture
def preflight(tmp_path, monkeypatch):
    monkeypatch.syspath_prepend(str(Path(__file__).resolve().parents[2] / "scripts"))
    script = importlib.import_module("build12-scope")
    monkeypatch.setattr(script, "ROOT", tmp_path)
    monkeypatch.setattr(script, "scope", lambda stage: {"regionIds": ["knyszyn"], "errors": []})
    monkeypatch.setattr(sys, "argv", ["build12-scope.py", "--mode", "reimport"])
    for path, content in ((ROUTE, VALID_ROUTE), (CHUNK, VALID_GLB)):
        dest = tmp_path / path
        dest.parent.mkdir(parents=True)
        dest.write_bytes(content)
    return script.main


def test_complete_pair_passes_and_is_read_only(preflight, tmp_path, capsys):
    assert preflight() == 0
    result = capsys.readouterr()
    assert json.loads(result.out)["regionIds"] == ["knyszyn"]
    assert not result.err
    assert (tmp_path / ROUTE).read_bytes() == VALID_ROUTE
    assert (tmp_path / CHUNK).read_bytes() == VALID_GLB


def test_json_decode_stops_before_binary_chunk(preflight, tmp_path, capsys):
    (tmp_path / CHUNK).write_bytes(glb_with_sections(BIN_CHUNK))
    assert preflight() == 0
    assert not capsys.readouterr().err


def test_reads_later_headers_without_reading_section_contents(preflight):
    extension = struct.pack("<I4s", 4, b"EXT1") + b"\x00" * 4
    content = glb_with_sections(BIN_CHUNK + extension)
    stream = io.BytesIO(content)
    read = Mock(wraps=stream.read)
    stream.read = read
    path = Mock()
    path.open.return_value = stream

    importlib.import_module("build12-scope").check_glb_header(path)

    path.open.assert_called_once_with("rb", buffering=0)
    assert [call.args[0] for call in read.call_args_list] == [20, 56, 8, 8]


@pytest.mark.parametrize("path,content,diagnostic", [
    pytest.param(ROUTE, b"", "pusty plik", id="empty-route"),
    pytest.param(ROUTE, b"{", "JSON", id="malformed-json"),
    pytest.param(ROUTE, b"{}", "points_en", id="missing-points"),
    pytest.param(ROUTE, b'{"points_en": [[0, 0]]}', "points_en", id="single-point"),
    pytest.param(ROUTE, b'{"points_en": [[0, 0], [NaN, 1]]}', "points_en", id="nonfinite-point"),
    pytest.param(ROUTE, b'{"points_en": [[0, 0], [false, 1]]}', "points_en", id="boolean-coordinate"),
    pytest.param(ROUTE, b'{"points_en": [[0, 0], [0, 0]]}', "points_en", id="zero-distance"),
    pytest.param(ROUTE, b'{"points_en": [[0, 0], [3, 4]]}', "maxspeed_kmh", id="missing-speed-list"),
    pytest.param(ROUTE, VALID_ROUTE.replace(b"50", b"1e999"), "maxspeed_kmh[1]", id="nonfinite-speed"),
    pytest.param(CHUNK, b"", "pusty plik", id="empty-glb"),
    pytest.param(CHUNK, VALID_GLB[:11], "nagłówek", id="truncated-header"),
    pytest.param(CHUNK, VALID_GLB[:-1], "długość", id="truncated-payload"),
    pytest.param(CHUNK, VALID_GLB[:GLB_HEADER.size] + b"!" * len(GLTF_JSON),
                 "wadliwy JSON", id="malformed-glb-json-same-size"),
    pytest.param(CHUNK, VALID_GLB.replace(b"2.0", b"2.\xff"), "UTF-8", id="invalid-glb-utf8"),
    pytest.param(CHUNK, VALID_GLB.replace(b'"2.0"', b'NaN  '), "wadliwy JSON", id="non-json-nan"),
    pytest.param(CHUNK, VALID_GLB[:GLB_HEADER.size] + b"[]".ljust(len(GLTF_JSON)),
                 "obiektu JSON", id="non-object-glb-json"),
    pytest.param(CHUNK, b"abcd" + VALID_GLB[4:], "GLB 2.0", id="bad-magic"),
    pytest.param(CHUNK, VALID_GLB[:4] + struct.pack("<I", 1) + VALID_GLB[8:], "GLB 2.0", id="bad-version"),
    pytest.param(CHUNK, VALID_GLB[:12] + struct.pack("<I", len(VALID_GLB)) + VALID_GLB[16:],
                 "sekcja JSON", id="oversized-json-chunk"),
    pytest.param(CHUNK, glb_with_sections(struct.pack("<I", 8) + BIN_CHUNK[4:]),
                 "8 B, dostępne 4 B", id="bin-declares-8-has-4"),
    pytest.param(CHUNK, glb_with_sections(BIN_CHUNK[:4]),
                 "ucięty nagłówek sekcji GLB", id="incomplete-bin-header"),
    pytest.param(CHUNK, glb_with_sections(BIN_CHUNK + struct.pack("<I4s", 4, b"EXT1")),
                 "4 B, dostępne 0 B", id="oversized-extension-after-bin"),
])
def test_corrupt_input_fails_with_path(preflight, tmp_path, capsys, path, content, diagnostic):
    (tmp_path / path).write_bytes(content)
    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert path.as_posix() in result.err
    assert diagnostic in result.err
    assert (tmp_path / path).read_bytes() == content


def test_reports_both_empty_files_in_one_pass(preflight, tmp_path, capsys):
    for path in (ROUTE, CHUNK):
        (tmp_path / path).write_bytes(b"")
    assert preflight() == 1
    assert capsys.readouterr().err.splitlines() == [
        f"Nieprawidłowe wejście importu: {path.as_posix()}: pusty plik" for path in (ROUTE, CHUNK)
    ]


def test_empty_speed_list_uses_importer_fallback(preflight, tmp_path):
    (tmp_path / ROUTE).write_bytes(VALID_ROUTE.replace(b"[null, 50]", b"[]"))
    assert preflight() == 0


@pytest.mark.parametrize("limits", [[50], [None, 50, 70]], ids=["short", "long"])
def test_nonempty_speed_list_must_match_point_count(preflight, tmp_path, capsys, limits):
    route = json.loads(VALID_ROUTE)
    route["maxspeed_kmh"] = limits
    (tmp_path / ROUTE).write_text(json.dumps(route), encoding="utf-8")

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert ROUTE.as_posix() in result.err
    assert f"maxspeed_kmh={len(limits)}" in result.err
    assert f"points_en={len(route['points_en'])}" in result.err


def test_reports_missing_files(preflight, tmp_path, capsys):
    for path in (ROUTE, CHUNK):
        (tmp_path / path).unlink()
    assert preflight() == 1
    assert capsys.readouterr().err.splitlines() == [
        f"Brak wejścia importu: {path.as_posix()}" for path in (ROUTE, CHUNK)
    ]
