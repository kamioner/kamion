"""Export the Grajewo church, bell tower and square in the shared world GLB format."""
from __future__ import annotations

import hashlib
import json
import math
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_radule_church import GLB, M, REPO, SurfaceMesh, Vector, np

LANDMARKS = REPO / "art-source/world/landmarks"
ORIGIN = np.array([728843, 647423])
WALL, TRIM, ROOF, IRON, GLASS, STONE = (
    "grajewo_plaster", "plaster_light", "grajewo_roof_graphite", "fence_anthracite", "glass", "monument_granite",
)


def rect(x0, x1, y0, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def box(mesh, x0, x1, y0, y1, lo, hi, mat):
    mesh.prism(rect(x0, x1, y0, y1), lo, hi, mat)


def rings(mesh, levels, mat, sides=8, phase=0, cap=True):
    shapes = [[(x + r * math.cos(phase + j * math.tau / sides),
                y + r * math.sin(phase + j * math.tau / sides), z)
               for j in range(sides)] for x, y, z, r in levels]
    for i, (a, b) in enumerate(zip(shapes, shapes[1:])):
        for j in range(sides):
            k = (j + 1) % sides
            mesh.face([a[j], a[k], b[k], b[j]], mat)
    if cap:
        mesh.face(shapes[-1], mat, normal=(0, 0, 1))


def beam(mesh, p, q, width, mat, sides=4):
    a, b = Vector(p), Vector(q)
    axis = (b - a).normalized()
    u = axis.cross(Vector((0, 0, 1)))
    if u.length < 0.01:
        u = Vector((1, 0, 0))
    u.normalize()
    v = axis.cross(u)
    section = [width / 2 * (u * math.cos((j + .5) * math.tau / sides) +
                            v * math.sin((j + .5) * math.tau / sides)) for j in range(sides)]
    mesh.extrude([a + p for p in section], [b + p for p in section], mat)


def globe(mesh, center, fine):
    # WORKING_VALUE: 0.48 m opal globe, supported at the south pole.
    center = Vector(center)
    segments, bands = (16, 9) if fine else (8, 4)
    radius = .24
    for band in range(bands):
        for j in range(segments):
            face = []
            for i, k in ((band, j), (band, j + 1), (band + 1, j + 1), (band + 1, j)):
                a, b = math.pi * i / bands, math.tau * k / segments
                p = center + radius * Vector((math.sin(a) * math.cos(b), math.sin(a) * math.sin(b), math.cos(a)))
                if not face or (p - face[-1]).length > 1e-5:
                    face.append(p)
            if (face[0] - face[-1]).length < 1e-5:
                face.pop()
            outward = (sum(face, Vector()) / len(face) - center).normalized()
            mesh.face(face, "grajewo_lamp_opal", normal=outward, smooth_center=center)


def lamp_arm(mesh, x, y, sign, fine):
    # WORKING_VALUE: parabolic sweep with continuous rings and an upturned end.
    sections = []
    for t in np.linspace(0, 1, 8 if fine else 4):
        center = Vector((x, y + sign * .75 * t, 3.34 - .65 * t + .95 * t * t))
        normal = Vector((0, -(-.65 + 1.90 * t), sign * .75)).normalized()
        sections.append([center + .039 * (math.cos(a) * Vector((1, 0, 0)) + math.sin(a) * normal)
                         for a in np.linspace(0, math.tau, 8 if fine else 4, endpoint=False)])
    for a, b in zip(sections, sections[1:]):
        for j in range(len(a)):
            k = (j + 1) % len(a)
            mesh.face([a[j], b[j], b[k], a[k]], IRON)


def cross(mesh, x, y, lo, top, arm, width):
    box(mesh, x - width, x + width, y - width, y + width, lo, top, IRON)
    z = lo + (top - lo) * .68
    box(mesh, x - width, x + width, y - arm, y + arm, z - width, z + width, IRON)


def panel(x, y, dx, dy):
    return lambda u, z, offset=0: (x + dx * offset - dy * u, y + dy * offset + dx * u, z)


def ring_face(mesh, project, inner, outer, mat, offset):
    for j in range(len(inner)):
        k = (j + 1) % len(inner)
        mesh.face([project(*p, offset) for p in (outer[j], outer[k], inner[k], inner[j])], mat)


def arch_points(u, z0, spring, r, segments):
    return [(u - r, z0), (u + r, z0)] + [
        (u + r * math.cos(j * math.pi / segments), spring + r * math.sin(j * math.pi / segments))
        for j in range(segments + 1)]


def arch(mesh, project, u, z0, spring, r, segments, *, glazing=GLASS, trim=.13, depth=.08, louvres=False):
    inner = arch_points(u, z0, spring, r, segments)
    mesh.face([project(*p, .015) for p in inner], glazing)
    if trim:
        outer = arch_points(u, z0 - trim, spring, r + trim, segments)
        ring_face(mesh, project, inner, outer, TRIM, depth)
        for j, p in enumerate(inner):
            q = inner[(j + 1) % len(inner)]
            mesh.face([project(*p, .015), project(*q, .015), project(*q, depth), project(*p, depth)], TRIM)
    if louvres:
        for j in range(7):
            z = z0 + .22 + (spring - z0 - .28) / 7 * j
            mesh.face([project(u - r, z, .028), project(u + r, z, .028),
                       project(u + r, z + .08, .045), project(u - r, z + .08, .045)], IRON)


def disc(mesh, project, u, z, radius, sides, mat, depth):
    pts = [(u + radius * math.cos(j * math.tau / sides), z + radius * math.sin(j * math.tau / sides))
           for j in range(sides)]
    mesh.face([project(*p, depth) for p in pts], mat)


def oculus(mesh, project, u, z, radius, fine, centre=GLASS):
    sides = 12 if fine else 8
    disc(mesh, project, u, z, radius + .10, sides, TRIM, .04)
    disc(mesh, project, u, z, radius, sides, centre, .05)


def clock(mesh, project, z, fine):
    sides = 16 if fine else 8
    disc(mesh, project, 0, z, .69, sides, IRON, .05)
    disc(mesh, project, 0, z, .61, sides, TRIM, .067)
    if fine:
        for j in range(12):
            angle = j * math.tau / 12
            u, v = math.sin(angle), math.cos(angle)
            mesh.face([project(r * u + w * v, z + r * v - w * u, .085)
                       for r, w in ((.41, -.031), (.54, -.031), (.54, .031), (.41, .031))], IRON,
                      normal=Vector(project(0, z, 1)) - Vector(project(0, z)))
    for u, v in ((.31, .06), (-.18, -.35)):
        mesh.face([project(-.045, z, .087), project(u, z + v, .087), project(.05, z + .04, .087)], IRON,
                  normal=Vector(project(0, z, 1)) - Vector(project(0, z)))


def shed(mesh, x0, x1, y0, y1, z0, z1):
    mesh.extrude([(x, y, z - .17) for x, y, z in
                  ((x0, y0, z0), (x1, y0, z0), (x1, y1, z1), (x0, y1, z1))],
                 [(x0, y0, z0), (x1, y0, z0), (x1, y1, z1), (x0, y1, z1)], ROOF)


def gable(mesh, x0, x1, y0, y1, eave, ridge):
    y = (y0 + y1) / 2
    mesh.face([(x0, y0, eave), (x0, y, ridge), (x0, y1, eave)], WALL, normal=(-1, 0, 0))
    mesh.face([(x1, y0, eave), (x1, y1, eave), (x1, y, ridge)], WALL, normal=(1, 0, 0))
    shed(mesh, x0 - .18, x1 + .18, y0 - .21, y, eave, ridge)
    shed(mesh, x0 - .18, x1 + .18, y, y1 + .21, ridge, eave)


def buttress(mesh, x, side, fine, y_outer):
    # Open underside, separate coping. The vertical pier interrupts the aisle bays.
    y_inner = 4.1 * side - .55
    z0 = 7.1
    edge = [(y_outer, z0), (y_outer, 9.9), (y_inner, 12.5), (y_inner, 11.6)]
    for t in ((.2, .4, .6, .8) if fine else (.45, .78)):
        edge.append((y_inner + (y_outer - y_inner) * t, 11.6 - 4.5 * t ** 2))
    if side < 0:
        edge.reverse()
    # Plane Y/Z is CCW about +X.
    mesh.extrude([(x - .35, y, z) for y, z in edge], [(x + .35, y, z) for y, z in edge], WALL)
    box(mesh, x - .45, x + .45, y_outer - .35, y_outer + .35, -.20, 9.95, WALL)
    if fine:
        shed(mesh, x - .42, x + .42, min(y_inner, y_outer), max(y_inner, y_outer),
             9.93 if side < 0 else 12.53, 12.53 if side < 0 else 9.93)


def spire(mesh, x, y, half, base, gable_top, tip, full):
    ring = [(x + a * half, y + b * half, gable_top if abs(a * b) < .01 else base)
            for a, b in ((1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1))]
    for j, p in enumerate(ring):
        if j % 2:
            a, b = ring[j - 1], ring[(j + 1) % 8]
            corner = (p[0], p[1], base)
            mesh.face([corner, a, (a[0], a[1], base)], WALL)
            mesh.face([corner, (b[0], b[1], base), b], WALL)
            if full:
                beam(mesh, a, corner, .15, ROOF)
                beam(mesh, corner, b, .15, ROOF)
    neck = [(x + (p[0] - x) * .48, y + (p[1] - y) * .48, gable_top + 2.7) for p in ring]
    mesh.extrude(ring, neck, ROOF)
    for j in range(8):
        mesh.face([neck[j], neck[(j + 1) % 8], (x, y, tip)], ROOF)


def church(mesh, d, level, footprint):
    fine, distant = level == 0, level == 2
    eave, ridge = d["nave_eave_m"], d["nave_ridge_m"]
    aisle, aisle_high = d["aisle_eave_m"], d["aisle_high_m"]
    front, clock_base, gable_top = d["front_cornice_m"], d["clock_cornice_m"], d["clock_gable_m"]
    if fine:
        mesh.prism(footprint, -1.15, .55, WALL)
    elif not distant:
        skirt = [(4.18, -9.83), (36.2, -9.83), (36.2, -4.58), (37.85, -4.58),
                 (40.57, -1.98), (40.57, .90), (37.7, 3.65), (36.2, 3.65),
                 (36.2, 8.53), (4.18, 8.53), (4.18, 2.64), (-.50, 1.98), (-.50, -2.01),
                 (4.18, -3.64)]
        mesh.prism(skirt, -1.15, .44, WALL)
    box(mesh, 4.12, 36.2, -5.03, 3.80, -.50, eave, WALL)
    gable(mesh, 4.12, 36.2, -5.03, 3.80, eave, ridge)
    apse = [(35.85, -4.58), (37.85, -4.58), (40.57, -1.98), (40.57, .90),
            (37.7, 3.65), (35.85, 3.65)]
    mesh.prism(apse, -.25, 12.5, WALL)
    for i, (a, b) in enumerate(zip(apse, apse[1:])):
        mesh.face([(*a, 12.5), (*b, 12.5), (36.2, -.615, ridge)], ROOF)
    for sign, outer, inner in ((-1, -9.83, -5.0), (1, 8.53, 3.8)):
        a, b = sorted((outer, inner))
        mesh.extrude([(x, y, -.40) for x, y in rect(4.15, 36.15, a, b)],
                     [(x, y, aisle_high if y == inner else aisle)
                      for x, y in rect(4.15, 36.15, a, b)], WALL)
        shed(mesh, 4.0, 36.35, a - .16, b + .16,
             aisle if sign < 0 else aisle_high, aisle_high if sign < 0 else aisle)
        if distant:
            continue
        x_values = (8.4, 13.9, 20.25, 25.65, 34.65) if fine else (8.4, 20.25, 34.65)
        for x in x_values:
            buttress(mesh, x, sign, fine, outer)
        face = panel(0, outer, 0, sign)
        for x in (6.2, 11.1, 17.0, 22.9, 30.0):
            oculus(mesh, face, -sign * x, 4.5, .52, fine)
            if fine:
                arch(mesh, panel(0, inner, 0, sign), -sign * x, 10.25, 11.43, .43, 4, trim=.09)
        aisle_front = panel(4.12, (outer + inner) / 2, -1, 0)
        arch(mesh, aisle_front, 0, .48, 3.15, .86, 5 if fine else 3, trim=.11)
        if fine:
            for u in (-1.6, -.96, -.32, .32, .96, 1.6):
                arch(mesh, aisle_front, u, 6.18, 6.51, .21, 4, trim=0, glazing=TRIM)
            for u0, u1, z0, z1 in ((-.10, .10, 4.77, 5.37), (-.30, .30, 4.99, 5.18)):
                mesh.face([aisle_front(u, z, .045) for u, z in
                           ((u0, z0), (u1, z0), (u1, z1), (u0, z1))], IRON)
    box(mesh, 1.55, 7.35, -3.64, 2.64, -.35, front, WALL)
    box(mesh, -.50, 1.64, -2.01, 1.98, -.28, 5.45, WALL)
    box(mesh, .85, 7.8, -3.93, 2.92, front - .24, front + .17, TRIM)
    # Square stage with four gables under the tall octagonal spire.
    x, y, h = 4.46, -.50, 2.30
    box(mesh, x - h, x + h, y - h, y + h, front + .17, clock_base, WALL)
    spire(mesh, x, y, h, clock_base, gable_top, d["spire_m"], fine)
    cross(mesh, x, y, d["spire_m"] - .10, d["cross_m"], .58, .062)
    if distant:
        return
    main = panel(1.55, -.5, -1, 0)
    arch(mesh, panel(-.50, -.015, -1, 0), 0, .18, 3.28, 1.24, 8 if fine else 4, trim=.26)
    if fine:
        box(mesh, -.66, 1.65, -2.14, 2.14, 5.27, 5.59, TRIM)
        box(mesh, 1.37, 1.97, -3.73, 2.73, 7.25, 7.48, TRIM)
        box(mesh, 1.46, 1.86, -3.61, 2.61, 14.76, 15.00, TRIM)
        for i in range(8):
            arch(mesh, main, (i - 3.5) * .48, 17.67, 17.94, .16, 3, trim=0, glazing=TRIM)
        for u in (-1.25, 0, 1.25):
            arch(mesh, main, u, 15.35, 16.6, .31, 5, trim=.075)
        rings(mesh, [(2.95, 3.2, -.3, 1.14), (2.95, 3.2, 9.48, 1.14)], WALL, sides=6)
        rings(mesh, [(2.95, 3.2, 9.48, 1.22), (2.95, 3.2, 11.25, .07)], ROOF, sides=6)
    arch(mesh, main, 0, 7.50, 12.0, 1.02, 8 if fine else 4, trim=.17 if fine else .095)
    if fine:
        mesh.face([main(u, z, .065) for u, z in ((-.045, 7.5), (.045, 7.5), (.045, 13.0), (-.045, 13.0))], IRON)
        for z in (8.65, 9.8, 10.95, 12.1):
            mesh.face([main(u, z + dz, .062) for u, dz in ((-.99, 0), (.99, 0), (.99, .05), (-.99, .05))], IRON)
    for nx, ny in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        face = panel(x + nx * h, y + ny * h, nx, ny)
        clock(mesh, face, 24.18, fine)
        for u in (-.87, .87):
            arch(mesh, face, u, 19.95, 22.2, .52, 5 if fine else 3,
                 trim=.10 if fine else 0, louvres=fine)
    rings(mesh, [(31.8, -.61, 16.1, .52), (31.8, -.61, 19.10, .45)], WALL, sides=6)
    rings(mesh, [(31.8, -.61, 19.08, .48), (31.8, -.61, 20.88, .04)], ROOF, sides=6)
    cross(mesh, 31.8, -.61, 20.87, 21.67, .18, .026)


def belfry(mesh, d, level, footprint):
    fine = level == 0
    x, y = (s / 2 for s in d["size_m"])
    eave = d["eave_m"]
    box(mesh, -x, x, -y, y, -.80, 6.96, WALL)
    thickness = .40  # WORKING_VALUE from the masonry reveals in grajewo_03.
    segments = 6 if fine else 2
    for nx, ny in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        face = panel(nx * x, ny * y, nx, ny)
        half = y if nx else x
        height, r = 8.83, .69
        for inset, sign in ((0, 1), (-thickness, -1)):
            edge = -half - inset
            for u in (-1.29, 1.29):
                lo, hi = u - r, u + r
                mesh.face([face(t, z, inset) for t, z in
                           ((edge, 6.95), (lo, 6.95), (lo, eave), (edge, eave))], WALL,
                          normal=(sign * nx, sign * ny, 0))
                arc = arch_points(u, 6.95, height, r, segments)[2:]
                mesh.face([face(t, z, inset) for t, z in [(hi, eave), (lo, eave), *reversed(arc)]],
                          WALL, normal=(sign * nx, sign * ny, 0))
                edge = hi
            mesh.face([face(t, z, inset) for t, z in
                       ((edge, 6.95), (half + inset, 6.95), (half + inset, eave), (edge, eave))], WALL,
                      normal=(sign * nx, sign * ny, 0))
        for u in (-1.29, 1.29):
            aperture = arch_points(u, 6.95, height, r, segments)
            if fine:
                ring_face(mesh, face, aperture, arch_points(u, 6.82, height, r+.105, 6), WALL, .022)
            for a, b in zip(aperture, aperture[1:] + aperture[:1]):
                mesh.face([face(*a, 0), face(*b, 0), face(*b, -thickness), face(*a, -thickness)], WALL)
        if fine:
            oculus(mesh, face, 0, 5.16, .62, True, TRIM)
            arch(mesh, face, 0, .23, 2.52, .57, 6, glazing=WALL, trim=.09)
        else:
            disc(mesh, face, 0, 5.16, .62, 6, TRIM, .04)
    box(mesh, -x-.10, x+.10, -y-.10, y+.10, eave-.32, eave+.02, TRIM)
    if fine:
        box(mesh, -x-.09, x+.09, -y-.09, y+.09, 4.33, 4.52, TRIM)
    roof = rect(-x-.3, x+.3, -y-.3, y+.3)
    for a, b in zip(roof, roof[1:] + roof[:1]):
        mesh.face([(*a, eave), (*b, eave), (0, 0, d["ridge_m"])], ROOF)
    cross(mesh, 0, 0, d["ridge_m"], d["cross_m"], .43, .045)


def square(mesh, d, level, footprint):
    fine = level == 0
    for j in range(4):
        dx, dy = 2.30 - .23 * j, 2.56 - .23 * j
        box(mesh, -dx, dx, -dy, dy, -.65 if j == 0 else .15 * (j - 1), .15 * (j + 1), STONE)
    for z0, z1, a in ((.60, .85, .91), (.85, 2.72, .76), (2.72, 2.86, .83),
                       (2.86, 5.57, .61), (5.57, 5.68, .69), (5.68, 5.82, .44)):
        box(mesh, -a, a, -a, a, z0, z1, STONE)
    # Folded low-relief wings and body, no emblems or lettering on the plaques.
    rings(mesh, [(0, 0, 5.8, .22), (0, 0, 6.13, .27), (0, 0, 6.50, .14)], IRON, sides=7)
    rings(mesh, [(.10, 0, 6.46, .15), (.17, 0, 6.66, .12)], IRON, sides=6)
    for side in (-1, 1):
        root = (-.07, 0, 6.04)
        elbow = (-.24, side * .56, 6.46)
        tip = (-.61, side * 1.00, 6.91)
        tail = (-.64, side * .68, 6.46)
        for offset in (-.028, .028):
            face = [(x, y, z + offset) for x, y, z in (root, elbow, tip, tail)]
            mesh.face(face if offset > 0 else face[::-1], IRON)
        if fine:
            for j in range(4):
                t = (j + .8) / 5
                p = Vector(tail).lerp(Vector(tip), t)
                q = Vector(elbow).lerp(Vector(root), .28 + j * .08)
                beam(mesh, q, p, .052, IRON)
    for x, y in d["lamps_uv"]:
        rings(mesh, [(x, y, -.30, .11), (x, y, .43, .11), (x, y, .59, .055),
                     (x, y, 3.48, .048)], IRON, sides=8 if fine else 5)
        for sign in (-1, 1):
            lamp_arm(mesh, x, y, sign, fine)
            globe(mesh, (x, y + sign * .75, 3.86), fine)
    posts = d["bollards_uv"]
    for x, y in posts:
        rings(mesh, [(x, y, -.35, .074), (x, y, .63, .055), (x, y, .69, .092),
                     (x, y, .80, .04)] if fine else [(x, y, -.35, .07), (x, y, .76, .07)],
              IRON, sides=8 if fine else 4)
    for a, b in zip(posts, posts[1:]):
        start, end = Vector((*a, .63)), Vector((*b, .63))
        pts = [start.lerp(end, t) - Vector((0, 0, .8 * t * (1 - t)))
               for t in (np.linspace(0, 1, 7) if fine else (0, .5, 1))]
        for p, q in zip(pts, pts[1:]):
            beam(mesh, p, q, .039, IRON)
    if fine:
        face = panel(.612, 0, 1, 0)
        disc(mesh, face, 0, 4.83, .28, 12, IRON, .012)
        disc(mesh, face, 0, 3.66, .24, 12, IRON, .012)
        face = panel(0, .761, 0, 1)
        mesh.face([face(u, z, .012) for u, z in ((-.36, 1.33), (.36, 1.33), (.36, 1.79), (-.36, 1.79))], IRON)


def cornice_runoff(primitive, cornices):
    """Use the world shader's wall-top UVs only on vertical panels below these cornices."""
    heights = primitive["V"][:, 2]
    triangles = primitive["T"]
    tops = heights[triangles].max(axis=1)
    vertical = np.all(np.abs(primitive["N"][triangles, 2]) < .02, axis=1)
    uv1 = np.zeros_like(primitive["UV"])
    for cornice in cornices:
        indices = triangles[vertical & np.isclose(tops, cornice)].ravel()
        uv1[indices, 0] = primitive["UV"][indices, 0]
        uv1[indices, 1] = 1 + (cornice - heights[indices]) / .65  # WORKING_VALUE, length of streaks.
    return uv1


def export(name, build, ring=None):
    asset = "grajewo_" + name
    prototype = "landmark_" + asset
    directory = LANDMARKS / asset
    dims = json.loads((directory / "dims.json").read_text(encoding="utf-8"))
    axis = dims["axis"]
    u = np.asarray(axis["u"])
    u = u / np.linalg.norm(u)
    rotation = np.array([u, [-u[1], u[0]]])
    footprint = None if ring is None else (np.asarray(ring) - ORIGIN).round(3)
    if footprint is not None:
        xy = (footprint[:-1] - axis["origin_en"]) @ rotation.T
        edge = np.roll(xy, -1, axis=0)
        if (xy[:, 0] * edge[:, 1] - xy[:, 1] * edge[:, 0]).sum() < 0:
            xy = xy[::-1]
    else:
        xy = []
    glb = GLB(M)
    tris, materials = [], set()
    authored = dims["authored_overrides"]
    cornices = []
    if name == "church":
        cornices = [authored["front_cornice_m"], authored["clock_cornice_m"]]
    elif name == "belfry":
        cornices = [authored["eave_m"]]
    for level, limit in enumerate(dims["budget"]):
        mesh = SurfaceMesh()
        build(mesh, authored, level, xy)
        primitives = list(mesh.primitives(Vector((0, 0, 0))))
        for prim in primitives:
            if cornices and prim["mat"] == WALL:
                prim["UV1"] = cornice_runoff(prim, cornices)
            prim["V"][:, :2] = prim["V"][:, :2] @ rotation
            prim["N"][:, :2] = prim["N"][:, :2] @ rotation
        count = sum(len(p["T"]) for p in primitives)
        print(f"{asset} LOD{level}: {count}/{limit}", flush=True)
        if not 0 < count <= limit:
            raise ValueError(f"{asset} LOD{level} exceeds its triangle budget")
        glb.add_mesh(prototype + (f".lod{level}" if level else ""), primitives)
        tris.append(count)
        materials.update(p["mat"] for p in primitives)
    payload = glb.bytes({"asset": asset})
    (directory / f"{asset}.glb").write_bytes(payload)
    meta = {
        "prototype": prototype,
        "glb_sha256": hashlib.sha256(payload).hexdigest(),
        "dims_sha256": hashlib.sha256(json.dumps(dims, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
        "tris": tris,
        "materials": sorted(materials),
    }
    if footprint is not None:
        meta["footprint_local_en"] = footprint.tolist()
    (directory / f"{asset}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    site = json.loads((LANDMARKS / "grajewo_church/bdot-shells.geojson").read_text(encoding="utf-8"))
    church_ring, belfry_ring = [f["geometry"]["coordinates"][0][0] for f in site["features"]]
    export("church", church, church_ring)
    export("belfry", belfry, belfry_ring)
    export("square", square)
