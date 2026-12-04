"""Regression cases for the exterior Atlas audit, using Blender mesh/UV data."""

from pathlib import Path


REPO = Path(__file__).resolve().parents[2]
PAINT = "MI_Ext_Paint"


def quad(x, y, size):
    return ((x, y), (x + size, y), (x + size, y + size), (x, y + size))


def make_object(name, faces, material=PAINT):
    import bpy

    vertices, polygons = [], []
    for face in faces:
        polygons.append(tuple(range(len(vertices), len(vertices) + len(face))))
        vertices.extend((u, v, 0) for u, v in face)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], polygons)
    mesh.materials.append(bpy.data.materials.get(material) or bpy.data.materials.new(material))
    atlas = mesh.uv_layers.new(name="Atlas")
    for loop in mesh.loops:
        atlas.data[loop.index].uv = vertices[loop.vertex_index][:2]
    return bpy.data.objects.new(name, mesh)


def cases():
    base = quad(.125, .125, .5)
    panel = make_object("Panel", [base])
    yield "disjoint", [panel, make_object("Separate", [quad(.75, .75, .25)])], 0
    yield "edge_touch", [panel, make_object("Edge", [quad(.625, .125, .5)])], 0
    yield "corner_touch", [panel, make_object("Corner", [quad(.625, .625, .25)])], 0
    yield "partial", [panel, make_object("Partial", [quad(.5, .5, .5)])], 1 / 64
    yield "coincident", [panel, make_object("Coincident", [base[::-1]])], 1 / 4
    yield "contained", [panel, make_object("Contained", [quad(.25, .25, .125)])], 1 / 64
    yield "same_object", [make_object("Disconnected", [base, base])], 1 / 4
    yield "other_slot", [panel, make_object("Trim", [base], "MI_Ext_Trim")], 0
    yield "wheel_reuse", [panel, make_object("WHEEL_FR_LOD0", [base])], 0
    yield "caliper_reuse", [panel, make_object("STEER_FR_LOD0", [base])], 0
    # Their AABBs coincide, but the triangles meet only on the diagonal.
    yield "diagonal_touch", [make_object("Lower", [base[:3]]),
                             make_object("Upper", [(base[0], base[2], base[3])])], 0


def test_exterior_uv_overlap():
    import shutil
    import subprocess
    import pytest

    blender = shutil.which("blender")
    if blender is None:
        pytest.skip("Blender is required for the exterior UV audit")
    result = subprocess.run(
        [blender, "-b", "--factory-startup", "--python-exit-code", "1", "--python", str(Path(__file__).resolve())],
        cwd=REPO, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=60,
    )
    print(result.stdout)
    assert result.returncode == 0, result.stdout


if __name__ == "__main__":
    import math
    import sys

    sys.path.insert(0, str(REPO / "tools/blender/truck/exterior"))
    from check_export import uv_overlaps

    for label, objects, expected in cases():
        overlaps = uv_overlaps(objects)
        areas = list(overlaps.get(PAINT, {}).values())
        assert len(areas) == bool(expected) and set(overlaps) <= {PAINT}, (label, overlaps)
        area = sum(areas)
        assert math.isclose(area, expected, rel_tol=1e-12), (label, area, expected)
        print(f"B-291 {label}: {area:.9g} UV^2")
