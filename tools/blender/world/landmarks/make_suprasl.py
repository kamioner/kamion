"""Build the Supraśl landmark prototypes from surveyed envelopes and authored profiles."""
from __future__ import annotations

import hashlib
import json
import math
from pathlib import Path
import sys

from mathutils.geometry import tessellate_polygon

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_radule_church import GLB, M, REPO, SurfaceMesh, Vector, clip, np
from make_grajewo_church import arch_points, beam, box, disc, ring_face, rings

LANDMARKS = REPO / "art-source/world/landmarks"
ORIGIN = np.array([790283, 602367])
BRICK, WHITE, TILE, METAL, DARK = "brick_red", "suprasl_lime", "roof_tiles_red", "grajewo_roof_graphite", "fence_anthracite"
TRIM, STONE, WOOD, GOLD = "plaster_light", "plinth_grey", "wood_planks_stain", "suprasl_gilt"
SURVEY = LANDMARKS / "suprasl_church/survey.json"

# WORKING_VALUE: profiles read from Commons 02/03/04. Tops and spring points
# come from the corresponding LoD2 conical face groups.
CORNER = ((0, 1), (.44, .98), (.47, 1.08), (.54, 1.05), (.64, .77), (.73, .41),
          (.79, .37), (.84, .43), (.90, .28), (.96, .07), (1, .025))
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
    mesh.face([project(*p, .125 if blind else .06) for p in inner], TRIM if blind else DARK)
    if level == 0:
        ring_face(mesh, project, inner, outer, WHITE, .17 if blind else .10)


def loft(mesh, hoops, mat, centre, *, vertical=False):
    """Share the profile and circumferential tangent at each ring vertex."""
    for i, (a, b) in enumerate(zip(hoops, hoops[1:])):
        prev, nxt = hoops[max(i-1, 0)], hoops[min(i+2, len(hoops)-1)]
        for j in range(len(a)):
            k = (j+1) % len(a)
            pts = (a[j], a[k], b[k], b[j])
            normals = []
            for h, row, along in ((j, a, b[j]-prev[j]), (k, a, b[k]-prev[k]),
                                  (k, b, nxt[k]-a[k]), (j, b, nxt[j]-a[j])):
                tangent = Vector(row[(h+1) % len(a)] - row[h-1])
                radial = Vector((*((row[h, :2]-centre[:2])), 0))
                normals.append(radial.normalized() if vertical else tangent.cross(Vector(along)).normalized())
            keys = {tuple(Vector(p)): n for p, n in zip(pts, normals)}
            mesh.face(pts, mat, vertex_normal=lambda p, lookup=keys: lookup[tuple(p)])


def cross_finial(mesh, x, y, top, mat):
    beam(mesh, (x, y, top-.92), (x, y, top), .085, mat)
    beam(mesh, (x, y-.42, top-.27), (x, y+.42, top-.27), .095, mat)
    beam(mesh, (x, y-.17, top-.60), (x, y+.17, top-.52), .052, mat)


def crown(mesh, tip, group, central, level):
    base = np.concatenate(group)
    x, y, top = tip
    eaves = np.unique(base[base[:, 2] < top - .5], axis=0)
    # Corner eaves from the survey repeat XY with different heights. Keep the
    # highest point of each column and use its common spring level.
    by_xy = {}
    for point in sorted(eaves, key=lambda p: p[2]):
        by_xy[tuple(point[:2].round(2))] = point
    eaves = np.array(list(by_xy.values()))
    z = float(eaves[:, 2].max()) if not central else float(np.median(eaves[:, 2]))
    radius = float(np.median(np.linalg.norm(eaves[:, :2] - [x, y], axis=1)))
    profile = CENTRAL if central else CORNER
    if level == 1:
        indices = (0, 2, 4, 6, 8, 10, 11) if central else (0, 2, 4, 8, 10)
        profile = [profile[i] for i in indices]
    if level == 2:
        base_z = 19.5 if central else -2.35
        rings(mesh, [(x, y, base_z, radius), (x, y, z+2., radius)], BRICK, sides=6, cap=False)
        rings(mesh, [(x, y, z+2., radius), (x, y, top, .03)], METAL, sides=6, cap=False)
        return
    split = .27 if central else .44
    # Loft from the surveyed masonry rim; its vertices vary slightly in z.
    ordered = np.argsort(np.arctan2(eaves[:, 1] - y, eaves[:, 0] - x))
    if level == 1 and not central:
        ordered = ordered[np.linspace(0, len(ordered), 10, endpoint=False, dtype=int)]
    eaves = eaves[ordered]
    if not central:
        eaves[:, 2] = z
    eaves -= [0, 0, .14]
    offsets = eaves[:, :2] - [x, y]
    drum_top = np.column_stack((np.array([x, y]) + offsets * .99, np.full(len(eaves), z + (top-z)*split)))
    for k in range(len(eaves)):
        j = (k+1) % len(eaves)
        surface = [eaves[k], eaves[j], drum_top[j], drum_top[k]]
        mesh.face(surface, WHITE)
        if level == 0 and (central or k % 3 == 0):
            project, half, _ = face_frame(np.array(surface))
            if half > .20:
                h = (top-z)*split
                arch_panel(mesh, project, 0, max(eaves[k,2], eaves[j,2]) + .13*h, z + .74*h, half * .37, level)
    profile = [(split, .99)] + [(h, r) for h, r in profile if h > split]
    roof_top = top - .80
    hoops = [np.column_stack((np.array([x, y]) + offsets*r,
                              np.full(len(eaves), z + (roof_top-z)*h + (top-roof_top)*split)))
             for h, r in profile]
    loft(mesh, hoops, METAL, (x, y))
    cross_finial(mesh, x, y, top, GOLD)


def gate_crown(mesh, roof_faces, level):
    """Seat the lower bulb on all four surveyed eaves before rounding the profile."""
    data = np.unique(np.concatenate(roof_faces), axis=0)
    eaves = data[data[:, 2] < data[:, 2].min() + .10]
    tip = data[data[:, 2].argmax()]
    centre = eaves.mean(axis=0)
    angles = np.arctan2(eaves[:, 1] - centre[1], eaves[:, 0] - centre[0])
    assert len(eaves) == 4, "Expected four surveyed eave corners for the gate roof"
    eaves = eaves[np.argsort(angles)]
    shape = np.concatenate([np.linspace(a, b, (5, 2, 1)[level], endpoint=False)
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
    loft(mesh, hoops, METAL, centre)
    if level == 0:
        x, y = centre[:2]
        cross_finial(mesh, x, y, tip[2]+.82, GOLD)
        for i in range(0, len(shape), len(shape)//4):
            edge = len(shape)//8
            j, k = (i+edge-1) % len(shape), (i+edge+1) % len(shape)
            frame, _, _ = face_frame(np.array([hoops[6][j], hoops[6][k], hoops[7][k], hoops[7][j]]))
            z = (hoops[6][j, 2]+hoops[7][j, 2])/2
            disc(mesh, frame, 0, z, .43, 16, TRIM, .23)
            disc(mesh, frame, 0, z, .33, 16, DARK, .25)
            beam(mesh, frame(0, z-.32, .27), frame(0, z+.32, .27), .065, TRIM)
            beam(mesh, frame(-.32, z, .27), frame(.32, z, .27), .065, TRIM)


def reveal(mesh, project, inner, depth, masonry, back, *, rim_offset):
    for a, b in zip(inner, inner[1:] + inner[:1]):
        mesh.face([project(*a, rim_offset), project(*b, rim_offset),
                   project(*b, -depth), project(*a, -depth)], masonry)
    mesh.face([project(*p, -depth) for p in inner], back)


def wall_outline(points, project, normal):
    axis = Vector((0, 0, 1)).cross(normal)
    return [Vector(((Vector(p)-project(0, 0)).dot(axis), p[2])) for p in points]


def cut_arch(mesh, outline, project, normal, opening, masonry):
    """Split the wall at the lintel band, then triangulate the arch surround."""
    head = max(p[1] for p in opening) + .04
    floor = opening[0][1]
    lower = clip(outline, 1, head, -1)
    half_left, half_right = min(p[0] for p in lower), max(p[0] for p in lower)
    sill = clip(lower, 1, floor, -1)
    for ring in (sill, clip(outline, 1, head, 1),
                 [(half_left, floor), *opening[:1], *opening[:1:-1], opening[1],
                  (half_right, floor), (half_right, head), (half_left, head)]):
        mesh.face([project(*p) for p in ring], masonry, normal=normal)


def church_wall(mesh, points, level, tower_centres):
    project, half, normal = face_frame(points)
    lo, hi = points[:, 2].min(), points[:, 2].max()
    # LoD2 marks vertical gable faces as walls, visible as white panels in Commons 04.
    plaster = lo >= 18 and half > 2.0
    face = points.copy()
    face[face[:, 2] < .01, 2] = -2.35
    main_gable = lo < .2 and hi > 26 and half > 4
    is_nave = lo < .2 and hi > 15 and half > 3.75
    portal = is_nave and abs(normal.x) > .72 and level == 0
    if portal:
        # WORKING_VALUE: the three treads end at the door threshold. The
        # west-side NMT samples in the approach are 0.03–0.09 m below the anchor.
        threshold = .29
        opening = arch_points(0, threshold, 5.85, 1.28, 12)
        cut_arch(mesh, wall_outline(face, project, normal), project, normal, opening, BRICK)
        reveal(mesh, project, opening, .57, TRIM, WOOD, rim_offset=.13)
        ring_face(mesh, project, opening, arch_points(0, threshold, 5.85, 1.55, 12), TRIM, .13)
        for i in range(3):
            step = [project(x, threshold-i*.13, d) for x, d in
                    ((-1.62, 0), (-1.62, .46+i*.39), (1.62, .46+i*.39), (1.62, 0))]
            mesh.extrude([p-Vector((0, 0, .28)) for p in step], step, STONE)
    if main_gable:
        outline = wall_outline(face, project, normal)
        if not portal:
            mesh.face(face, BRICK)
        gable = clip(outline, 1, 21.24, 1)
        spring, apex = 21.3, hi-.22
        span = max(p[0] for p in gable) * .94
        curved = [(span*t, spring+(apex-spring)*(1-abs(t))**.81) for t in np.linspace(1, -1, 15)]
        mesh.face([project(*p, .06) for p in curved], WHITE)
        for a, b in zip(curved, curved[1:]):
            mesh.face([project(a[0], a[1]-.16, .14), project(b[0], b[1]-.16, .14),
                       project(b[0], b[1]-.35, .14), project(a[0], a[1]-.35, .14)], TRIM, normal=normal)
        for x in (-span*.30, 0, span*.30):
            arch_panel(mesh, project, x, spring+.44, spring+(apex-spring)*(.58 if x else .76),
                       .24, level, blind=True)
    elif not portal:
        centre = min(tower_centres, key=lambda p: np.linalg.norm(p[:2]-points[0, :2]))
        radial = lambda p: Vector((p.x-centre[0], p.y-centre[1], 0)).normalized()
        is_round = half < 1 and 25.9 < hi < 27.5 and all(
            1.4 < np.linalg.norm(p[:2]-centre[:2]) < 2.8 for p in points)
        if is_round:
            face[face[:, 2] > 25.8, 2] = 27.43
        mesh.face(face, WHITE if plaster else BRICK, vertex_normal=radial if is_round else None)
    if level == 2 or normal.length < .5:
        return
    if plaster and hi - lo > 4:
        for x in (-half*.46, 0, half*.46):
            arch_panel(mesh, project, x, lo+.45, lo+2.55, .28, level, blind=True)
    elif is_nave:
        # Large nave walls between the corner towers. Vary portal and window pattern by orientation.
        if abs(normal.x) > .72:
            if not portal:
                arch_panel(mesh, project, 0, .35, 6.0, 1.28, level)
            for x in (-half*.55, half*.55):
                disc(mesh, project, x, 11.8, .54, 12 if level == 0 else 6, WHITE, .055)
        else:
            for x in (-half*.60, 0, half*.60):
                arch_panel(mesh, project, x, 4.65, 11.7, .74, level)
        if level == 0:
            for x in np.arange(-half+.72, half-.56, .88):
                for z in (1.1, 2.0, 2.9):
                    if portal and abs(x) < 1.79:
                        continue
                    mesh.face([project(x+dx, z+dz, .014) for dx, dz in
                               ((-.42, 0), (0, -.42), (.42, 0), (0, .42))],
                              "suprasl_zendrowka")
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
        opening = arch_points(0, -2.35, spring, radius, 12 if level == 0 else 5)
        points = points.copy()
        points[floor, 2] = -2.35
        outline = wall_outline(points, project, normal)
        cut_arch(mesh, outline, project, normal, opening, WHITE)
        if level < 2:
            outer = arch_points(0, -2.35, spring, radius+.25, len(opening)-3)
            ring_face(mesh, project, opening, outer, TRIM, .18)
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
                # Volutes rise from the surveyed lower roof to the upper tower.
                for sign in (-1, 1):
                    profile = [(sign*(half-.36-2.85*t), 9.93+2.55*t**3) for t in np.linspace(0, 1, 8)]
                    for a, b in zip(profile, profile[1:]):
                        mesh.face([project(a[0], 9.34, .15), project(b[0], 9.34, .15),
                                   project(*b, .15), project(*a, .15)], WHITE, normal=normal)
                        beam(mesh, project(*a, .23), project(*b, .23), .125, TRIM, sides=3)
                    p = project(*profile[0], .17)
                    rings(mesh, [(p.x, p.y, p.z+h, r) for h, r in
                                 ((0, .22), (.23, .15), (.48, .24), (.74, .20))],
                          TRIM, sides=6)
                upper = lambda u, z, depth=0: project(u, z, depth-.02)
                balcony = arch_points(0, 10.81, 13.42, 1., 12)
                # The bell recess uses the outside plane; its back panel is
                # dark, with silhouetted bell and railing in front.
                mesh.face([upper(*p, .047) for p in balcony], DARK)
                ring_face(mesh, upper, balcony, arch_points(0, 10.67, 13.42, 1.16, 12), TRIM, .13)
                bell = upper(0, 0, .48)
                rings(mesh, [(bell.x, bell.y, z, r) for z, r in
                             ((12.01, .46), (12.12, .43), (12.45, .26), (12.68, .18))],
                      GOLD, sides=10)
                for z in (10.91, 11.80):
                    beam(mesh, upper(-1.06, z, .61), upper(1.06, z, .61), .085, DARK)
                for x in np.linspace(-1., 1., 9):
                    beam(mesh, upper(x, 10.91, .61), upper(x, 11.80, .61), .044, DARK, sides=3)
                disc(mesh, project, 0, 17.30, .87, 24, TRIM, .45)
                disc(mesh, project, 0, 17.30, .69, 24, WHITE, .47)
                cartouche(mesh, project)
            else:
                arch_panel(mesh, project, 0, 10.83, 13.42, 1.00, level)
    else:
        points = points.copy()
        points[floor, 2] = -2.35
        mesh.face(points, WHITE)
        if level == 0 and points[:, 2].min() > 9.5 and half > 2:
            arch_panel(mesh, project, 0, 10.86, top - 1.55, .95, level)


def cartouche(mesh, project):
    # Hand-authored letter strokes for IC XC / NI KA.
    glyphs = {"I": [[(0, 0), (0, 1)]], "C": [[(1, 1), (0, 1), (0, 0), (1, 0)]],
              "X": [[(0, 0), (1, 1)], [(1, 0), (0, 1)]],
              "N": [[(0, 0), (0, 1), (1, 0), (1, 1)]],
              "K": [[(0, 0), (0, 1)], [(1, 0), (0, .5), (1, 1)]],
              "A": [[(0, 0), (.5, 1), (1, 0)], [(.25, .48), (.75, .48)]]}
    for z, row in ((17.39, "ICXC"), (17.03, "NIKA")):
        for x, letter in zip((-.46, -.28, .14, .34), row):
            for stroke in glyphs[letter]:
                for a, b in zip(stroke, stroke[1:]):
                    p = np.array((x+.11*a[0], z+.21*a[1]))
                    q = np.array((x+.11*b[0], z+.21*b[1]))
                    d = q-p
                    side = np.array((-d[1], d[0])) * (.0125 / np.linalg.norm(d))
                    mesh.face([project(*r, .49) for r in (p-side, q-side, q+side, p+side)], DARK)
    for x, z, w, h in ((0, 17.30, .047, .78), (0, 17.31, 1.20, .043)):
        mesh.face([project(x+u*w, z+v*h, .49) for u, v in
                   ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))], DARK)


def gate_vault(mesh, geometry, feature, level):
    portals = []
    for raw in geometry["Wall"]:
        points = canonical_ring(raw) - [*feature["anchor"], 0]
        frame, _, normal = face_frame(points)
        if points[:, 2].min() < .02 and abs(normal.x) > .8:
            portals.append((frame, normal.x))
    west, east = [entry[0] for entry in sorted(portals, key=lambda p: p[1])]
    outline = arch_points(0, -2.35, 3.95, 1.65, 12 if level == 0 else 5)
    for a, b in zip(outline[1:], outline[2:] + outline[:1]):
        flipped_a, flipped_b = (-a[0], a[1]), (-b[0], b[1])
        mesh.face([east(*b), west(*flipped_b), west(*flipped_a), east(*a)], WHITE)
    if level == 0:
        for frame in (west, east):
            for sign in (-1, 1):
                leaf = [frame(sign*x, z, -d) for x, z, d in
                        ((1.62, -.16, 2.05), (1.29, -.16, 3.30),
                         (1.29, 2.77, 3.30), (1.62, 2.77, 2.05))]
                mesh.extrude(leaf[::-1], [p+Vector((.075, 0, 0)) for p in leaf[::-1]], WOOD)


def wing_wall(mesh, points, level, storeys):
    project, half, normal = face_frame(points)
    lo, hi = points[:, 2].min(), points[:, 2].max()
    face = points.copy()
    face[face[:, 2] < .01, 2] = -2.35
    mesh.face(face, WHITE)
    if level == 2 or hi - lo < 5 or abs(normal.z) > .1 or half < 1.6:
        return
    def band(z, hz, inset, material):
        x = half-.045
        mesh.face([project(-x, z, inset), project(x, z, inset),
                   project(x, z+hz, inset), project(-x, z+hz, inset)], material)
        if level == 0:
            mesh.face([project(-x, z+hz, inset), project(x, z+hz, inset),
                       project(x, z+hz), project(-x, z+hz)], material)

    if lo < .01:
        band(-2.36, 2.98, .055, STONE)
        band(3.92, .16, .08, TRIM)
        if level == 0 and hi > 9:
            band(7.10, .12, .07, TRIM)
    count = max(1, round(2*half / (4.65 if level == 0 else 5.8)))
    xs = np.linspace(-half + half/count, half - half/count, count)
    for z in np.arange(2.0, min(hi - 2, lo + 3.2*storeys), 3.2):
        for x in xs:
            window(mesh, project, x, z, .91, 1.55, level == 0)


def wing_roof(mesh, points, level, wall_edges):
    p = [Vector(v) for v in points]
    normal = roof_normal(p)
    mesh.face(p, TILE, normal=normal)
    if level != 0:
        return
    for a, b in zip(p, p[1:]+p[:1]):
        outward = wall_edges.get(edge_key(a, b))
        if outward is None or (a-b).length < 1.3:
            continue
        off = outward * .32
        down = Vector((0, 0, -.16))
        mesh.face([a, b, b+off+down*.55, a+off+down*.55], TILE, normal=(0, 0, 1))
        mesh.face([a+off+down*.55, b+off+down*.55, b+off+down, a+off+down], METAL, normal=outward)
        mesh.face([a+off+down, b+off+down, b, a], TRIM, normal=(0, 0, -1))


def roof_normal(points):
    p = [Vector(v) for v in points]
    n = sum((a.cross(b) for a, b in zip(p, p[1:]+p[:1])), Vector()).normalized()
    return n if n.z >= 0 else -n


def wing_roof_details(mesh, roofs):
    """Seat a dormer and a brick stack on the broadest surveyed roof plane."""
    triangles = []
    for raw in roofs:
        points = [Vector(p) for p in raw]
        triangles.extend(tuple(points[i] for i in tri) for tri in tessellate_polygon([points]))
    a, b, c = max(triangles, key=lambda tri: (tri[1]-tri[0]).cross(tri[2]-tri[0]).length)
    if (b-a).cross(c-a).length < 16:
        return
    n = roof_normal((a, b, c))
    downhill = Vector((n.x, n.y, 0)).normalized()
    lateral = Vector((-downhill.y, downhill.x, 0))
    centre = (a+b+c)/3
    peak = centre + Vector((0, 0, 1.02))
    front = centre + downhill*.73
    left, right = front-lateral*.63, front+lateral*.63
    ridge = peak + downhill*.79
    back = peak - downhill*.80
    mesh.face([left, right, right+Vector((0, 0, .60)), ridge, left+Vector((0, 0, .60))], WHITE,
              normal=downhill)
    for side, base in ((-1, left), (1, right)):
        eave = base + Vector((0, 0, .60))
        tail = eave-downhill*1.45
        mesh.face([base, eave, tail], WHITE, normal=lateral*side)
        mesh.face([eave, ridge, back, tail], TILE, normal=(0, 0, 1))
    sill = front+downhill*.02
    mesh.face([sill+lateral*u+Vector((0, 0, z)) for u, z in
               ((-.29, .20), (.29, .20), (.29, .65), (-.29, .65))], DARK, normal=downhill)
    chimney = .64*a+.18*b+.18*c
    box(mesh, chimney.x-.32, chimney.x+.32, chimney.y-.28, chimney.y+.28, chimney.z-.38, chimney.z+1.24, BRICK)
    box(mesh, chimney.x-.37, chimney.x+.37, chimney.y-.33, chimney.y+.33, chimney.z+1.24, chimney.z+1.35, STONE)


def edge_key(a, b):
    return tuple(sorted(tuple(np.round(p, 3)) for p in (a, b)))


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
    anchor = [*feature["anchor"], 0]
    if coarse:
        surveyed_volume(mesh, geometry, feature["anchor"], BRICK if part == "church" else WHITE, TILE, -2.35)
    domes = {}
    gate_roof = []
    wing = part not in ("church", "gate")
    wall_edges = {}
    wing_roofs = []
    if wing and level == 0:
        for raw in geometry["Wall"]:
            points = canonical_ring(raw)-anchor
            _, _, normal = face_frame(points)
            for a, b in zip(points, np.roll(points, -1, axis=0)):
                if min(a[2], b[2]) > 4 and abs(a[2]-b[2]) < .3:
                    wall_edges[edge_key(a, b)] = normal
    for raw in geometry["Roof"]:
        points = canonical_ring(raw) - anchor
        z = points[:, 2]
        is_church_helm = part == "church" and z.max() > 26 and z.min() > 24
        if part == "gate" and z.min() > 16:
            gate_roof.append(points)
        elif is_church_helm and z.max()-z.min() > 6:
            tip = tuple(points[z.argmax()].round(2))
            domes.setdefault(tip, []).append(points)
        elif not coarse:
            if wing:
                wing_roof(mesh, points, level, wall_edges)
                wing_roofs.append(points)
            else:
                mesh.face(points, METAL if part == "gate" else TILE, normal=roof_normal(points))
    for raw in [] if coarse else geometry["Wall"]:
        points = canonical_ring(raw) - anchor
        if part == "church":
            church_wall(mesh, points, level, [p for p in domes if p[2] < 45])
        elif part == "gate":
            gate_wall(mesh, points, level)
        else:
            wing_wall(mesh, points, level, feature["storeys"] or 2)
    if part == "gate":
        gate_vault(mesh, geometry, feature, level)
    if wing_roofs and level == 0:
        wing_roof_details(mesh, wing_roofs)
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
