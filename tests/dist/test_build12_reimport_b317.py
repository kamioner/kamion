"""Offline regression tests for the Build #12 reimport preflight."""
import importlib
import io
import json
import shutil
import struct
import sys
from pathlib import Path
from unittest.mock import Mock

import pytest


ROUTE = Path("Data/Regions/knyszyn/route_start.json")
CHUNK = Path("Data/raw/derived/knyszyn/world/chunk_0_0.glb")
SECOND_HIGH = CHUNK.with_name("manifest-selected.glb")
MANIFEST = Path("Data/Regions/knyszyn/generated/world_manifest.json")
LOW = CHUNK.with_name("chunk_0_0.low.glb")
SECOND_LOW = CHUNK.with_name("manifest-selected.low.glb")
INSTANCES = CHUNK.with_name("instances_0_0.json")
SECOND_INSTANCES = CHUNK.with_name("manifest-selected.instances.json")
VALID_INSTANCES = b'{"instances":[{"p":"lamp","e":1,"n":2,"z":0}]}'
EMPTY_INSTANCES = b'{"instances": []}'
VALID_ROUTE = b'{"points_en": [[0, 0], [3, 4]], "maxspeed_kmh": [null, 50]}'
GLTF_JSON = b'{"asset":{"version":"2.0"}} '
GLB_HEADER = struct.Struct("<4sIII4s")
VALID_GLB = GLB_HEADER.pack(b"glTF", 2, GLB_HEADER.size + len(GLTF_JSON), len(GLTF_JSON), b"JSON") + GLTF_JSON
BIN_CHUNK = struct.pack("<I4s", 4, b"BIN\x00") + b"\xff" * 4


def glb_with_sections(sections, payload=GLTF_JSON.ljust(56)):
    payload += b" " * (-len(payload) % 4)
    size = GLB_HEADER.size + len(payload) + len(sections)
    return GLB_HEADER.pack(b"glTF", 2, size, len(payload), b"JSON") + payload + sections


def glb_with_buffer(buffer, bin_size, **metadata):
    payload = json.dumps({"asset": {"version": "2.0"}, "buffers": [buffer], **metadata}).encode("utf-8")
    sections = b"" if bin_size is None else struct.pack("<I4s", bin_size, b"BIN\x00") + bytes(bin_size)
    return glb_with_sections(sections, payload)


@pytest.fixture
def preflight(tmp_path, monkeypatch):
    monkeypatch.syspath_prepend(str(Path(__file__).resolve().parents[2] / "scripts"))
    script = importlib.import_module("build12-scope")
    monkeypatch.setattr(script, "ROOT", tmp_path)
    monkeypatch.setattr(script, "scope", lambda stage: {"regionIds": ["knyszyn"], "errors": []})
    monkeypatch.setattr(sys, "argv", ["build12-scope.py", "--mode", "reimport"])
    manifest = {"chunks": [
        {"id": "0_0", "file": CHUNK.as_posix(), "low": {"file": LOW.as_posix()},
         "instances": {"file": INSTANCES.as_posix()}},
        {"id": "1_0", "file": f"old\\world\\{SECOND_HIGH.name}",
         "low": {"file": f"old\\world\\{SECOND_LOW.name}"},
         "instances": {"file": f"old\\world\\{SECOND_INSTANCES.name}"}},
    ]}
    for path, content in ((ROUTE, VALID_ROUTE), (CHUNK, VALID_GLB), (MANIFEST, json.dumps(manifest).encode()),
                          (SECOND_HIGH, VALID_GLB), (LOW, VALID_GLB), (SECOND_LOW, VALID_GLB),
                          (INSTANCES, VALID_INSTANCES), (SECOND_INSTANCES, EMPTY_INSTANCES)):
        dest = tmp_path / path
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(content)
    return script.main


def test_complete_pair_passes_and_is_read_only(preflight, tmp_path, capsys):
    assert preflight() == 0
    result = capsys.readouterr()
    assert json.loads(result.out)["regionIds"] == ["knyszyn"]
    assert not result.err
    assert (tmp_path / ROUTE).read_bytes() == VALID_ROUTE
    assert (tmp_path / CHUNK).read_bytes() == VALID_GLB
    assert (tmp_path / SECOND_HIGH).read_bytes() == VALID_GLB
    assert (tmp_path / LOW).read_bytes() == VALID_GLB
    assert (tmp_path / SECOND_LOW).read_bytes() == VALID_GLB
    assert (tmp_path / INSTANCES).read_bytes() == VALID_INSTANCES
    assert (tmp_path / SECOND_INSTANCES).read_bytes() == EMPTY_INSTANCES


@pytest.mark.parametrize("first,second", [
    pytest.param("0_0", "0_0", id="duplicate"),
    pytest.param("West_0", "west_0", id="case-only"),
])
def test_chunk_id_collision_in_one_tile(preflight, tmp_path, capsys, first, second):
    manifest_path = tmp_path / MANIFEST
    manifest = json.loads(manifest_path.read_bytes())
    manifest["chunks"][0]["id"] = first
    manifest["chunks"][1]["id"] = second
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert len(result.err.splitlines()) == 1
    for detail in ("kafla knyszyn", MANIFEST.as_posix(), "chunks[0].id", "chunks[1].id",
                   repr(first), repr(second)):
        assert detail in result.err


def test_chunk_ids_can_repeat_across_tiles(preflight, tmp_path, monkeypatch, capsys):
    for directory in ("Data/Regions", "Data/raw/derived"):
        shutil.copytree(tmp_path / directory / "knyszyn", tmp_path / directory / "knyszyn-w")
    script = sys.modules[preflight.__module__]
    monkeypatch.setattr(script, "scope", lambda stage: {
        "regionIds": ["knyszyn", "knyszyn-w"], "errors": [],
    })

    assert preflight() == 0
    result = capsys.readouterr()
    assert json.loads(result.out)["regionIds"] == ["knyszyn", "knyszyn-w"]
    assert not result.err


def test_chunk_id_collision_does_not_hide_missing_inputs(preflight, tmp_path, capsys):
    manifest_path = tmp_path / MANIFEST
    manifest = json.loads(manifest_path.read_bytes())
    manifest["chunks"][1]["id"] = manifest["chunks"][0]["id"]
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    for path in (SECOND_HIGH, SECOND_LOW, SECOND_INSTANCES):
        (tmp_path / path).unlink()

    assert preflight() == 1
    result = capsys.readouterr()
    assert len(result.err.splitlines()) == 4
    assert "chunks[0].id" in result.err and "chunks[1].id" in result.err
    for label, path in (("High", SECOND_HIGH), ("Low", SECOND_LOW), ("instancje", SECOND_INSTANCES)):
        assert f"kafel knyszyn, chunk 0_0, {label}: {path.as_posix()}" in result.err


@pytest.mark.parametrize("content,diagnostic", [
    pytest.param(None, "Brak wejścia importu", id="missing"),
    pytest.param(b"", "pusty plik", id="empty"),
    pytest.param(b'{"instances": [', "wadliwy JSON (wiersz 1, kolumna 16)", id="truncated"),
    pytest.param(b'{"instances": {}}', "instances: oczekiwano listy", id="object-instead-of-list"),
    pytest.param(b'{}', "instances: oczekiwano listy", id="missing-list"),
    pytest.param(b'[]', "instances: oczekiwano listy", id="not-a-document-object"),
    pytest.param(b'{"instances":[NaN]}', "niedozwolona stała NaN", id="not-json"),
    pytest.param(b'{"instances":[],"chunk":"\xff"}', "utf-8", id="invalid-utf8"),
])
def test_second_manifest_instances_are_required(preflight, tmp_path, capsys, content, diagnostic):
    path = tmp_path / SECOND_INSTANCES
    if content is None:
        path.unlink()
    else:
        path.write_bytes(content)

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert f"kafel knyszyn, chunk 1_0, instancje: {SECOND_INSTANCES.as_posix()}" in result.err
    assert diagnostic in result.err
    if content is None:
        assert not path.exists()
    else:
        assert path.read_bytes() == content


@pytest.mark.parametrize("record,field", [
    pytest.param("null", "", id="null-record"),
    pytest.param("42", "", id="numeric-record"),
    pytest.param("[]", "", id="array-record"),
    pytest.param("{}", ".p", id="missing-prototype"),
    pytest.param('{"p":null}', ".p", id="null-prototype"),
    pytest.param('{"p":17}', ".p", id="numeric-prototype"),
    pytest.param('{"p":"  "}', ".p", id="blank-prototype"),
    pytest.param('{"p":"lamp","e":"blad"}', ".e", id="invalid-east"),
    pytest.param('{"p":"lamp","n":[]}', ".n", id="invalid-north"),
    pytest.param('{"p":"lamp","z":{}}', ".z", id="invalid-height"),
    pytest.param('{"p":"lamp","yaw":"NaN"}', ".yaw", id="nonfinite-yaw"),
    pytest.param('{"p":"lamp","e":1e999}', ".e", id="double-overflow"),
    pytest.param('{"p":"lamp","e":-1e39}', ".e", id="float-overflow"),
    pytest.param('{"p":"lamp","n":"1_000"}', ".n", id="python-only-number"),
])
def test_invalid_instance_record_in_second_chunk(preflight, tmp_path, capsys, record, field):
    content = f'{{"instances":[{{"p":"lamp"}},{record}]}}'.encode()
    path = tmp_path / SECOND_INSTANCES
    path.write_bytes(content)
    (tmp_path / LOW).unlink()

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    errors = result.err.splitlines()
    assert len(errors) == 2
    assert f"kafel knyszyn, chunk 0_0, Low: {LOW.as_posix()}" in errors[0]
    assert (f"kafel knyszyn, chunk 1_0, instancje: {SECOND_INSTANCES.as_posix()}: instances[1]{field}: "
            in errors[1])
    assert path.read_bytes() == content


def test_instance_record_accepts_importer_numeric_conversions(preflight, tmp_path, capsys):
    path = tmp_path / SECOND_INSTANCES
    path.write_bytes(b'{"instances":[{"p":"lamp"},{"p":"tree_oak","e":" -1,234.5e+1 ",'
                     b'"n":null,"z":true,"yaw":".125"},{"p":"lamp","e":3.4028235e38}]}')

    assert preflight() == 0
    assert not capsys.readouterr().err


def test_requires_instances_filename_and_reports_other_inputs(preflight, tmp_path, capsys):
    manifest_path = tmp_path / MANIFEST
    manifest = json.loads(manifest_path.read_bytes())
    del manifest["chunks"][1]["instances"]["file"]
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    for path in (ROUTE, CHUNK, SECOND_LOW, INSTANCES):
        (tmp_path / path).unlink()

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert len(result.err.splitlines()) == 5
    for path in (ROUTE, CHUNK, SECOND_LOW, INSTANCES, MANIFEST):
        assert path.as_posix() in result.err
    assert "kafel knyszyn, chunk 1_0, instancje:" in result.err
    assert "chunks[1].instances.file" in result.err


def test_manifest_can_rename_first_high(preflight, tmp_path, capsys):
    manifest_path = tmp_path / MANIFEST
    manifest = json.loads(manifest_path.read_bytes())
    renamed_file = CHUNK.with_name("first-high.glb")
    (tmp_path / CHUNK).rename(tmp_path / renamed_file)
    manifest["chunks"][0]["file"] = renamed_file.as_posix()
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")

    assert preflight() == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize("content,diagnostic", [
    pytest.param(None, "Brak wejścia importu", id="missing"),
    pytest.param(b"", "pusty plik", id="empty"),
    pytest.param(
        glb_with_buffer({"byteLength": 4}, 4,
                        accessors=[{"bufferView": 1}], bufferViews=[{"buffer": 0, "byteLength": 4}]),
        "accessors[0].bufferView=1", id="invalid-accessor",
    ),
])
def test_second_manifest_high_is_required_and_validated(preflight, tmp_path, capsys, content, diagnostic):
    if content is None:
        (tmp_path / SECOND_HIGH).unlink()
    else:
        (tmp_path / SECOND_HIGH).write_bytes(content)

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert f"kafel knyszyn, chunk 1_0, High: {SECOND_HIGH.as_posix()}" in result.err
    assert diagnostic in result.err


def test_second_high_requires_filename_and_still_checks_low(preflight, tmp_path, capsys):
    manifest_path = tmp_path / MANIFEST
    manifest = json.loads(manifest_path.read_bytes())
    del manifest["chunks"][1]["file"]
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    (tmp_path / SECOND_LOW).unlink()

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert f"kafel knyszyn, chunk 1_0, High: {MANIFEST.as_posix()}: chunks[1].file" in result.err
    assert f"kafel knyszyn, chunk 1_0, Low: {SECOND_LOW.as_posix()}" in result.err


@pytest.mark.parametrize("path,chunk_id,content,diagnostic", [
    pytest.param(LOW, "0_0", None, "Brak wejścia importu", id="missing-low"),
    pytest.param(LOW, "0_0", b"", "pusty plik", id="empty-low"),
    pytest.param(
        SECOND_LOW, "1_0",
        glb_with_buffer({"byteLength": 4}, 4,
                        accessors=[{"bufferView": 1}], bufferViews=[{"buffer": 0, "byteLength": 4}]),
        "accessors[0].bufferView=1", id="invalid-second-low",
    ),
])
def test_manifest_low_glbs_are_required_and_validated(preflight, tmp_path, capsys,
                                                      path, chunk_id, content, diagnostic):
    if content is None:
        (tmp_path / path).unlink()
    else:
        (tmp_path / path).write_bytes(content)

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert f"kafel knyszyn, chunk {chunk_id}, Low" in result.err
    assert path.as_posix() in result.err
    assert diagnostic in result.err


@pytest.mark.parametrize("content,diagnostic", [
    pytest.param(None, "Brak manifestu", id="missing"),
    pytest.param(b"{", "Nieprawidłowy manifest", id="malformed"),
    pytest.param(b'{"chunks":[]}', "chunks musi być niepustą listą", id="empty-chunks"),
    pytest.param(b'{"chunks":[{}]}', "chunks[0].id", id="missing-id"),
    pytest.param(b'{"chunks":[{"id":"0_0"}]}', "chunk 0_0, Low", id="missing-low-entry"),
])
def test_manifest_is_required_for_reimport(preflight, tmp_path, capsys, content, diagnostic):
    if content is None:
        (tmp_path / MANIFEST).unlink()
    else:
        (tmp_path / MANIFEST).write_bytes(content)

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert MANIFEST.as_posix() in result.err
    assert diagnostic in result.err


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


@pytest.mark.parametrize("buffer,bin_size", [
    pytest.param({"byteLength": 36}, 36, id="equal-lengths"),
    pytest.param({"byteLength": 37}, 40, id="three-padding-bytes"),
    pytest.param({"byteLength": 40, "uri": "external.bin"}, None, id="external-uri"),
])
def test_valid_buffer_in_reimport(preflight, tmp_path, capsys, buffer, bin_size):
    (tmp_path / CHUNK).write_bytes(glb_with_buffer(buffer, bin_size))

    assert preflight() == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize("byte_length,bin_size,diagnostics", [
    pytest.param(40, 36, ("byteLength=40 B", "BIN=36 B"), id="bin-too-short"),
    pytest.param(36, None, ("byteLength=36 B", "brak sekcji BIN"), id="missing-bin"),
    pytest.param(36, 40, ("byteLength=36 B", "BIN=40 B"), id="excess-padding"),
    pytest.param(True, 36, ("byteLength=True", "dodatniej liczby całkowitej"), id="boolean-length"),
])
def test_invalid_embedded_buffer_in_reimport(
    preflight, tmp_path, capsys, byte_length, bin_size, diagnostics
):
    content = glb_with_buffer({"byteLength": byte_length}, bin_size)
    (tmp_path / CHUNK).write_bytes(content)

    assert preflight() == 1
    result = capsys.readouterr()
    assert not result.out
    assert CHUNK.as_posix() in result.err
    assert all(diagnostic in result.err for diagnostic in diagnostics)
    assert (tmp_path / CHUNK).read_bytes() == content


@pytest.mark.parametrize("view,byte_length,bin_size,diagnostic", [
    pytest.param({"byteOffset": 0, "byteLength": 36}, 36, 36, None, id="whole-buffer"),
    pytest.param({"byteLength": 36}, 36, 36, None, id="default-offset"),
    pytest.param({"byteOffset": 4, "byteLength": 36}, 40, 40, None, id="ends-at-boundary"),
    pytest.param({"byteOffset": 4, "byteLength": 40}, 36, 36, "zakres [4, 44) B", id="past-bin"),
    pytest.param({"byteOffset": 4, "byteLength": 36}, 37, 40, "zakres [4, 40) B", id="into-bin-padding"),
    pytest.param({"byteOffset": -4, "byteLength": 36}, 36, 36, ".byteOffset=-4", id="negative-offset"),
    pytest.param({"byteOffset": True, "byteLength": 36}, 36, 36, ".byteOffset=True", id="boolean-offset"),
    pytest.param({"byteLength": 0}, 36, 36, ".byteLength=0", id="empty-view"),
    pytest.param({"byteLength": "36"}, 36, 36, ".byteLength='36'", id="string-length"),
])
def test_embedded_buffer_view_in_reimport(
    preflight, tmp_path, capsys, view, byte_length, bin_size, diagnostic
):
    content = glb_with_buffer({"byteLength": byte_length}, bin_size, bufferViews=[{"buffer": 0, **view}])
    (tmp_path / CHUNK).write_bytes(content)

    assert preflight() == (1 if diagnostic else 0)
    result = capsys.readouterr()
    if diagnostic:
        assert not result.out
        assert CHUNK.as_posix() in result.err
        assert "bufferViews[0]" in result.err
        assert diagnostic in result.err
        if diagnostic.startswith("zakres"):
            assert f"buffers[0].byteLength={byte_length} B" in result.err
    else:
        assert not result.err
    assert (tmp_path / CHUNK).read_bytes() == content


def test_checks_later_views_of_embedded_buffer(preflight, tmp_path, capsys):
    views = [{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 4}]
    (tmp_path / CHUNK).write_bytes(glb_with_buffer({"byteLength": 36}, 36, bufferViews=views))

    assert preflight() == 1
    assert "bufferViews[1]: zakres [36, 40) B" in capsys.readouterr().err


def test_view_of_external_buffer_keeps_existing_behavior(preflight, tmp_path, capsys):
    buffer = {"byteLength": 36, "uri": "external.bin"}
    views = [{"buffer": 0, "byteOffset": 4, "byteLength": 40}]
    (tmp_path / CHUNK).write_bytes(glb_with_buffer(buffer, None, bufferViews=views))

    assert preflight() == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize("view,accessor,bin_size,diagnostic", [
    pytest.param(
        {"byteOffset": 8, "byteLength": 36}, {"count": 3},
        44, None, id="packed-exact-fit",
    ),
    pytest.param(
        {"byteOffset": 8, "byteLength": 36}, {"count": 4},
        44, "zakres [8, 56) B poza bufferViews[0] [8, 44) B", id="past-bin",
    ),
    pytest.param(
        {"byteOffset": 8, "byteLength": 36}, {"count": 4},
        56, "zakres [8, 56) B poza bufferViews[0] [8, 44) B", id="into-next-view",
    ),
    pytest.param(
        {"byteLength": 48, "byteStride": 16}, {"byteOffset": 4, "count": 3},
        48, None, id="stride-exact-fit",
    ),
    pytest.param(
        {"byteLength": 48, "byteStride": 16}, {"byteOffset": 8, "count": 3},
        52, "zakres [8, 52) B poza bufferViews[0] [0, 48) B", id="stride-overrun",
    ),
    pytest.param(
        {"byteLength": 23}, {"componentType": 5121, "type": "MAT3", "count": 2},
        24, None, id="matrix-without-final-padding",
    ),
    pytest.param(
        {"byteLength": 22}, {"componentType": 5121, "type": "MAT3", "count": 2},
        24, "zakres [0, 23) B poza bufferViews[0] [0, 22) B", id="matrix-overrun",
    ),
])
def test_embedded_accessor_range_in_reimport(preflight, tmp_path, capsys, view, accessor, bin_size, diagnostic):
    views = [{"buffer": 0, **view}]
    view_end = view.get("byteOffset", 0) + view["byteLength"]
    if view_end % 4 == 0 and bin_size > view_end:
        views.append({"buffer": 0, "byteOffset": view_end, "byteLength": bin_size - view_end})
    accessors = [{"bufferView": 0, "componentType": 5126, "type": "VEC3", **accessor}]
    content = glb_with_buffer({"byteLength": bin_size}, bin_size, bufferViews=views, accessors=accessors)
    (tmp_path / CHUNK).write_bytes(content)

    assert preflight() == (1 if diagnostic else 0)
    result = capsys.readouterr()
    if diagnostic:
        assert not result.out
        assert CHUNK.as_posix() in result.err
        assert f"accessors[0]: {diagnostic}" in result.err
    else:
        assert not result.err
    assert (tmp_path / CHUNK).read_bytes() == content


@pytest.mark.parametrize("stride,view_length", [
    pytest.param(8, 36, id="overlapping-positions"),
    pytest.param(12, 36, id="stride-equals-element"),
    pytest.param(16, 44, id="stride-with-padding"),
])
def test_embedded_accessor_stride_in_reimport(preflight, tmp_path, capsys, stride, view_length):
    views = [{"buffer": 0, "byteLength": view_length, "byteStride": stride, "target": 34962}]
    accessors = [{"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3}]
    (tmp_path / CHUNK).write_bytes(
        glb_with_buffer({"byteLength": view_length}, view_length, bufferViews=views, accessors=accessors)
    )

    code = preflight()
    result = capsys.readouterr()
    if stride == 8:
        assert code == 1
        assert not result.out
        assert CHUNK.as_posix() in result.err
        assert "accessors[0] / bufferViews[0]" in result.err
        assert "byteStride=8 B" in result.err
        assert "rozmiar elementu 12 B" in result.err
    else:
        assert code == 0
        assert not result.err


@pytest.mark.parametrize("reference,view_count", [
    pytest.param(0, 1, id="valid-zero"),
    pytest.param(1, 1, id="past-last-view"),
    pytest.param(-1, 1, id="negative"),
    pytest.param("0", 1, id="string"),
    pytest.param(False, 1, id="boolean"),
    pytest.param(None, 1, id="null"),
    pytest.param(0, 0, id="missing-view-table"),
])
def test_buffer_view_reference_in_reimport(preflight, tmp_path, capsys, reference, view_count):
    accessor = {"bufferView": reference, "componentType": 5126, "type": "VEC3", "count": 3}
    metadata = {"bufferViews": [{"buffer": 0, "byteLength": 36}]} if view_count else {}
    content = glb_with_buffer({"byteLength": 36}, 36, accessors=[accessor], **metadata)
    (tmp_path / CHUNK).write_bytes(content)

    code = preflight()
    result = capsys.readouterr()
    if type(reference) is int and 0 <= reference < view_count:
        assert code == 0
        assert not result.err
    else:
        assert code == 1
        assert not result.out
        assert CHUNK.as_posix() in result.err
        assert f"accessors[0].bufferView={reference!r}" in result.err
        assert f"liczba widoków: {view_count}" in result.err
    assert (tmp_path / CHUNK).read_bytes() == content


@pytest.mark.parametrize("sparse", [False, True], ids=["zero-filled", "sparse"])
def test_accessor_without_buffer_view_keeps_existing_behavior(preflight, tmp_path, capsys, sparse):
    views = [{"buffer": 0, "byteLength": 1}, {"buffer": 0, "byteOffset": 4, "byteLength": 12}]
    accessor = {"componentType": 5126, "type": "VEC3", "count": 3}
    if sparse:
        accessor["sparse"] = {
            "count": 1, "indices": {"bufferView": 0, "componentType": 5121},
            "values": {"bufferView": 1},
        }
    (tmp_path / CHUNK).write_bytes(
        glb_with_buffer({"byteLength": 16}, 16, bufferViews=views, accessors=[accessor])
    )

    assert preflight() == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize("tier,path", [("High", CHUNK), ("Low", LOW)])
@pytest.mark.parametrize("attributes,diagnostic", [
    pytest.param({"POSITION": 0}, None, id="valid"),
    pytest.param({"POSITION": 2}, "=2", id="past-end"),
    pytest.param({"POSITION": -1}, "=-1", id="negative"),
    pytest.param({"POSITION": "0"}, "='0'", id="string"),
    pytest.param({"POSITION": False}, "=False", id="boolean"),
    pytest.param({}, "=None", id="missing-position"),
    pytest.param(None, "=None", id="missing-attributes"),
])
def test_mesh_primitive_position_in_reimport(preflight, tmp_path, capsys, tier, path, attributes, diagnostic):
    views = [{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 6}]
    accessors = [
        {"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3},
        {"bufferView": 1, "componentType": 5123, "type": "SCALAR", "count": 3},
    ]
    valid_primitive = {"attributes": {"POSITION": 0}, "indices": 1}
    primitive = {"indices": 1}
    if attributes is not None:
        primitive["attributes"] = attributes
    content = glb_with_buffer(
        {"byteLength": 42}, 44, bufferViews=views, accessors=accessors,
        meshes=[
            {"primitives": [{"attributes": {"POSITION": 2}}]},  # Unreferenced.
            {"primitives": [valid_primitive, primitive]},
        ],
        # GlbReader visits all nodes, including ones outside the selected scene.
        nodes=[{}, {"mesh": 1}, {"mesh": 1}], scenes=[{"nodes": [0]}], scene=0,
    )
    (tmp_path / path).write_bytes(content)

    code = preflight()
    result = capsys.readouterr()
    if diagnostic is None:
        assert code == 0
        assert not result.err
    else:
        assert code == 1
        assert not result.out
        assert len(result.err.splitlines()) == 1
        assert f"kafel knyszyn, chunk 0_0, {tier}: {path.as_posix()}" in result.err
        assert f"meshes[1].primitives[1].attributes.POSITION{diagnostic}" in result.err
        assert "liczba akcesorów: 2" in result.err
    assert (tmp_path / path).read_bytes() == content


@pytest.mark.parametrize("tier,path", [("High", SECOND_HIGH), ("Low", SECOND_LOW)])
@pytest.mark.parametrize("fields,accepted", [
    pytest.param({}, True, id="absent"),
    pytest.param({"mode": None}, True, id="null"),
    pytest.param({"mode": 4}, True, id="triangles"),
    pytest.param({"mode": 0}, False, id="points"),
    pytest.param({"mode": 1}, False, id="lines"),
    pytest.param({"mode": 2}, False, id="line-loop"),
    pytest.param({"mode": 3}, False, id="line-strip"),
    pytest.param({"mode": 5}, False, id="triangle-strip"),
    pytest.param({"mode": 6}, False, id="triangle-fan"),
    pytest.param({"mode": 4.0}, False, id="float"),
    pytest.param({"mode": "4"}, False, id="string"),
    pytest.param({"mode": True}, False, id="boolean"),
])
def test_mesh_primitive_mode_in_reimport(preflight, tmp_path, capsys, tier, path, fields, accepted):
    primitive = {"attributes": {"POSITION": 0}, "indices": 1}
    content = glb_with_buffer(
        {"byteLength": 42}, 44,
        bufferViews=[{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 6}],
        accessors=[
            {"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3},
            {"bufferView": 1, "componentType": 5123, "type": "SCALAR", "count": 3},
        ],
        meshes=[
            {"primitives": [dict(primitive, mode=5)]},  # Unreferenced.
            {"primitives": [primitive, {**primitive, **fields}]},
        ],
        nodes=[{}, {"mesh": 1}], scenes=[{"nodes": [0]}], scene=0,
    )
    (tmp_path / path).write_bytes(content)

    code = preflight()
    result = capsys.readouterr()
    if accepted:
        assert code == 0
        assert not result.err
    else:
        assert code == 1
        assert not result.out
        assert len(result.err.splitlines()) == 1
        assert f"kafel knyszyn, chunk 1_0, {tier}: {path.as_posix()}" in result.err
        assert f"meshes[1].primitives[1].mode={fields['mode']!r}:" in result.err
        assert "TRIANGLES" in result.err
    assert (tmp_path / path).read_bytes() == content


@pytest.mark.parametrize("tier,path", [("High", SECOND_HIGH), ("Low", SECOND_LOW)])
@pytest.mark.parametrize("fields,expected", [
    pytest.param({"indices": 1}, 0, id="valid"),
    pytest.param({"indices": 2}, 1, id="past-end"),
    pytest.param({"indices": -1}, 1, id="negative"),
    pytest.param({"indices": "1"}, 1, id="string"),
    pytest.param({"indices": True}, 1, id="boolean"),
    pytest.param({"indices": 1.0}, 1, id="float"),
    pytest.param({"indices": None}, 1, id="null"),
    pytest.param({}, 1, id="missing"),
])
def test_mesh_primitive_indices_in_reimport(preflight, tmp_path, capsys, tier, path, fields, expected):
    primitive = {"attributes": {"POSITION": 0}, "mode": 4}
    content = glb_with_buffer(
        {"byteLength": 42}, 44,
        bufferViews=[{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 6}],
        accessors=[
            {"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3},
            {"bufferView": 1, "componentType": 5123, "type": "SCALAR", "count": 3},
        ],
        meshes=[
            {"primitives": [dict(primitive, indices=2)]},  # Unreferenced.
            {"primitives": [dict(primitive, indices=1), {**primitive, **fields}]},
        ],
        nodes=[{}, {"mesh": 1}], scenes=[{"nodes": [0]}], scene=0,
    )
    (tmp_path / path).write_bytes(content)

    code = preflight()
    result = capsys.readouterr()
    assert (tmp_path / path).read_bytes() == content
    assert code == expected
    if expected:
        assert not result.out
        assert len(result.err.splitlines()) == 1
        assert f"kafel knyszyn, chunk 1_0, {tier}: {path.as_posix()}" in result.err
        assert f"meshes[1].primitives[1].indices={fields.get('indices')!r}:" in result.err
        assert "liczba akcesorów: 2" in result.err
    else:
        assert not result.err


@pytest.mark.parametrize("tier,path,node_index", [("High", CHUNK, 0), ("Low", LOW, 1)])
@pytest.mark.parametrize("fields,unsupported", [
    pytest.param({}, None, id="absent"),
    pytest.param(dict.fromkeys(("translation", "rotation", "scale", "matrix")), None, id="null"),
    pytest.param({"translation": [0, 0, 0]}, "translation", id="translation"),
    pytest.param({"rotation": [0, 0, 0, 1]}, "rotation", id="rotation"),
    pytest.param({"scale": [1, 1, 1]}, "scale", id="scale"),
    pytest.param({"matrix": [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]}, "matrix", id="matrix"),
    pytest.param({"scale": []}, "scale", id="empty-scale"),
])
def test_node_transform_in_reimport(preflight, tmp_path, capsys, tier, path, node_index, fields, unsupported):
    nodes = [{"mesh": 0}, {}]  # The second node has no mesh and is outside the selected scene.
    nodes[node_index].update(fields)
    content = glb_with_buffer(
        {"byteLength": 42}, 44,
        bufferViews=[{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 6}],
        accessors=[
            {"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3},
            {"bufferView": 1, "componentType": 5123, "type": "SCALAR", "count": 3},
        ],
        meshes=[{"primitives": [{"attributes": {"POSITION": 0}, "indices": 1}]}],
        nodes=nodes, scenes=[{"nodes": [0]}], scene=0,
    )
    (tmp_path / path).write_bytes(content)

    code = preflight()
    result = capsys.readouterr()
    if unsupported is None:
        assert code == 0
        assert not result.err
    else:
        assert code == 1
        assert not result.out
        assert len(result.err.splitlines()) == 1
        assert f"kafel knyszyn, chunk 0_0, {tier}: {path.as_posix()}" in result.err
        assert f"nodes[{node_index}].{unsupported}" in result.err
    assert (tmp_path / path).read_bytes() == content


@pytest.mark.parametrize("tier,path", [("High", CHUNK), ("Low", LOW)])
@pytest.mark.parametrize("node_index", [0, 1], ids=["in-scene", "outside-scene"])
@pytest.mark.parametrize("fields,expected", [
    pytest.param({"mesh": 0}, 0, id="valid"),
    pytest.param({}, 0, id="absent"),
    pytest.param({"mesh": None}, 0, id="null"),
    pytest.param({"mesh": 1}, 1, id="past-end"),
    pytest.param({"mesh": -1}, 1, id="negative"),
    pytest.param({"mesh": "0"}, 1, id="string"),
    pytest.param({"mesh": False}, 1, id="boolean"),
])
def test_node_mesh_index_in_reimport(preflight, tmp_path, capsys, tier, path, node_index, fields, expected):
    nodes = [{"mesh": 0}, {"mesh": 0}]
    nodes[node_index] = fields
    content = glb_with_buffer(
        {"byteLength": 42}, 44,
        bufferViews=[{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 6}],
        accessors=[
            {"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3},
            {"bufferView": 1, "componentType": 5123, "type": "SCALAR", "count": 3},
        ],
        meshes=[{"primitives": [{"attributes": {"POSITION": 0}, "indices": 1}]}],
        nodes=nodes, scenes=[{"nodes": [0]}], scene=0,
    )
    (tmp_path / path).write_bytes(content)

    code = preflight()
    result = capsys.readouterr()
    assert (tmp_path / path).read_bytes() == content
    assert code == expected
    if expected:
        assert not result.out
        assert len(result.err.splitlines()) == 1
        assert f"kafel knyszyn, chunk 0_0, {tier}: {path.as_posix()}" in result.err
        assert f"nodes[{node_index}].mesh={fields['mesh']!r}:" in result.err
        assert "liczba siatek: 1" in result.err
    else:
        assert not result.err


def test_embedded_accessor_is_checked_without_reading_bin(preflight):
    views = [{"buffer": 0, "byteLength": 36}, {"buffer": 0, "byteOffset": 36, "byteLength": 6}]
    accessors = [
        {"bufferView": 0, "componentType": 5126, "type": "VEC3", "count": 3},
        {"bufferView": 1, "componentType": 5123, "type": "SCALAR", "count": 3},
    ]
    content = glb_with_buffer(
        {"byteLength": 42}, 44, bufferViews=views, accessors=accessors,
        meshes=[{"primitives": [{"attributes": {"POSITION": 0}, "indices": 1}]}], nodes=[{"mesh": 0}],
    )
    stream = io.BytesIO(content)
    read = Mock(wraps=stream.read)
    stream.read = read
    path = Mock()
    path.open.return_value = stream

    importlib.import_module("build12-scope").check_glb_header(path)

    _, _, _, json_size, _ = GLB_HEADER.unpack_from(content)
    assert [call.args[0] for call in read.call_args_list] == [20, json_size, 8]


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
        f"Nieprawidłowe wejście importu: {ROUTE.as_posix()}: pusty plik",
        f"Nieprawidłowe wejście importu: kafel knyszyn, chunk 0_0, High: {CHUNK.as_posix()}: pusty plik",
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
        f"Brak wejścia importu: {ROUTE.as_posix()}",
        f"Brak wejścia importu: kafel knyszyn, chunk 0_0, High: {CHUNK.as_posix()}",
    ]
