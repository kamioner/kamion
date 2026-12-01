"""Build the Supraśl landmark prototypes from surveyed envelopes and authored profiles."""
from __future__ import annotations

import hashlib
import json
import math
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_radule_church import GLB, M, REPO, SurfaceMesh, Vector, clip, np
from make_grajewo_church import arch_points, beam, disc, ring_face, rings

LANDMARKS = REPO / "art-source/world/landmarks"
ORIGIN = np.array([790283, 602367])
BRICK, WHITE, TILE, METAL, DARK = "brick_red", "plaster_white", "roof_tiles_red", "roof_sheet_grey", "fence_anthracite"
SURVEY = LANDMARKS / "suprasl_church/survey.json"

# WORKING_VALUE: profiles read from Commons 02/03/04. Tops and spring points
# come from the corresponding LoD2 conical face groups.
CORNER = ((0, 1), (.56, .98), (.58, 1.10), (.65, 1.11), (.75, .70), (.82, .46),
          (.875, .47), (.922, .24), (.966, .072), (1, .035))
CENTRAL = ((0, 1), (.27, .99), (.30, 1.07), (.40, .80), (.43, .52), (.62, .51),
           (.66, .64), (.71, .48), (.81, .39), (.84, .48), (.93, .12), (1, .036))
# (height fraction, radial scale, rectangle-to-circle blend), based on Commons 03.
BELL = ((0, 1, 0), (.027, 1.03, .02), (.08, 1.02, .16), (.17, .95, .50),
        (.23, .79, .84), (.29, .55, 1), (.43, .52, 1), (.46, .55, 1),
        (.50, .46, 1), (.88, .13, 1), (.92, .17, 1), (.98, .06, 1), (1, .025, 1))


def canonical_ring(raw):
    return np.asarray(raw[:-1], float)


def face_frame(points):
    normal = sum((Vector(p).cross(Vector(q)) for p, q in
                  zip(points, np.roll(points, -1, axis=0))), Vector()).normalized()
    axis = Vector((0, 0, 1)).cross(normal).normalized()
    uv = points @ np.array(axis)
    mid = (uv.min() + uv.max()) / 2
    centre = Vector(points[0])
    centre += axis * (mid - centre.dot(axis))
    centre.z = 0

    def project(x, z, offset=0):
        return centre + axis * x + Vector((0, 0, z)) + normal * offset

    return project, (uv.max() - uv.min()) / 2, normal


def window(mesh, project, x, z, w, h, fine):
    def panel(hw, lo, hi, offset, mat):
        mesh.face([project(x + dx, y, offset) for dx, y in
                   ((-hw, lo), (hw, lo), (hw, hi), (-hw, hi))], mat)

    if fine:
        panel(w * .61, z - .12, z + h + .14, .025, WHITE)
    panel(w / 2, z, z + h, .055, DARK)
    if fine:
        panel(.035, z, z + h, .077, WHITE)
        panel(w / 2, z + h * .54, z + h * .54 + .065, .077, WHITE)


def arch_panel(mesh, project, x, z, spring, r, level, *, blind=False):
    n = 8 if level == 0 else 4
    inner = arch_points(x, z, spring, r, n)
    outer = arch_points(x, z - .13, spring, r + .14, n)
    mesh.face([project(*p, .06) for p in inner], WHITE if blind else DARK)
    if level == 0:
        ring_face(mesh, project, inner, outer, WHITE, .10)


def crown(mesh, tip, group, central, level):
    base = np.concatenate(group)
    x, y, top = tip
    eaves = np.unique(base[base[:, 2] < top - .5], axis=0)
    z = float(np.median(eaves[:, 2]))
    radius = float(np.max(np.linalg.norm(eaves[:, :2] - [x, y], axis=1)))
    profile = CENTRAL if central else CORNER
    if level == 1:
        indices = (0, 2, 4, 6, 8, 10, 11) if central else (0, 2, 4, 6, 9)
        profile = [profile[i] for i in indices]
    if level == 2:
        base_z = 19.5 if central else -2.35
        rings(mesh, [(x, y, base_z, radius), (x, y, z+2., radius)], BRICK, sides=6, cap=False)
        rings(mesh, [(x, y, z+2., radius), (x, y, top, .03)], METAL, sides=6, cap=False)
        return
    split = .27 if central else .56
    # Loft from the surveyed masonry rim; its vertices vary slightly in z.
    ordered = np.argsort(np.arctan2(eaves[:, 1] - y, eaves[:, 0] - x))
    eaves = eaves[ordered] - [0, 0, .06]
    offsets = eaves[:, :2] - [x, y]
    drum_top = np.column_stack((np.array([x, y]) + offsets * .99, np.full(len(eaves), z + (top-z)*split)))
    for k in range(len(eaves)):
        j = (k+1) % len(eaves)
        surface = [eaves[k], eaves[j], drum_top[j], drum_top[k]]
        mesh.face(surface, WHITE)
        if level == 0 and k % 2 == 0:
            project, half, _ = face_frame(np.array(surface))
            if half > .20:
                h = (top-z)*split
                arch_panel(mesh, project, 0, max(eaves[k,2], eaves[j,2]) + .13*h, z + .74*h, half * .37, level)
    profile = [(split, .99)] + [(h, r) for h, r in profile if h > split]
    hoops = [np.column_stack((np.array([x, y]) + offsets*r, np.full(len(eaves), z + (top-z)*h)))
             for h, r in profile]
    for a, b in zip(hoops, hoops[1:]):
        for k in range(len(eaves)):
            j = (k+1) % len(eaves)
            mesh.face([a[k], a[j], b[j], b[k]], METAL)
    if level == 0:
        # Simple wrought cross. Overall tip height retains the LoD2 datum.
        beam(mesh, (x, y, top - .69), (x, y, top), .085, DARK)
        beam(mesh, (x, y - .27, top - .20), (x, y + .27, top - .20), .078, DARK)


def gate_crown(mesh, roof_faces, level):
    """Seat the lower bulb on all four surveyed eaves before rounding the profile."""
    data = np.unique(np.concatenate(roof_faces), axis=0)
    eaves = data[data[:, 2] < data[:, 2].min() + .10]
    tip = data[data[:, 2].argmax()]
    centre = eaves.mean(axis=0)
    angles = np.arctan2(eaves[:, 1] - centre[1], eaves[:, 0] - centre[0])
    assert len(eaves) == 4, "Expected four surveyed eave corners for the gate roof"
    eaves = eaves[np.argsort(angles)]
    shape = np.concatenate([np.linspace(a, b, (4, 2, 1)[level], endpoint=False)
                            for a, b in zip(eaves, np.roll(eaves, -1, axis=0))])
    offsets = shape[:, :2] - centre[:2]
    directions = offsets / np.linalg.norm(offsets, axis=1)[:, None]
    round_radius = min(np.linalg.norm(eaves[:, :2] - centre[:2], axis=1)) * .78
    h = tip[2] - centre[2]
    profile = BELL if level == 0 else [BELL[i] for i in ((0, 2, 4, 5, 7, 9, 12) if level == 1 else (0, 4, 5, 12))]
    hoops = []
    for z, radius, blend in profile:
        xy = centre[:2] + radius * (offsets * (1-blend) + round_radius * directions * blend)
        heights = shape[:, 2]*(1-blend) + centre[2]*blend + h*z - .025
        hoops.append(np.column_stack((xy, heights)))
    for a, b in zip(hoops, hoops[1:]):
        for j in range(len(shape)):
            k = (j+1) % len(shape)
            mesh.face([a[j], a[k], b[k], b[j]], METAL)
    if level == 0:
        x, y = centre[:2]
        top = tip[2]
        beam(mesh, (x, y, top - .69), (x, y, top), .085, DARK)
        beam(mesh, (x, y - .27, top - .20), (x, y + .27, top - .20), .078, DARK)


def church_wall(mesh, points, level):
    project, half, normal = face_frame(points)
    lo, hi = points[:, 2].min(), points[:, 2].max()
    # LoD2 marks vertical gable faces as walls, visible as white panels in Commons 04.
    plaster = lo >= 18 and half > 2.0
    face = points.copy()
    face[face[:, 2] < .01, 2] = -2.35
    main_gable = lo < .2 and hi > 26 and half > 4
    if main_gable:
        axis = Vector((0, 0, 1)).cross(normal)
        uv = face @ np.array(axis)
        mid = (uv.min()+uv.max())/2
        outline = [Vector((x-mid, z)) for x, z in zip(uv, face[:, 2])]
        for sign, mat in ((-1, BRICK), (1, WHITE)):
            mesh.face([project(*p) for p in clip(outline, 1, 21.24, sign)], mat, normal=normal)
    else:
        mesh.face(face, WHITE if plaster else BRICK)
    if level == 2 or normal.length < .5:
        return
    if plaster and hi - lo > 4:
        for x in (-half*.46, 0, half*.46):
            arch_panel(mesh, project, x, lo+.45, lo+2.55, .28, level, blind=True)
    elif lo < .2 and hi > 15 and half > 3.75:
        # Large nave walls between the corner towers. Vary portal and window pattern by orientation.
        if abs(normal.x) > .72:
            arch_panel(mesh, project, 0, .35, 7.0, 1.27, level)
            for x in (-half*.55, half*.55):
                disc(mesh, project, x, 11.8, .54, 12 if level == 0 else 6, WHITE, .055)
        else:
            for x in (-half*.60, 0, half*.60):
                arch_panel(mesh, project, x, 4.65, 11.7, .74, level)
        if level == 0:
            frieze_z = min(hi - 2.1, 17.1)
            for x in np.linspace(-half+.8, half-.8, max(2, round(2*half/1.45))):
                arch_panel(mesh, project, x, frieze_z, frieze_z+.42, .29, 1)


def gate_wall(mesh, points, level):
    project, half, normal = face_frame(points)
    floor = points[:, 2] < .02
    top = points[:, 2].max()
    if floor.any() and abs(normal.x) > .8:
        # Two long portals face across the gate. Cut the opening into each face.
        radius, spring = 1.65, 3.95
        opening = arch_points(0, -2.35, spring, radius, 10 if level == 0 else 5)
        axis = Vector((0, 0, 1)).cross(normal)
        limits = np.array([Vector(p).dot(axis) for p in points])
        mid = (limits.min() + limits.max()) / 2
        upper = clip([Vector((u-mid, z)) for u, z in zip(limits, points[:, 2])], 1, 8.5, 1)
        lower = [(-half, -2.35)] + opening + [(half, -2.35), (half, 8.5), (-half, 8.5)]
        for polygon in (lower, upper):
            mesh.face([project(*p) for p in polygon], WHITE, normal=normal)
        if level < 2:
            outer = arch_points(0, -2.35, spring, radius+.25, len(opening)-3)
            ring_face(mesh, project, opening, outer, WHITE, .18)
            arch_panel(mesh, project, 0, 10.83, 14.72, 1.00, level)
            for x in (-half*.7, half*.7):
                window(mesh, project, x, 3.55, 1.05, 1.52, level == 0)
            for h, span in ((8.8, half), (16.88, half*.56)):
                for z, width, out in ((h, .18, .24), (h+.18, .12, .15)):
                    mesh.face([project(-span, z, out), project(span, z, out),
                               project(span, z+width, out), project(-span, z+width, out)], WHITE)
                    mesh.face([project(span, z+width, out), project(span, z+width, 0),
                               project(-span, z+width, 0), project(-span, z+width, out)], WHITE)
            if level == 0:
                for x in (-half*.94, -half*.36, half*.36, half*.94):
                    a, b = x-.24, x+.24
                    mesh.extrude([project(a, .6), project(b, .6), project(b, 8.75), project(a, 8.75)],
                                 [project(a, .6, .20), project(b, .6, .20), project(b, 8.75, .20), project(a, 8.75, .20)], WHITE)
    else:
        points = points.copy()
        points[floor, 2] = -2.35
        mesh.face(points, WHITE)
        if level == 0 and points[:, 2].min() > 9.5 and half > 2:
            arch_panel(mesh, project, 0, 10.86, top - 1.55, .95, level)


def gate_vault(mesh, geometry, feature, level):
    portals = []
    for raw in geometry["Wall"]:
        points = canonical_ring(raw) - [*feature["anchor"], 0]
        frame, _, normal = face_frame(points)
        if points[:, 2].min() < .02 and abs(normal.x) > .8:
            portals.append((frame, normal.x))
    west, east = [entry[0] for entry in sorted(portals, key=lambda p: p[1])]
    outline = arch_points(0, -2.35, 3.95, 1.65, 10 if level == 0 else 5)
    for a, b in zip(outline[1:], outline[2:] + outline[:1]):
        flipped_a, flipped_b = (-a[0], a[1]), (-b[0], b[1])
        mesh.face([east(*a), west(*flipped_a), west(*flipped_b), east(*b)], WHITE)


def wing_wall(mesh, points, level, storeys):
    project, half, normal = face_frame(points)
    lo, hi = points[:, 2].min(), points[:, 2].max()
    face = points.copy()
    face[face[:, 2] < .01, 2] = -2.35
    mesh.face(face, WHITE)
    if level == 2 or hi - lo < 5 or abs(normal.z) > .1 or half < 1.6:
        return
    count = max(1, round(2*half / (3.85 if level == 0 else 5.2)))
    xs = np.linspace(-half + half/count, half - half/count, count)
    for z in np.arange(2.0, min(hi - 2, lo + 3.2*storeys), 3.2):
        for x in xs:
            window(mesh, project, x, z, .91, 1.55, level == 0)


def surveyed_volume(mesh, geometry, anchor, wall, roof, foot):
    """Budget silhouette. Span the longest edge of the surveyed footprint with a gable."""
    points = np.concatenate([canonical_ring(r) for r in geometry["Ground"]])[:, :2] - anchor
    edges = np.roll(points, -1, axis=0) - points
    tangent = edges[np.argmax(np.linalg.norm(edges, axis=1))]
    tangent /= np.linalg.norm(tangent)
    lateral = np.array([-tangent[1], tangent[0]])
    u, v = points @ tangent, points @ lateral
    width = v.max()-v.min()
    if wall == BRICK:
        # The corner towers supply the extremal widths and the eastern apse in close LODs.
        u = np.clip(u, u.min()+2.9, u.max()-2.9)
        v = np.clip(v, v.min()+1.4, v.max()-1.4)
    mid = (v.min()+v.max())/2
    top = max(p[2] for r in geometry["Roof"] for p in r) if wall != BRICK else 27.8
    eave = top - width*.31 if wall != BRICK else 19.9

    def p(x, y, z):
        return (*((x*tangent) + (y*lateral)), z)

    a, b = u.min(), u.max()
    c, d = v.min(), v.max()
    mesh.prism([p(a,c,0)[:2], p(b,c,0)[:2], p(b,d,0)[:2], p(a,d,0)[:2]], foot, eave, wall)
    mesh.face([p(a,c,eave), p(a,mid,top), p(a,d,eave)], WHITE)
    mesh.face([p(b,d,eave), p(b,mid,top), p(b,c,eave)], WHITE)
    mesh.face([p(a,c,eave), p(b,c,eave), p(b,mid,top), p(a,mid,top)], roof)
    mesh.face([p(a,mid,top), p(b,mid,top), p(b,d,eave), p(a,d,eave)], roof)


def build(mesh, part, geometry, feature, level):
    coarse = level == 2 and part != "gate"
    if coarse:
        surveyed_volume(mesh, geometry, feature["anchor"], BRICK if part == "church" else WHITE, TILE, -2.35)
    for raw in [] if coarse else geometry["Wall"]:
        points = canonical_ring(raw) - [*feature["anchor"], 0]
        if part == "church":
            church_wall(mesh, points, level)
        elif part == "gate":
            gate_wall(mesh, points, level)
        else:
            wing_wall(mesh, points, level, feature["storeys"] or 2)
    if part == "gate":
        gate_vault(mesh, geometry, feature, level)
    domes = {}
    gate_roof = []
    for raw in geometry["Roof"]:
        points = canonical_ring(raw) - [*feature["anchor"], 0]
        z = points[:, 2]
        is_church_helm = part == "church" and z.max() > 26 and z.min() > 24
        if part == "gate" and z.min() > 16:
            gate_roof.append(points)
        elif is_church_helm and z.max()-z.min() > 6:
            tip = tuple(points[z.argmax()].round(2))
            domes.setdefault(tip, []).append(points)
        elif not coarse:
            mesh.face(points, METAL if part == "gate" else TILE)
    for tip, group in sorted(domes.items()):
        crown(mesh, tip, group, tip[2] > 45, level)
    if gate_roof:
        gate_crown(mesh, gate_roof, level)


def export(part, geometry, feature):
    name = "suprasl_" + part
    prototype = "landmark_" + name
    directory = LANDMARKS / name
    d = json.loads((directory / "dims.json").read_text(encoding="utf-8"))
    ring = feature["geometry"]["coordinates"][0][0]
    feature["anchor"] = ORIGIN + d["axis"]["origin_en"]
    feature["storeys"] = feature["properties"]["storeys"]
    glb = GLB(M)
    tris, materials = [], set()
    for level, limit in enumerate(d["budget"]):
        mesh = SurfaceMesh()
        build(mesh, part, geometry, feature, level)
        primitives = list(mesh.primitives(Vector((0, 0, 0))))
        count = sum(len(p["T"]) for p in primitives)
        if not 0 < count <= limit:
            raise ValueError(f"{name} LOD{level}: {count}/{limit}")
        glb.add_mesh(prototype + (f".lod{level}" if level else ""), primitives)
        tris.append(count)
        materials.update(p["mat"] for p in primitives)
    payload = glb.bytes({"asset": name})
    (directory / f"{name}.glb").write_bytes(payload)
    meta = {
        "prototype": prototype,
        "glb_sha256": hashlib.sha256(payload).hexdigest(),
        "dims_sha256": hashlib.sha256(json.dumps(d, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
        "tris": tris,
        "materials": sorted(materials),
        "footprint_local_en": (np.asarray(ring) - ORIGIN).round(3).tolist(),
    }
    (directory / f"{name}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8")
    print(name, tris, flush=True)


if __name__ == "__main__":
    data = json.loads(SURVEY.read_text(encoding="utf-8"))
    features = {f["id"][5:]: f for f in data["buildings"]["features"]}
    for part, bdot_id in data["building_ids"].items():
        export(part, data["surfaces"][part], features[bdot_id])
