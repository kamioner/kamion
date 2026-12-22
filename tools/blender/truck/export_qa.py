"""Pure (bpy-free) guards shared by the truck export / QA scripts.

The Blender scripts (exterior/a6_export.py, interior/a6_export.py, exterior/scene.py, fit_render.py)
import this module; keeping the fixed logic here without `import bpy` lets the logic tests run under
plain pytest (tests/blender/test_naprawy_eksport_truck_s25.py) — no Blender process needed.

Groups GR-Q..GR-V from artifacts/mistral-potwierdz-mapa-s25/potwierdzone.tsv.
"""
import glob
import os

# GR-Q: the interior export names the windscreen + door glazing CAB_Glass_Windows; CAB_Glass is only
# the cluster cover glass (2 triangles) — interior/a6_export.py group_of().
INTERIOR_GLASS_GROUP = "CAB_Glass_Windows"


def pick_interior_glass(objects):
    """GR-Q: the imported interior-FBX object carrying the glazing (CAB_Glass_Windows*).

    A bare startswith("CAB_Glass") can pick the CAB_Glass cluster cover first, the windscreen
    comparison then measures nothing (glass_interface.json samples=0) and the export still exits 0.
    Fails loudly when the glazing object is absent."""
    for o in objects:
        if o.name.startswith(INTERIOR_GLASS_GROUP):
            return o
    raise SystemExit(f"glass_interface: no {INTERIOR_GLASS_GROUP}* object in the imported interior FBX")


def require_glass_samples(cmp_):
    """GR-Q: the measured windscreen comparison must actually hit the glass (samples > 0)."""
    s = (cmp_.get("interior_windscreen_behind_exterior_m") or {}).get("samples") or 0
    if s <= 0:
        raise SystemExit("glass_interface: windscreen comparison hit no glass (samples=0)")
    return s


def swap_materials(mesh, new_mats):
    """GR-T: replace every material slot of `mesh` with `new_mats` WITHOUT losing per-face material_index.

    In Blender 4.x Mesh.materials.clear() resets face material_index (AGENT-RULES: never a bare
    clear()), so a clear()+append() silently paints every face with slot 0. Save the indices first,
    restore them after the new slots are appended (the same idiom as exterior/a6_export.py:749)."""
    faces = list(mesh.polygons)
    old = [p.material_index for p in faces]
    mesh.materials.clear()
    for m in new_mats:
        mesh.materials.append(m)
    n = len(mesh.materials)
    for p, i in zip(faces, old):
        p.material_index = min(i, n - 1) if n else 0


def front_y_max(points):
    """GR-S: the bumper front (A2 forward y) = max y over the lower-group hull points.

    scene.py hard-coded bumper_y = 1.522 while the measured lower hull / body.face_y give ~1.417 m
    (~0.10 m too optimistic in the visibility metrics). Empty input = no 'lower' meshes -> error."""
    ys = [p.y for p in points]
    if not ys:
        raise ValueError("front_y_max: no points (no 'lower' group meshes in the scene)")
    return max(ys)


def collect_keep_maps(out_dir, flag, pattern):
    """GR-V: a --keep-* flag must keep a NON-EMPTY set of its OWN committed maps, else fail naming
    that flag. (Was: --keep-leather-maps unchecked; the raise sat in the plastic branch, checked the
    shared dict and named the leather flag.)"""
    root = os.path.join(out_dir, "textures")
    files = sorted(glob.glob(os.path.join(root, "*", pattern)))
    if not files:
        raise FileNotFoundError(f"{flag}: no {pattern} under {root}")
    return {f: open(f, "rb").read() for f in files}
