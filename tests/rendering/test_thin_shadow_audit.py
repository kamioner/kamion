import json
import math
import struct
import sys

import numpy as np
import pytest

from tools.rendering import thin_shadow_audit
from tools.rendering.thin_shadow_audit import accessor, measure


POSITIONS = ((1, 2, 3), (4, 5, 6))
STRIDED = struct.pack("<7f", 1, 2, 3, 900, 4, 5, 6)
PACKED = struct.pack("<6f", 1, 2, 3, 4, 5, 6)


def position_layout(view, *, offset=0):
    return {
        "buffers": [{"byteLength": view.get("byteOffset", 0) + view["byteLength"]}],
        "bufferViews": [{"buffer": 0, **view}],
        "accessors": [{
            "bufferView": 0,
            "byteOffset": offset,
            "componentType": 5126,
            "type": "VEC3",
            "count": 2,
        }],
    }


def test_strided_positions_end_with_last_value():
    layout = position_layout({"byteStride": 16, "byteLength": len(STRIDED)})

    positions = accessor(layout, STRIDED, 0)

    np.testing.assert_array_equal(positions, POSITIONS)
    assert positions.dtype == np.float64


def test_packed_positions():
    layout = position_layout({"byteLength": len(PACKED)})

    np.testing.assert_array_equal(accessor(layout, PACKED, 0), POSITIONS)


@pytest.mark.parametrize(
    "data, view_length",
    [(STRIDED[:-1], 28), (STRIDED + b"\x00" * 4, 27)],
    ids=["short-bin", "short-view"],
)
def test_strided_positions_reject_truncation(data, view_length):
    layout = position_layout({"byteStride": 16, "byteLength": view_length})

    with pytest.raises(ValueError):
        accessor(layout, data, 0)


def test_strided_positions_combine_view_and_accessor_offsets():
    prefix = b"\x00" * 4
    layout = position_layout(
        {"byteOffset": 4, "byteStride": 16, "byteLength": len(prefix + STRIDED)},
        offset=4,
    )

    np.testing.assert_array_equal(accessor(layout, prefix + prefix + STRIDED, 0), POSITIONS)


@pytest.mark.parametrize(
    "leg_m, resolved",
    [(0.025, 0.0), (0.50, 1135 / 1275)],
    ids=["empty-erosion", "nonempty-erosion"],
)
def test_resolved_horizontal_triangle(leg_m, resolved):
    triangles = np.array([[[0.0, 0.0, 0.0], [leg_m, 0.0, 0.0], [0.0, 0.0, leg_m]]])

    assert measure(triangles, 0.078, 1.0)["resolved"] == pytest.approx(resolved)


def test_resolved_median_includes_azimuth_with_empty_erosion():
    triangles = np.array([[[0.0, 0.0, 0.0], [-0.3, 0.4, 0.0], [0.0, 0.0, 0.5]]])
    # Opened area / silhouette area at azimuths 0, 45, 90 and 135 degrees.
    fractions = [466 / 678, 0 / 261, 503 / 750, 1573 / 1741]

    assert measure(triangles, 0.078, 1.0)["resolved"] == pytest.approx(np.median(fractions))


def test_zero_normal_bias_preserves_silhouette():
    triangles = np.array([[[0.0, 0.0, 0.0], [0.5, 0.0, 0.0], [0.0, 0.0, 0.5]]])

    assert measure(triangles, 0.078, 0.0)["survive_bias"] == 1.0


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize(
    "flags, option, bounds",
    [
        (["--texel=nan"], "--texel", "> 0"),
        (["--texel=inf"], "--texel", "> 0"),
        (["--texel=-inf"], "--texel", "> 0"),
        (["--texel=-1"], "--texel", "> 0"),
        (["--texel=0"], "--texel", "> 0"),
        (["--normal-bias=nan"], "--normal-bias", ">= 0"),
        (["--normal-bias=inf"], "--normal-bias", ">= 0"),
        (["--normal-bias=-inf"], "--normal-bias", ">= 0"),
        (["--normal-bias=-1"], "--normal-bias", ">= 0"),
        (["--texel", "-inf"], "--texel", "> 0"),
        (["--normal-bias", "-inf"], "--normal-bias", ">= 0"),
    ],
)
def test_bad_shadow_parameters_fail_before_reading_glb(tmp_path, monkeypatch, capsys, check, flags, option, bounds):
    report = tmp_path / "not_created" / "audit.json"
    args = ["audit", "--glb", str(tmp_path / "missing.glb"), "--out", str(report), *flags]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert f"{option}: expected a finite number {bounds}" in output.err
    assert output.out == ""
    assert not report.parent.exists()


def test_check_empty_glb_without_nodes(tmp_path, monkeypatch, capsys):
    source = tmp_path / "empty.glb"
    payload = b'{"asset":{"version":"2.0"}} '
    source.write_bytes(struct.pack("<4sIII4s", b"glTF", 2, 20 + len(payload), len(payload), b"JSON") + payload)
    report = tmp_path / "audit.json"
    monkeypatch.setattr(sys, "argv", ["audit", "--glb", str(source), "--out", str(report), "--check"])

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    error = capsys.readouterr().err
    assert str(source) in error
    assert "prefix <none>" in error
    assert "no matching LOD0 prototypes" in error
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["prototypes"] == []


@pytest.mark.parametrize(
    "prefix, check, reason, excluded",
    [("signal_msat", True, "no_matching_prototypes", 0),
     ("car_", True, "excluded_by_scope", 1),
     ("missing", False, "no_matching_prototypes", 0)],
)
def test_empty_selection_reports_why(tmp_path, monkeypatch, capsys, prefix, check, reason, excluded):
    report = tmp_path / "audit.json"
    layout = {
        "nodes": [{"name": "car_sample", "mesh": 0}],
        "meshes": [{"primitives": [{"mode": 1}]}],
    }
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: (layout, b""))
    args = ["audit", "--glb", "props.glb", "--out", str(report), "--only", prefix]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))

    if check:
        with pytest.raises(SystemExit) as exc:
            thin_shadow_audit.main()
        assert exc.value.code == 2
        error = capsys.readouterr().err
        assert "props.glb" in error
        assert prefix in error
        assert ("excluded by audit scope" if excluded else "no matching LOD0 prototypes") in error
    else:
        assert thin_shadow_audit.main() == 0

    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["empty_reason"] == reason
    assert data["excluded_prototypes"] == excluded
    assert data["glb"] == "props.glb"
    assert data["only"] == prefix
    assert data["prototypes"] == []


def shadow_probe(prototypes):
    vertices = (0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 0, 1, 0, 1, 0, 0, 1)
    binary = struct.pack("<18f", *vertices)
    layout = position_layout({"byteLength": len(binary)})
    layout["accessors"][0]["count"] = 6
    layout["nodes"] = [{"name": name, "mesh": i} for i, (name, _) in enumerate(prototypes)]
    layout["meshes"] = [
        {"primitives": [
            {"attributes": {"POSITION": 0}, **({"mode": mode} if mode is not None else {})}
            for mode in modes
        ]}
        for _, modes in prototypes
    ]
    return layout, binary


def glb_bytes(layout, binary, *, bin_length=None, tail=b""):
    payload = json.dumps(layout).encode("utf-8")
    payload += b" " * (-len(payload) % 4)
    chunks = struct.pack("<I4s", len(payload), b"JSON") + payload
    chunks += struct.pack("<I4s", len(binary) if bin_length is None else bin_length, b"BIN\0") + binary + tail
    return struct.pack("<4sII", b"glTF", 2, 12 + len(chunks)) + chunks


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize(
    "index, name, field, value",
    [
        (0, "plate_probe", "scale", [0.25] * 3),
        (0, "plate_probe", "matrix", [0.25, 0, 0, 0, 0, 0.25, 0, 0, 0, 0, 0.25, 0, 0, 0, 0, 1]),
        (1, "parent", "scale", [0.25] * 3),
        (2, "outside_prefix", "scale", [0.25] * 3),
        (0, "plate_probe", "translation", [0, 0, 0]),
        (0, "plate_probe", "rotation", [0, 0, 0, 1]),
        (0, "plate_probe", "scale", [1, 1, 1]),
        (0, "plate_probe", "matrix", [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]),
        (0, "plate_probe", "scale", False),
        (0, "plate_probe", "matrix", []),
    ],
    ids=["scale", "matrix", "parent", "filtered-mesh", "identity-translation",
         "identity-rotation", "identity-scale", "identity-matrix", "false", "empty-array"],
)
def test_node_transform_replaces_measurement(tmp_path, monkeypatch, capsys, check, index, name, field, value):
    source = tmp_path / "props.glb"
    previous = tmp_path / "previous.json"
    fresh = tmp_path / "fresh" / "report.json"
    layout, binary = shadow_probe([("plate_probe", (4,))])
    layout["nodes"].extend([{"name": "parent", "children": [0]}, {"name": "outside_prefix", "mesh": 0}])
    args = ["audit", "--glb", str(source), "--only", "plate_"] + (["--check"] if check else [])

    source.write_bytes(glb_bytes(layout, binary))
    monkeypatch.setattr(sys, "argv", args + ["--out", str(previous)])
    assert thin_shadow_audit.main() == 0
    control = previous.read_bytes()
    assert json.loads(control)["measurement_status"] == "measured"

    for node in layout["nodes"]:
        node.update(dict.fromkeys(("translation", "rotation", "scale", "matrix")))
    source.write_bytes(glb_bytes(layout, binary))
    assert thin_shadow_audit.main() == 0
    assert previous.read_bytes() == control
    capsys.readouterr()

    layout["nodes"][index][field] = value
    source.write_bytes(glb_bytes(layout, binary))
    for output in (fresh, previous):
        monkeypatch.setattr(sys, "argv", args + ["--out", str(output)])
        with pytest.raises(SystemExit) as exc:
            thin_shadow_audit.main()
        assert exc.value.code == 2
        captured = capsys.readouterr()
        assert captured.out == ""
        diagnostic = f"node {index} {name!r}: unsupported transform field {field!r}"
        assert str(source) in captured.err
        assert diagnostic in captured.err
        report = json.loads(output.read_bytes())
        assert report["measurement_status"] == "no_measurement"
        assert report["empty_reason"] == "invalid_glb"
        assert report["prototypes"] == []
        assert report["glb"] == str(source)
        assert report["only"] == "plate_"
        assert report["error"] == diagnostic


def write_panel_library(path, panels):
    layout, _ = shadow_probe([(name, (4,)) for name, *_ in panels])
    layout["accessors"].clear()
    layout["bufferViews"].clear()
    binary = bytearray()
    for index, (_, width, height, depth) in enumerate(panels):
        layout["bufferViews"].append({"buffer": 0, "byteOffset": len(binary), "byteLength": 72})
        layout["accessors"].append({"bufferView": index, "componentType": 5126, "type": "VEC3", "count": 6})
        layout["meshes"][index]["primitives"][0]["attributes"]["POSITION"] = index
        binary.extend(struct.pack("<18f", 0, 0, 0, width, 0, 0, width, height, depth,
                                  0, 0, 0, width, height, depth, 0, height, depth))
    layout["buffers"][0]["byteLength"] = len(binary)
    path.write_bytes(glb_bytes(layout, binary))


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize("mesh_indices", [(0, 1), (1, 0), (0, 0)],
                         ids=["different", "reversed", "shared"])
def test_duplicate_lod0_name_replaces_measurement(tmp_path, monkeypatch, capsys, check, mesh_indices):
    source = tmp_path / "props.glb"
    output = tmp_path / "report.json"
    write_panel_library(source, [("plate_probe", 1, 0, 1), ("plate_other", 1, 0, 2),
                                 ("plate_anchor", 1, 0, 1)])
    layout, binary = thin_shadow_audit.load_glb(source)
    args = ["audit", "--glb", str(source), "--out", str(output)] + (["--check"] if check else [])
    monkeypatch.setattr(sys, "argv", args + ["--only", "plate_"])
    assert thin_shadow_audit.main() == 0
    before = json.loads(output.read_bytes())
    assert [row["name"] for row in before["prototypes"]] == ["plate_probe", "plate_other", "plate_anchor"]
    capsys.readouterr()

    layout["nodes"] = [
        {"name": "plate_anchor", "mesh": 2},
        {"name": "plate_probe", "mesh": mesh_indices[0]},
        {"name": "plate_probe"},  # A meshless node does not participate.
        {"name": "plate_probe", "mesh": mesh_indices[1]},
        {"name": "plate_anchor.lod1", "mesh": 2},
        {"name": "plate_anchor.lod1", "mesh": 2},
    ]
    source.write_bytes(glb_bytes(layout, binary))
    with monkeypatch.context() as guards:
        def unexpected_decode(*args):
            pytest.fail("duplicate name must fail before decoding geometry")

        guards.setattr(thin_shadow_audit, "triangle_positions", unexpected_decode)
        with pytest.raises(SystemExit) as exc:
            thin_shadow_audit.main()
    assert exc.value.code == 2
    captured = capsys.readouterr()
    diagnostic = "duplicate LOD0 node name 'plate_probe': nodes 1 and 3"
    assert captured.out == ""
    assert str(source) in captured.err
    assert diagnostic in captured.err
    report = json.loads(output.read_bytes())
    assert report["measurement_status"] == "no_measurement"
    assert report["empty_reason"] == "invalid_glb"
    assert report["prototypes"] == []
    assert report["error"] == diagnostic
    assert report["glb"] == str(source)
    assert report["only"] == "plate_"

    monkeypatch.setattr(sys, "argv", args + ["--only", "plate_anchor"])
    assert thin_shadow_audit.main() == 0
    assert json.loads(output.read_bytes())["prototypes"] == before["prototypes"][-1:]


@pytest.mark.parametrize(
    "dimensions, status, samples, first, resolved, code",
    [
        ((0.202, 0.6, 0.025), "measured", 4, "measured", 0.723, 0),
        ((0.202, 0.6, 0.002), "incomplete", 3, "raster_empty", 0.899, 2),
        ((0.202, 0.6, 0), "measured", 3, "no_projection", 0.899, 0),
        ((0.002, 0.002, 0.001), "no_measurement", 0, "raster_empty", None, 2),
        ((1e-8, 1e-8, 1e-8), "no_measurement", 0, "raster_empty", None, 2),
    ],
    ids=["control", "partial", "edge-on", "subcell", "below-raster-cutoff"],
)
@pytest.mark.parametrize("check", [False, True])
def test_azimuth_coverage(tmp_path, monkeypatch, capsys, dimensions, status, samples, first, resolved, code, check):
    source = tmp_path / "panel.glb"
    report = tmp_path / "audit.json"
    write_panel_library(source, [("plate_probe", *dimensions)])
    report.write_text('{"prototypes": [{"name": "stale"}]}', encoding="utf-8")
    args = ["audit", "--out", str(report), "--glb", str(source)]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))

    if code == 2 and (check or not samples):
        with pytest.raises(SystemExit) as exc:
            thin_shadow_audit.main()
        assert exc.value.code == 2
        stderr = capsys.readouterr().err
        assert str(source) in stderr
        assert "prototype 'plate_probe'" in stderr
        assert "0 deg raster_empty" in stderr
    else:
        assert thin_shadow_audit.main() == 0
        if first != "measured":
            assert f"0 deg {first}" in capsys.readouterr().out

    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == status
    row, = data["prototypes"]
    assert row["name"] == "plate_probe"
    assert row["measurement_status"] == status
    assert row["median_sample_count"] == samples
    assert row["resolved"] == resolved
    assert [entry["azimuth_deg"] for entry in row["azimuths"]] == [0, 45, 90, 135]
    assert row["azimuths"][0]["status"] == first
    assert sum(entry["raster_pixels"] > 0 for entry in row["azimuths"]) == samples
    if not samples:
        assert row["shadow_width_m"] is None
        assert row["survive_bias"] is None


def test_check_preserves_mixed_library_results(tmp_path, monkeypatch):
    source = tmp_path / "mixed.glb"
    report = tmp_path / "audit.json"
    write_panel_library(source, [
        ("partial_plate", 0.202, 0.6, 0.002),
        ("complete_plate", 0.202, 0.6, 0.025),
        ("subcell_plate", 0.002, 0.002, 0.001),
    ])
    monkeypatch.setattr(sys, "argv", ["audit", "--out", str(report), "--glb", str(source), "--check"])

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "incomplete"
    assert [(row["name"], row["measurement_status"], row["resolved"]) for row in data["prototypes"]] == [
        ("partial_plate", "incomplete", 0.899),
        ("complete_plate", "measured", 0.723),
        ("subcell_plate", "no_measurement", None),
    ]


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize("prior_report", [False, True], ids=["fresh", "rerun"])
@pytest.mark.parametrize(
    "mesh_index, target",
    [(-1, "present"), (2, "present"), (True, "present"), (1.0, "present"),
     (0, "missing-array"), (1, "missing-entry")],
    ids=["negative", "too-large", "boolean", "float", "missing-array", "missing-entry"],
)
def test_invalid_mesh_reference_discards_report_before_measurement(
    tmp_path, monkeypatch, capsys, check, prior_report, mesh_index, target,
):
    source = tmp_path / "props.glb"
    report = tmp_path / "audit.json"
    layout, binary = shadow_probe([("board_good", (4,)), ("board_bad", (4,))])
    source.write_bytes(glb_bytes(layout, binary))
    args = ["audit", "--glb", str(source), "--out", str(report), "--only", "board"]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))
    if prior_report:
        assert thin_shadow_audit.main() == 0
        assert json.loads(report.read_text(encoding="utf-8"))["measurement_status"] == "measured"
        capsys.readouterr()

    layout["nodes"][1]["mesh"] = mesh_index
    if target == "missing-array":
        layout["nodes"].pop(0)
        del layout["meshes"]
    elif target == "missing-entry":
        layout["meshes"][1] = None
    source.write_bytes(glb_bytes(layout, binary))
    monkeypatch.setattr(thin_shadow_audit, "triangle_positions", lambda *_: pytest.fail("unexpected decoding"))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()
    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert str(source) in output.err
    assert f"node 'board_bad', mesh index {mesh_index!r}" in output.err
    assert "Traceback" not in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["prototypes"] == []
    assert data["empty_reason"] == "invalid_glb"
    assert f"node 'board_bad', mesh index {mesh_index!r}" in data["error"]


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
def test_mesh_reference_validation_keeps_lod0_and_scope_filters(tmp_path, monkeypatch, check):
    source = tmp_path / "props.glb"
    report = tmp_path / "audit.json"
    layout, binary = shadow_probe([("car_sample", (4,)), ("board_probe", (4,))])
    layout["nodes"][0]["mesh"] = 2
    layout["nodes"] += [
        {"name": "car_sample.lod1", "mesh": 2},
        {"name": "car_group", "children": [0]},
    ]
    args = ["audit", "--glb", str(source), "--out", str(report)]
    if check:
        args.append("--check")
    for prefix in ("", "board"):
        if prefix:
            layout["nodes"].append({"name": "other", "mesh": 2})
        source.write_bytes(glb_bytes(layout, binary))
        monkeypatch.setattr(sys, "argv", args + ["--only", prefix])
        assert thin_shadow_audit.main() == 0
        data = json.loads(report.read_text(encoding="utf-8"))
        row, = data["prototypes"]
        assert row["name"] == "board_probe"
        assert row["resolved"] == 0.996


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize(
    "bin_length, physical_length, tail, buffer_length, reason",
    [
        (68, 72, b"", 72, "incomplete chunk header"),
        (68, 68, b"", 72, "embedded buffer declares 72 bytes, BIN chunk contains 68 bytes"),
        (76, 72, b"", 72, "declares 76 bytes, only 72 fit"),
        (70, 70, b"", 70, "length 70 is not aligned to 4 bytes"),
        (68, 68, struct.pack("<I4sI", 4, b"TEST", 0), 68, "outside the 68-byte BIN buffer"),
    ],
    ids=["short-declaration", "short-payload", "past-eof", "unaligned", "following-chunk"],
)
def test_invalid_glb_chunk_bounds(
    tmp_path, monkeypatch, capsys, check, bin_length, physical_length, tail, buffer_length, reason,
):
    layout, binary = shadow_probe([("audit_square", (4,))])
    layout["buffers"] = [{"byteLength": buffer_length}]
    source = tmp_path / "bounds.glb"
    source.write_bytes(glb_bytes(layout, binary[:physical_length], bin_length=bin_length, tail=tail))
    report = tmp_path / "audit.json"
    args = ["audit", "--glb", str(source), "--out", str(report)]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert str(source) in output.err
    assert reason in output.err
    assert "Traceback" not in output.err
    assert not output.out
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["prototypes"] == []


def test_load_glb_excludes_padding_and_following_chunk(tmp_path):
    source = tmp_path / "padded.glb"
    layout = {"buffers": [{"byteLength": 6}]}
    payload = bytes(range(6))
    source.write_bytes(glb_bytes(layout, payload + b"\0\0", tail=struct.pack("<I4sI", 4, b"TEST", 0)))

    assert thin_shadow_audit.load_glb(source) == (layout, payload)


def add_sparse(layout, binary, accessor_index, indices, values, *, component_type=5121):
    indices_view = len(layout["bufferViews"])
    # Nonzero offsets inside the sparse views as well as inside the GLB buffer.
    prefix = b"\x00" * 4
    binary += b"\x00" * (-len(binary) % 4)
    indices_offset = len(binary)
    binary += prefix + indices
    binary += b"\x00" * (-len(binary) % 4)
    values_offset = len(binary)
    binary += prefix + values
    layout["bufferViews"].extend([
        {"buffer": 0, "byteOffset": indices_offset, "byteLength": len(prefix + indices)},
        {"buffer": 0, "byteOffset": values_offset, "byteLength": len(prefix + values)},
    ])
    index_size = {5121: 1, 5123: 2, 5125: 4}[component_type]
    layout["accessors"][accessor_index]["sparse"] = {
        "count": len(indices) // index_size,
        "indices": {"bufferView": indices_view, "byteOffset": 4, "componentType": component_type},
        "values": {"bufferView": indices_view + 1, "byteOffset": 4},
    }
    return binary


def indexed_shadow_probe(component_type, encoding, last_index, **metadata):
    layout, binary = shadow_probe([("earlier_plate", (4,)), ("indexed_plate", (4, 4))])
    layout["bufferViews"].append({"buffer": 0, "byteOffset": len(binary), "byteLength": 48})
    layout["accessors"].append({**layout["accessors"][0], "bufferView": 1, "count": 4})
    binary += binary[:36] + binary[-12:]
    indices = struct.pack(f"<6{encoding}", 0, 1, 2, 0, 2, last_index)
    layout["bufferViews"].append({"buffer": 0, "byteOffset": len(binary), "byteLength": len(indices)})
    layout["accessors"].append({
        "bufferView": 2, "componentType": component_type, "type": "SCALAR", "count": 6, **metadata,
    })
    layout["meshes"][1]["primitives"][1] = {"attributes": {"POSITION": 1}, "indices": 2}
    return layout, binary + indices


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize("view_role", ["positions", "triangle-indices", "sparse-indices", "sparse-values"])
@pytest.mark.parametrize(
    "buffer_index, reason",
    [
        pytest.param(1, "expected the embedded BIN buffer", id="external"),
        pytest.param(2, "outside [0, 2)", id="past-end"),
        pytest.param(-1, "outside [0, 2)", id="negative"),
        pytest.param(0.0, "expected an integer", id="float"),
        pytest.param("0", "expected an integer", id="string"),
        pytest.param(False, "expected an integer", id="boolean"),
        pytest.param(None, "expected an integer", id="null"),
    ],
)
def test_buffer_views_must_reference_embedded_bin(
    tmp_path, monkeypatch, capsys, check, view_role, buffer_index, reason,
):
    layout, binary = indexed_shadow_probe(5123, "H", 3)
    binary = add_sparse(layout, binary, 1, b"\x01", struct.pack("<3f", 1, 0, 0))
    view_index = {"positions": 1, "triangle-indices": 2, "sparse-indices": 3, "sparse-values": 4}[view_role]
    layout["bufferViews"][view_index]["buffer"] = buffer_index
    layout["buffers"] = [{"byteLength": len(binary)}, {"byteLength": len(binary), "uri": "other.bin"}]
    source = tmp_path / "props.glb"
    source.write_bytes(glb_bytes(layout, binary + b"\0" * (-len(binary) % 4)))
    report = tmp_path / "audit.json"
    report.write_text('{"measurement_status": "measured"}', encoding="utf-8")
    args = ["audit", "--glb", str(source), "--out", str(report)]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["prototypes"] == []
    assert "prototype 'indexed_plate', primitive 1:" in data["error"]
    assert f"bufferView {view_index}, buffer index {buffer_index!r}: {reason}" in data["error"]
    assert data["error"] in output.err


@pytest.mark.parametrize("uri_on_zero", [False, True], ids=["unselected-external", "selected-external"])
def test_check_with_extra_buffer_view(tmp_path, monkeypatch, uri_on_zero):
    layout, binary = indexed_shadow_probe(5123, "H", 3)
    layout["bufferViews"][1]["buffer"] = 1
    layout["buffers"] = [{"byteLength": len(binary)}, {"byteLength": len(binary), "uri": "other.bin"}]
    if uri_on_zero:
        layout["buffers"][0]["uri"] = "zero.bin"
    source = tmp_path / "props.glb"
    source.write_bytes(glb_bytes(layout, binary + b"\0" * (-len(binary) % 4)))
    report = tmp_path / "audit.json"
    monkeypatch.setattr(sys, "argv", [
        "audit", "--glb", str(source), "--out", str(report), "--only", "earlier_plate", "--check",
    ])

    if uri_on_zero:
        with pytest.raises(SystemExit) as exc:
            thin_shadow_audit.main()
        assert exc.value.code == 2
        data = json.loads(report.read_text(encoding="utf-8"))
        assert data["measurement_status"] == "no_measurement"
        assert "primitive 0: Accessor 0: bufferView 0, buffer index 0: expected the embedded BIN" in data["error"]
    else:
        assert thin_shadow_audit.main() == 0
        data = json.loads(report.read_text(encoding="utf-8"))
        assert data["measurement_status"] == "measured"
        assert [row["name"] for row in data["prototypes"]] == ["earlier_plate"]


@pytest.mark.parametrize("indexed, coincident", [(False, False), (True, False), (True, True)])
@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
def test_zero_area_prototype_invalidates_batch_before_measurement(
    tmp_path, monkeypatch, capsys, indexed, coincident, check,
):
    layout, binary = shadow_probe([("lamp_plate", (4,)), ("lamp_degenerate", (4,))])
    vertices = [(0, 0, 0)] * 3 if coincident else [(0, 0, 0), (1, 2, 3), (2, 4, 6)]
    positions = b"".join(struct.pack("<3f", *vertex) for vertex in vertices)
    layout["bufferViews"].append({"buffer": 0, "byteOffset": len(binary), "byteLength": len(positions)})
    layout["accessors"].append({**layout["accessors"][0], "bufferView": 1, "count": 3})
    primitive = layout["meshes"][1]["primitives"][0]
    primitive["attributes"]["POSITION"] = 1
    binary += positions
    if indexed:
        layout["bufferViews"].append({"buffer": 0, "byteOffset": len(binary), "byteLength": 6})
        layout["accessors"].append({"bufferView": 2, "componentType": 5123, "type": "SCALAR", "count": 3})
        primitive["indices"] = 2
        binary += struct.pack("<3H", 0, 1, 2)

    report = tmp_path / "audit.json"
    report.write_text('{"measurement_status": "measured"}', encoding="utf-8")
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: (layout, binary))
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))
    args = ["audit", "--glb", "probe.glb", "--out", str(report)]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert 'GLB "probe.glb", prototype \'lamp_degenerate\'' in output.err
    assert "no triangles with positive 3D area" in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["empty_reason"] == "invalid_geometry"
    assert data["prototypes"] == []


def test_positive_area_triangle_allows_measurement_with_degenerate_primitive(tmp_path, monkeypatch):
    # One small horizontal triangle and one collapsed triangle in a second primitive.
    layout, _ = shadow_probe([("lamp_probe", (4, 4))])
    binary = struct.pack("<9f", 0, 0, 0, 0.025, 0, 0, 0, 0, 0.025)
    layout["bufferViews"] = [{"buffer": 0, "byteLength": len(binary)}]
    layout["accessors"][0]["count"] = 3
    layout["accessors"].append({"componentType": 5126, "type": "VEC3", "count": 3})
    layout["meshes"][0]["primitives"][1]["attributes"]["POSITION"] = 1
    report = tmp_path / "audit.json"
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: (layout, binary))
    monkeypatch.setattr(sys, "argv", ["audit", "--out", str(report), "--check"])

    assert thin_shadow_audit.main() == 0

    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "measured"
    row, = data["prototypes"]
    assert row["tris"] == 2
    assert row["resolved"] == 0.0
    triangles = thin_shadow_audit.triangle_positions(layout, binary, layout["meshes"][0]["primitives"])
    assert [int(thin_shadow_audit.silhouette(triangles, az).sum()) for az in thin_shadow_audit.AZIMUTHS] == [3] * 4


@pytest.mark.parametrize("component_type, encoding", [(5121, "B"), (5123, "H"), (5125, "I")])
def test_triangle_indices_match_nonindexed_geometry(component_type, encoding):
    layout, binary = indexed_shadow_probe(component_type, encoding, 3)
    unindexed, indexed = layout["meshes"][1]["primitives"]
    expected = thin_shadow_audit.triangle_positions(layout, binary, [unindexed])

    np.testing.assert_array_equal(thin_shadow_audit.triangle_positions(layout, binary, [indexed]), expected)


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize("prior_report", [False, True], ids=["fresh", "rerun"])
@pytest.mark.parametrize("coordinate", [math.nan, math.inf, -math.inf], ids=["nan", "posinf", "neginf"])
def test_nonfinite_positions_invalidate_batch_before_rasterization(
    tmp_path, monkeypatch, capsys, check, prior_report, coordinate,
):
    layout, binary = indexed_shadow_probe(5123, "H", 3)
    position_view = layout["bufferViews"][1]
    changed = bytearray(binary)
    struct.pack_into("<f", changed, position_view["byteOffset"] + 3 * 12, coordinate)
    layout["buffers"] = [{"byteLength": len(changed)}]
    source = tmp_path / "props.glb"
    source.write_bytes(glb_bytes(layout, changed))
    report = tmp_path / "audit.json"
    if prior_report:
        report.write_text('{"measurement_status": "measured", "prototypes": [{"name": "stale"}]}', encoding="utf-8")
    args = ["audit", "--glb", str(source), "--out", str(report)]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert str(source) in output.err
    assert "prototype 'indexed_plate', primitive 1: POSITION" in output.err
    assert "non-finite" in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["empty_reason"] == "invalid_geometry"
    assert data["glb"] == str(source)
    assert data["prototypes"] == []


def test_nonfinite_unreferenced_position_does_not_invalidate_triangles():
    layout, binary = indexed_shadow_probe(5123, "H", 2)
    unused_vertex = 3
    binary = add_sparse(layout, binary, 1, bytes([unused_vertex]), struct.pack("<3f", math.nan, 0, 0))
    primitive = layout["meshes"][1]["primitives"][1]

    triangles = thin_shadow_audit.triangle_positions(layout, binary, [primitive])

    assert triangles.shape == (2, 3, 3)
    assert np.isfinite(triangles).all()


@pytest.mark.parametrize(
    "component_type, encoding, last_index, metadata, sparse_value, reason",
    [
        (5122, "h", -1, {}, None, "componentType=5122"),
        (5122, "h", 3, {}, None, "componentType=5122"),
        (5123, "H", 3, {"normalized": True}, None, "normalized=True"),
        (5123, "H", 3, {"type": "VEC2", "count": 3}, None, "type='VEC2'"),
        (5123, "H", 4, {}, None, "vertex index 4 is outside [0, 4)"),
        (5125, "I", 3, {}, 4, "vertex index 4 is outside [0, 4)"),
        (5123, "H", 3, {"count": 5}, None, "got 5"),
    ],
    ids=["signed-negative", "signed-positive", "normalized", "vector", "outside", "sparse-outside", "count"],
)
def test_invalid_triangle_indices_discard_batch_before_measuring(
    tmp_path, monkeypatch, capsys, component_type, encoding, last_index, metadata, sparse_value, reason,
):
    source = tmp_path / "props.glb"
    report = tmp_path / "audit.json"
    report.write_text('{"measurement_status": "measured", "prototypes": [{"name": "stale"}]}', encoding="utf-8")
    layout, binary = indexed_shadow_probe(component_type, encoding, last_index, **metadata)
    if sparse_value is not None:
        binary = add_sparse(layout, binary, 2, b"\x05", struct.pack(f"<{encoding}", sparse_value))
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: (layout, binary))
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))
    monkeypatch.setattr(sys, "argv", ["audit", "--glb", str(source), "--out", str(report), "--check"])

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert str(source) in output.err
    assert f"prototype 'indexed_plate', primitive 1:" in output.err
    assert reason in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["empty_reason"] == "invalid_geometry"
    assert data["prototypes"] == []


@pytest.mark.parametrize(
    "field, value",
    [("attributes.POSITION", value) for value in (-1, 3, True, 1.0, None, "<missing>")]
    + [("indices", value) for value in (-1, 3, True, 2.0, None)],
)
def test_invalid_accessor_reference_replaces_report(tmp_path, monkeypatch, capsys, field, value):
    source = tmp_path / "props.glb"
    report = tmp_path / "audit.json"
    layout, binary = indexed_shadow_probe(5123, "H", 3)
    layout["buffers"][0]["byteLength"] = len(binary)
    source.write_bytes(glb_bytes(layout, binary))
    monkeypatch.setattr(sys, "argv", ["audit", "--glb", str(source), "--out", str(report), "--check"])
    assert thin_shadow_audit.main() == 0
    assert json.loads(report.read_text(encoding="utf-8"))["measurement_status"] == "measured"
    capsys.readouterr()

    primitive = layout["meshes"][1]["primitives"][1]
    parent, key = (primitive["attributes"], "POSITION") if field == "attributes.POSITION" else (primitive, field)
    if value == "<missing>":
        del parent[key]
    else:
        parent[key] = value
    source.write_bytes(glb_bytes(layout, binary))
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert "Traceback" not in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["empty_reason"] == "invalid_geometry"
    assert data["prototypes"] == []
    reference = value if value == "<missing>" else repr(value)
    for detail in (str(source), "prototype 'indexed_plate', primitive 1", f"{field}={reference}"):
        assert detail in output.err
        assert detail in data["error"]


@pytest.mark.parametrize(
    "metadata, quantized, reason",
    [
        ({"normalized": True}, False, "normalized=True"),
        ({"normalized": 0}, False, "normalized=0"),
        ({"componentType": 5121, "normalized": True}, False, "componentType=5121"),
        ({"componentType": 5122}, False, "componentType=5122"),
        ({"componentType": 5125, "normalized": True}, False, "componentType=5125"),
        ({"componentType": 5121, "normalized": True}, True, "KHR_mesh_quantization is unsupported"),
        ({"type": "VEC2"}, False, "type='VEC2'"),
        ({"type": "VEC4"}, False, "type='VEC4'"),
    ],
)
@pytest.mark.parametrize("rerun", [False, True], ids=["fresh", "rerun"])
def test_invalid_position_format_discards_report_before_decoding(
    tmp_path, monkeypatch, capsys, metadata, quantized, reason, rerun,
):
    source = tmp_path / "props.glb"
    report = tmp_path / "audit.json"
    layout, binary = indexed_shadow_probe(5123, "H", 3)
    layout["buffers"][0]["byteLength"] = len(binary)
    source.write_bytes(glb_bytes(layout, binary))
    args = ["audit", "--glb", str(source), "--out", str(report)]
    if rerun:
        args.append("--check")
    monkeypatch.setattr(sys, "argv", args)
    if rerun:
        assert thin_shadow_audit.main() == 0
        assert json.loads(report.read_text(encoding="utf-8"))["measurement_status"] == "measured"
        capsys.readouterr()

    layout["accessors"][1].update(metadata)
    if quantized:
        layout["extensionsUsed"] = layout["extensionsRequired"] = ["KHR_mesh_quantization"]
    source.write_bytes(glb_bytes(layout, binary))

    def decode_valid_accessor(doc, payload, index):
        assert index != 1, "invalid POSITION reached the decoder"
        return accessor(doc, payload, index)

    monkeypatch.setattr(thin_shadow_audit, "accessor", decode_valid_accessor)
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))
    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert "Traceback" not in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["empty_reason"] == "invalid_geometry"
    assert data["prototypes"] == []
    for detail in (str(source), "prototype 'indexed_plate', primitive 1", "POSITION accessor 1", reason):
        assert detail in output.err
        assert detail in data["error"]


@pytest.mark.parametrize("metadata", [{}, {"normalized": False}], ids=["omitted", "false"])
def test_float_position_formats_preserve_shadow_measurements(tmp_path, monkeypatch, metadata):
    source = tmp_path / "plate.glb"
    report = tmp_path / "audit.json"
    layout, binary = shadow_probe([("test_plate", (4,))])
    layout["accessors"][0].update(metadata)
    coordinates = struct.unpack("<18f", binary)
    source.write_bytes(glb_bytes(layout, struct.pack("<18f", *(value / 2 for value in coordinates))))
    monkeypatch.setattr(sys, "argv", ["audit", "--glb", str(source), "--out", str(report), "--check"])

    assert thin_shadow_audit.main() == 0
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "measured"
    row, = data["prototypes"]
    assert row["bbox_m"] == [0.5, 0.0, 0.5]
    assert row["tris"] == 2
    assert row["resolved"] == 0.984


def test_sparse_replacement_is_applied_before_checking_vertex_index_range():
    layout, binary = indexed_shadow_probe(5123, "H", 4)
    binary = add_sparse(layout, binary, 2, b"\x05", struct.pack("<H", 3))

    indices = thin_shadow_audit.triangle_indices(layout, binary, 2, 4)

    np.testing.assert_array_equal(indices, [0, 1, 2, 0, 2, 3])


@pytest.mark.parametrize("encoding", ["wide", "packed", "sparse", "sparse-zero", "sparse-indices"])
def test_shadow_check_measures_sparse_geometry(tmp_path, monkeypatch, capsys, encoding):
    layout, _ = shadow_probe([("shadow_probe", (4,))])
    vertices = (0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 0, 1, 0, 1, 0, 0, 1)
    narrow = struct.pack("<18f", *(0.203125 * value for value in vertices))
    wide = struct.pack("<18f", *(0.5 * value for value in vertices))
    binary = wide if encoding in ("wide", "sparse") else narrow
    if encoding in ("sparse", "sparse-zero"):
        if encoding == "sparse-zero":
            del layout["accessors"][0]["bufferView"]
        replacements = b"".join(narrow[i * 12:(i + 1) * 12] for i in (1, 2, 4, 5))
        binary = add_sparse(layout, binary, 0, struct.pack("<4H", 1, 2, 4, 5), replacements, component_type=5123)
    if encoding == "sparse-indices":
        layout["meshes"][0]["primitives"][0]["indices"] = 1
        layout["accessors"].append({"componentType": 5123, "type": "SCALAR", "count": 6})
        binary = add_sparse(layout, binary, 1, struct.pack("<5I", 1, 2, 3, 4, 5),
                            struct.pack("<5H", 1, 2, 3, 4, 5), component_type=5125)

    report = tmp_path / "audit.json"
    source = tmp_path / "shadow.glb"
    layout["buffers"] = [{"byteLength": len(binary)}]
    source.write_bytes(glb_bytes(layout, binary + b"\0" * (-len(binary) % 4)))
    monkeypatch.setattr(sys, "argv",
                        ["audit", "--glb", str(source), "--out", str(report), "--texel", "0.125", "--check"])

    is_wide = encoding == "wide"
    assert thin_shadow_audit.main() == (0 if is_wide else 1)
    row, = json.loads(report.read_text(encoding="utf-8"))["prototypes"]
    extent = 0.500 if is_wide else 0.203
    assert row["bbox_m"] == [extent, 0.0, extent]
    assert row["tris"] == 2
    assert row["resolved"] == (0.946 if is_wide else 0.0)
    assert f"{0 if is_wide else 1} disagreements" in capsys.readouterr().out


def test_sparse_replaces_one_strided_record():
    layout = position_layout({"byteStride": 16, "byteLength": len(STRIDED)})
    binary = add_sparse(layout, STRIDED, 0, b"\x01", struct.pack("<3f", 7, 8, 9))
    np.testing.assert_array_equal(accessor(layout, binary, 0), ((1, 2, 3), (7, 8, 9)))


def test_sparse_index_outside_accessor_invalidates_report(tmp_path, monkeypatch, capsys):
    layout, binary = shadow_probe([("shadow_probe", (4,))])
    layout["accessors"].insert(0, {})
    layout["meshes"][0]["primitives"][0]["attributes"]["POSITION"] = 1
    binary = add_sparse(layout, binary, 1, b"\x06", struct.pack("<3f", 0, 0, 0))
    report = tmp_path / "audit.json"
    report.write_text('{"measurement_status": "measured"}', encoding="utf-8")
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: (layout, binary))
    monkeypatch.setattr(sys, "argv", ["audit", "--out", str(report), "--check"])

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    assert "Accessor 1: sparse index 6 is outside [0, 6)" in capsys.readouterr().err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["prototypes"] == []


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize("modes", [(1,), (4, 1)], ids=["lines", "mixed"])
def test_unsupported_topology_invalidates_report_before_any_measurement(
    tmp_path, monkeypatch, capsys, check, modes,
):
    source = tmp_path / "probe.glb"
    report = tmp_path / "audit.json"
    report.write_text('{"measurement_status": "measured"}', encoding="utf-8")
    probe = shadow_probe([("earlier_triangles", (4,)), ("shadow_probe", modes)])
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: probe)
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: pytest.fail("unexpected rasterization"))
    args = ["audit", "--glb", str(source), "--out", str(report)]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))

    with pytest.raises(SystemExit) as exc:
        thin_shadow_audit.main()

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert str(source) in output.err
    index = len(modes) - 1
    assert f"prototype 'shadow_probe', primitive {index}: unsupported mode 1" in output.err
    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "no_measurement"
    assert data["prototypes"] == []
    assert data["unsupported_primitive"] == {"prototype": "shadow_probe", "index": index, "mode": 1}


@pytest.mark.parametrize("check", [False, True], ids=["normal", "check"])
@pytest.mark.parametrize("mode", [4, None], ids=["explicit", "default"])
def test_triangle_list_measures_with_out_of_scope_topologies(tmp_path, monkeypatch, check, mode):
    report = tmp_path / "audit.json"
    probe = shadow_probe([("other", (1,)), ("shadow_probe.lod1", (1,)), ("shadow_probe", (mode,))])
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: probe)
    args = ["audit", "--out", str(report), "--only", "shadow_probe"]
    monkeypatch.setattr(sys, "argv", args + (["--check"] if check else []))

    assert thin_shadow_audit.main() == 0

    data = json.loads(report.read_text(encoding="utf-8"))
    assert data["measurement_status"] == "measured"
    row, = data["prototypes"]
    assert row["name"] == "shadow_probe"
    assert row["tris"] == 2
    assert row["resolved"] == 0.996


@pytest.mark.parametrize(
    "name, resolved, width, reported_resolved, expected_code",
    [
        ("shadow_probe", 0.70, 0.20, 0.70, 0),
        ("shadow_probe", math.nextafter(0.70, 0), 0.20, 0.70, 1),
        ("lamp_probe", 0.90, 0.20, 0.90, 1),
        ("lamp_probe", math.nextafter(0.90, 0), 0.20, 0.90, 0),
        ("lamp_probe", 0.90, math.nextafter(0.20, 0), 0.90, 0),
        ("lamp_old_concrete_9m", 0.90, 0.20, 0.90, 0),
    ],
    ids=["at-70", "below-70", "at-90-and-20", "below-90", "below-20", "family-exception"],
)
def test_check_uses_unrounded_measurements(
    tmp_path, monkeypatch, capsys, name, resolved, width, reported_resolved, expected_code,
):
    report = tmp_path / "audit.json"
    probe = shadow_probe([(name, (4,))])
    monkeypatch.setattr(thin_shadow_audit, "load_glb", lambda path: probe)
    monkeypatch.setattr(thin_shadow_audit, "measure", lambda *_: {
        "width": width, "survive_bias": 0.5, "resolved": resolved,
        "median_sample_count": 4,
        "azimuths": [{"azimuth_deg": az, "status": "measured", "raster_pixels": 1}
                     for az in thin_shadow_audit.AZIMUTHS],
    })
    monkeypatch.setattr(sys, "argv", ["audit", "--out", str(report), "--check"])

    assert thin_shadow_audit.main() == expected_code

    row, = json.loads(report.read_text(encoding="utf-8"))["prototypes"]
    assert row["resolved"] == reported_resolved
    assert row["shadow_width_m"] == 0.20
    expected_names = [name] if expected_code else []
    assert capsys.readouterr().out.splitlines()[-1].endswith(
        f"{expected_code} disagreements {expected_names}"
    )
