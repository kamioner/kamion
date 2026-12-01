"""Build the neo-Gothic Korycin church and separate fieldstone bell tower."""
import hashlib
import json
import math
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_grajewo_church import beam, box, disc, panel, rect, ring_face, rings, shed
from make_radule_church import GLB, M, REPO, SurfaceMesh, Vector, np

LANDMARKS = REPO / "art-source/world/landmarks"
ORIGIN = np.array([771851, 626943])
BRICK, TRIM, ROOF, IRON, GLASS, STONE, WOOD, TILES = (
    "korycin_brick", "plaster_light", "korycin_roof_zinc", "fence_anthracite", "glass",
    "fieldstone_plinth", "wood_planks_stain", "roof_cement_grey",
)


def pointed(u, z0, spring, half, rise, steps):
    """Two curved sides converging at the Gothic arch crown."""
    return [(u - half, z0), (u + half, z0)] + [
        (u + half * math.cos(j * math.pi / (2 * steps)), spring + rise * j / steps)
        for j in range(steps + 1)
    ] + [
        (u - half * math.sin(j * math.pi / (2 * steps)), spring + rise * (1 - j / steps))
        for j in range(1, steps + 1)
    ]


def opening(mesh, project, u, z0, spring, half, rise, fine, fill=GLASS, trim=BRICK, mullion=False):
    steps = 2 if fine else 1
    inner = pointed(u, z0, spring, half, rise, steps)
    outward = Vector(project(0, 0, 1)) - Vector(project(0, 0))
    mesh.face([project(*p, .027) for p in inner], fill, normal=outward)
    width = min(.18, half * .21)
    outer = pointed(u, z0 - width, spring, half + width, rise + width, steps)
    if fine:
        for i, p in enumerate(inner):
            q = inner[(i + 1) % len(inner)]
            mesh.face([project(*outer[i], .19), project(*outer[(i+1) % len(inner)], .19),
                       project(*q, .026), project(*p, .026)], trim)
    elif fill != TRIM:
        ring_face(mesh, project, inner, outer, trim, .075)
    if mullion and fine:
        for x in (u - half * .33, u + half * .33):
            mesh.face([project(x + dx, z, .045) for dx, z in
                       ((-.032, z0), (.032, z0), (.032, spring + rise * .75), (-.032, spring + rise * .75))],
                      IRON, normal=outward)
        for z in np.linspace(z0 + .55, spring, 3):
            mesh.face([project(x, z + dz, .045) for x, dz in
                       ((u-half, -.025), (u+half, -.025), (u+half, .025), (u-half, .025))],
                      IRON, normal=outward)


def rose(mesh, project, u, z, radius, fine):
    sides = 16 if fine else 8
    disc(mesh, project, u, z, radius + .14, sides, TRIM, .07)
    disc(mesh, project, u, z, radius, sides, GLASS, .092)
    if fine:
        normal = Vector(project(0, 0, 1)) - Vector(project(0, 0))
        for j in range(8):
            angle = j * math.tau / 8
            c, s = math.cos(angle), math.sin(angle)
            mesh.face([project(u + radius*t*c - width*s, z + radius*t*s + width*c, .125)
                       for t, width in ((.1, -.026), (.93, -.026), (.93, .026), (.1, .026))],
                      IRON, normal=normal)
        disc(mesh, project, u, z, radius * .18, 8, BRICK, .133)


def cross(mesh, x, y, tip, top, arm):
    beam(mesh, (x, y, tip-.1), (x, y, top), .085, IRON)
    z = tip + (top-tip) * .63
    beam(mesh, (x, y-arm, z), (x, y+arm, z), .076, IRON)


def spire(mesh, x, y, base, tip, radius, level, *, sides=8):
    def point(j, t):
        a = (j + .5) * math.tau / sides
        r = radius * (1 - t) ** 1.14 + .045
        return (x + r * math.cos(a), y + r * math.sin(a), base + (tip-base) * t)

    for j in range(sides):
        if level == 0:
            # Tapered ribs and staggered diagonal bracing. Open to the sky on all sides.
            beam(mesh, point(j, 0), point(j, .46), .135, IRON)
            beam(mesh, point(j, .46), point(j, 1), .10, IRON)
            count = 5 if sides == 8 else 3
            for k in range(count):
                lo, hi = k / count, (k + 1) / count
                beam(mesh, point(j, lo), point(j+1, lo), .075, IRON, sides=3)
                beam(mesh, point(j if k % 2 == 0 else j+1, lo),
                     point(j+1 if k % 2 == 0 else j, hi), .064, IRON, sides=3)
        else:
            mesh.face([point(j, 0), point(j+1, 0), (x, y, tip)], IRON)


def tower(mesh, x, y, d, level):
    fine = level == 0
    base, setback, belfry, cornice, gable_top = d["tower_stages_m"]
    box(mesh, x-3.24, x+3.24, y-3.24, y+3.24, -.35, setback, BRICK)
    box(mesh, x-2.85, x+2.85, y-2.85, y+2.85, setback, belfry, BRICK)
    if level == 2:
        box(mesh, x-2.38, x+2.38, y-2.38, y+2.38, belfry, gable_top, BRICK)
        spire(mesh, x, y, gable_top, d["cross_top_m"], 3.2, level, sides=4)
        return
    octagon = [(x + 2.88 * math.cos((j+.5)*math.tau/8),
                y + 2.88 * math.sin((j+.5)*math.tau/8)) for j in range(8)]
    mesh.prism(octagon, belfry, cornice, BRICK)
    for j, a in enumerate(octagon):
        b = octagon[(j+1) % 8]
        mid = ((a[0]+b[0])/2, (a[1]+b[1])/2)
        mesh.face([(*a, cornice), (*b, cornice), (*mid, gable_top)], BRICK)
        if fine:
            for p in (a, b):
                beam(mesh, (*p, cornice), (*mid, gable_top), .105, ROOF, sides=3)
            normal = Vector((mid[0]-x, mid[1]-y, 0)).normalized()
            face = panel(*mid, normal.x, normal.y)
            opening(mesh, face, 0, belfry+.42, cornice-.78, .43, .46, False, TRIM if j % 2 else IRON)
    spire(mesh, x, y, cornice, d["spire_tip_m"], 2.82, level, sides=8 if fine else 4)
    cross(mesh, x, y, d["spire_tip_m"], d["cross_top_m"], .58)
    for z, h in ((base, 3.32), (setback, 3.35), (belfry, 2.98)):
        box(mesh, x-h, x+h, y-h, y+h, z-.12, z+.13, BRICK)
    for dx, dy in ((-1, 0), (0, 1 if y > 0 else -1), (1, 0), (0, -1 if y > 0 else 1)):
        high = panel(x+2.85*dx, y+2.85*dy, dx, dy)
        opening(mesh, high, 0, setback+.60, belfry-2.57, 1.04, 1.72, fine, IRON)
        if fine:
            for h in np.arange(setback+1.05, belfry-2.65, .34):
                mesh.face([high(u, h+dz, off) for u, dz, off in
                           ((-1, 0, .041), (1, 0, .041), (1, .075, .082), (-1, .075, .082))], BRICK)
        if dx == 1 or (dy and dy*y < 0):
            continue
        low = panel(x+3.24*dx, y+3.24*dy, dx, dy)
        for u in (-1.36, 0, 1.36) if fine or dx < 0 else (0,):
            opening(mesh, low, u, base+1.25, base+5.25, .48, .82,
                    fine, GLASS if u == 0 else TRIM)
            if fine:
                opening(mesh, low, u*.82, base+7.05, base+7.62, .43, .63, False, TRIM)


def gable_roof(mesh, x0, x1, y0, y1, eave, ridge, rotate=False):
    """Gable with horizontal cladding projection aligned to the fall of the sheet."""
    def place(x, y, z):
        return (-y, x, z) if rotate else (x, y, z)

    if rotate:
        x0, x1, y0, y1 = y0, y1, -x1, -x0
    middle = (y0+y1)/2
    for x, normal in ((x0, -1), (x1, 1)):
        mesh.face([place(x, y0, eave), place(x, y1, eave), place(x, middle, ridge)], BRICK,
                  normal=place(normal, 0, 0))
    a, b = x0-.16, x1+.16
    mesh.face([place(a, y0-.18, eave-.07), place(b, y0-.18, eave-.07),
               place(b, middle, ridge), place(a, middle, ridge)], ROOF, u=place(1, 0, 0))
    mesh.face([place(a, middle, ridge), place(b, middle, ridge),
               place(b, y1+.18, eave-.07), place(a, y1+.18, eave-.07)], ROOF, u=place(1, 0, 0))


def entrance_annex(mesh, side):
    # The reference shows a low chapel with a hipped sheet roof against the
    # tower. Continue its ridge through the wall and give the visible edge a fascia.
    inner, outer = 10.96, 14.13
    a, b = sorted((side*inner, side*outer))
    box(mesh, -.68, 6.51, a, b, -.50, 7.79, BRICK)
    plan = rect(-.84, 6.66, a-.15, b+.15)
    mesh.extrude([(*p, 7.74) for p in plan], [(*p, 7.86) for p in plan], "hall_flashing")
    ridge = [(-.02, side*11.16, 9.18), (5.82, side*11.16, 9.18)]
    # Uphill, downhill and the end hips. Keep winding outward on both sides.
    top = [(*p, 7.86) for p in plan]
    mesh.face([top[0], top[1], ridge[1], ridge[0]], "roof_sheet_grey")
    mesh.face([top[2], top[3], ridge[0], ridge[1]], "roof_sheet_grey")
    mesh.face([top[3], top[0], ridge[0]], "roof_sheet_grey")
    mesh.face([top[1], top[2], ridge[1]], "roof_sheet_grey")


def church(mesh, d, level, outline):
    fine, distant = level == 0, level == 2
    eave, ridge = d["nave_eave_m"], d["nave_ridge_m"]
    if not distant:
        skirt = outline if fine else rect(-.42, 49.9, -12.37, 12.37)
        mesh.prism(skirt, -1.65, .43, STONE)
    box(mesh, -.31, 33.65, -12.38, 12.38, -1.65 if distant else -.40, eave, BRICK)
    gable_roof(mesh, 5.85, 38.05, -12.38, 12.38, eave, ridge)
    box(mesh, 29.35, 38.05, -16.15, 16.15, -1.65 if distant else -.4, eave, BRICK)
    gable_roof(mesh, 29.35, 38.05, -16.15, 16.15, eave, d["transept_ridge_m"], rotate=True)
    box(mesh, 33.62, 49.95, -12.62, 12.62, -1.65 if distant else -.4, 9.0, BRICK)
    box(mesh, 37.85, 50.08, -5.35, 5.35, -.4, 13.16, BRICK)
    gable_roof(mesh, 37.85, 50.08, -5.35, 5.35, 13.16, d["chancel_ridge_m"])
    apse = [(49.94, -5.35), (52.78, -2.05), (52.78, 2.05), (49.94, 5.35)]
    mesh.prism(apse, -.45, 13.16, BRICK)
    for a, b in zip(apse, apse[1:]):
        mesh.face([(*a, 13.16), (*b, 13.16), (49.92, 0, d["chancel_ridge_m"])], ROOF)
    for side in (-1, 1):
        tower(mesh, 2.90, side*7.0, d, level)
        if distant:
            continue
        a, b = sorted((side * 5.31, side * 15.36))
        box(mesh, 43.26, 50.07, a, b, -.5, 6.42, BRICK)
        gable_roof(mesh, 43.26, 50.07, a, b, 6.42, 9.65, rotate=True)
        entrance_annex(mesh, side)
    spire(mesh, 33.65, 0, ridge-.06, 29.25, .65, level, sides=4)
    if distant:
        return
    cross(mesh, 33.65, 0, 29.25, 30.05, .26)
    front = panel(-.36, 0, -1, 0)
    # Tall flat facade with crow-stepped gable, three portals, plinth and traceried rose.
    for j, z in enumerate((16.45, 17.45, 18.42, 19.40)):
        half = 4.12-j*.91
        box(mesh, -.35, 5.88, -half, half, eave-.15, z, BRICK)
        if fine:
            box(mesh, -.49, -.34, -half-.09, half+.09, z-.14, z, ROOF)
    for u in (-7.0, 0, 7.0):
        half = 1.34 if u == 0 else .87
        opening(mesh, front, u, .30, 2.70, half, .84, fine, WOOD)
        opening(mesh, front, u, 3.90, 4.83, half+.20, 1.16, fine, TRIM)
        if fine:
            for s in (-1, 1):
                x = u+s*(half+.26)
                mesh.face([front(y, z, .375) for y, z in
                           ((x-.17, .27), (x+.17, .27), (x+.17, 5.85), (x-.17, 5.85))], BRICK, normal=(-1, 0, 0))
            peak = front(u, 6.45, .34)
            for s in (-1, 1):
                beam(mesh, front(u+s*(half+.49), 5.03, .34), peak, .14, TRIM)
    rose(mesh, front, 0, 8.60, 1.27, fine)
    for u in (-7, -3.2, 3.2, 7):
        opening(mesh, front, u, 6.65, 9.92, .54, .74, fine,
                TRIM if abs(u) < 4 else GLASS, mullion=abs(u) > 4)
    for u in (-3.04, -1.47, 0, 1.47, 3.04):
        # The stepped crown sits .04 m in front of the main facade.
        opening(mesh, panel(-.35, 0, -1, 0), u, 14.53, 16.44 if abs(u) < 2 else 15.62,
                .34, .60 if abs(u) < 2 else .38, fine, GLASS if abs(u) < 2 else TRIM)
    if fine:
        for u in (-11.55, 11.55):
            opening(mesh, panel(-.68, 0, -1, 0), u, 4.34, 5.04, .50, .72, True)
            opening(mesh, panel(-.68, 0, -1, 0), u, .88, 2.00, .29, .45, True)
        for step in range(3):
            box(mesh, -.69-(3-step)*.36, -.20, -9.1, 9.1, -.65, .10+step*.12, STONE)
    for side in (-1, 1):
        face = panel(0, side*12.38, 0, side)
        for x in (8.75, 14.6, 20.25, 26.0):
            u = -side*x
            rose(mesh, face, u, 10.55, .81, fine)
            for i in (-1, 0, 1):
                opening(mesh, face, u+i*.91, 3.63, 7.86 if i == 0 else 7.50,
                        .39, .87, fine and i == 0, mullion=True)
            if fine:
                for i in (-1, 1):
                    disc(mesh, face, u+i*1.04, 9.35, .29, 8, GLASS, .063)
        for x in (6.55, 11.4, 17.3, 23.1, 28.7):
            a, b = sorted((side*12.23, side*12.97))
            box(mesh, x-.38, x+.38, a, b, -.46, 10.81, BRICK)
            if fine:
                shed(mesh, x-.46, x+.46, a-.055, b+.055,
                     10.72 if side < 0 else 11.16, 11.16 if side < 0 else 10.72)
        a, b = sorted((side*12.25, side*12.78))
        box(mesh, 6.51, 29.38, a, b, -.45, 2.37, BRICK)
        shed(mesh, 6.48, 29.31, a-.06, b+.06, 2.37 if side < 0 else 2.67, 2.67 if side < 0 else 2.37)
        face = panel(33.7, side*16.15, 0, side)
        for u in (-2.32, 0, 2.32):
            opening(mesh, face, u, 3.45, 10.06 if u == 0 else 8.80,
                    .72, 1.37, fine, mullion=True)
            if fine:
                opening(mesh, face, u*.75, 12.31, 13.07 if u else 15.05,
                        .25, .47, False, TRIM)
        for x in (29.36, 38.09):
            a, b = sorted((side*15.51, side*16.88))
            box(mesh, x-.49, x+.49, a, b, -.46, 11.35, BRICK)
            if fine:
                shed(mesh, x-.55, x+.55, a-.08, b+.08,
                     11.25 if side < 0 else 11.85, 11.85 if side < 0 else 11.25)
        if fine:
            for x in (39.65, 41.65, 44.24, 47.15):
                opening(mesh, panel(0, side*5.35, 0, side), -side*x, 9.2, 11.08, .53, .78, True)
            opening(mesh, panel(46.67, side*15.36, 0, side), 0, 2.27, 4.39, .61, .71, True)
    for x, y0, y1 in ((-.35, -12.5, 12.5),):
        box(mesh, x-.22, x+.04, y0, y1, eave-.49, eave+.08, BRICK)
        if fine:
            for y in np.arange(y0+.31, y1-.09, .47):
                mesh.face([(x-.235, y+dy, eave+dz) for dy, dz in
                           ((-.14, -.24), (0, -.38), (.14, -.24), (0, -.10))], STONE, normal=(-1, 0, 0))
    if fine:
        for side in (-1, 1):
            face = panel(0, side*12.38, 0, side)
            for x in np.arange(6.76, 29.17, .44):
                mesh.face([face(-side*x+du, eave+dz, .066) for du, dz in
                           ((-.13, -.23), (0, -.37), (.13, -.23), (0, -.09))], STONE)
        for dx, dy in ((.74, .67), (.74, -.67)):
            face = panel(51.36, math.copysign(3.70, dy), dx, dy)
            opening(mesh, face, 0, 4.15, 9.01, .66, 1.23, True, mullion=True)
        opening(mesh, panel(52.78, 0, 1, 0), 0, 3.98, 9.64, .89, 1.25, True, mullion=True)


def round_arch(half, spring, steps):
    return [(half*math.cos(j*math.pi/steps), spring+half*math.sin(j*math.pi/steps))
            for j in range(steps+1)]


def belfry(mesh, d, level, outline):
    fine = level == 0
    eave, ridge = d["eave_m"], d["ridge_m"]
    x, y = 3.98, 3.59
    if level == 2:
        box(mesh, -x, x, -y, y, -1.35, eave, STONE)
    else:
        mesh.prism(outline, -1.35, 4.02, STONE)
        floor = 5.03
        steps = 10 if fine else 6
        for dx, dy, depth, width in ((1, 0, x, y), (-1, 0, x, y), (0, 1, y, x), (0, -1, y, x)):
            view = panel(depth*dx, depth*dy, dx, dy)
            spring = 6.60
            inner = round_arch(.93, spring, steps)
            for sign in (-1, 1):
                a, b = sorted((sign*.93, sign*width))
                mesh.face([view(u, z) for u, z in ((a, 4.02), (b, 4.02), (b, eave), (a, eave))], STONE)
            mesh.face([view(u, z) for u, z in ((-.93, 4.02), (.93, 4.02), (.93, floor), (-.93, floor))], STONE)
            for a, b in zip(inner, inner[1:]):
                mesh.face([view(*b), view(*a), view(a[0], eave), view(b[0], eave)], STONE)
            rim = [(inner[-1][0], floor), (inner[0][0], floor), *inner]
            outer = [(u * 1.29, floor-.23 if z == floor else z+.20*(z-spring)/.93)
                     for u, z in rim]
            ring_face(mesh, view, rim, outer, TRIM, .045)
            for j, p in enumerate(rim):
                q = rim[(j+1) % len(rim)]
                mesh.face([view(*p, .045), view(*q, .045), view(*q, -.66), view(*p, -.66)], STONE)
            if dx == 1 or (dx == -1 and fine):
                door = [(-1.01, .12), (1.01, .12), *round_arch(1.01, 2.10, steps)]
                border = [(u*1.28, .10 if z <= .12 else z+.24*max(z-2.1, 0)/1.01) for u, z in door]
                ring_face(mesh, view, door, border, TRIM, .16)
                mesh.face([view(*p, .041) for p in door], WOOD)
                if fine:
                    mesh.face([view(u, z, .051) for u, z in
                               ((-.024, .17), (.024, .17), (.024, 2.17), (-.024, 2.17))], IRON)
                    for z in (.58, 1.45):
                        mesh.face([view(u, z+dz, .052) for u, dz in
                                   ((-.97, 0), (.97, 0), (.97, .056), (-.97, .056))], WOOD)
                    niche = [(-.45, 4.10), (.45, 4.10), *round_arch(.45, 4.35, 6)]
                    niche_rim = [(u*1.2, z+.10*(z-4.1)/.70) for u, z in niche]
                    ring_face(mesh, view, niche, niche_rim, TRIM, .094)
                    mesh.face([view(*p, .051) for p in niche], "brick_red")
        lower = rect(-x-.17, x+.17, -y-.17, y+.17)
        upper = rect(-x+.01, x-.01, -y+.01, y-.01)
        mesh.extrude([(*p, 3.95) for p in lower], [(*p, 4.14) for p in upper], "roof_tiles_red")
        if fine:
            # Bell and timber yoke visible through the opposite arches.
            rings(mesh, [(0, 0, h, r) for h, r in ((5.63, .69), (5.76, .68), (6.16, .40), (6.66, .32), (6.82, .22))],
                  IRON, sides=10)
            beam(mesh, (-2.9, 0, 6.92), (2.9, 0, 6.92), .28, WOOD)
            beam(mesh, (0, 0, 5.45), (0, 0, 6.14), .12, IRON, sides=4)
    plan = rect(-x-.29, x+.29, -y-.29, y+.29)
    if level < 2:
        mesh.extrude([(*p, eave-.16) for p in plan], [(*p, eave) for p in plan], IRON)
    for i, a in enumerate(plan):
        b = plan[(i+1) % len(plan)]
        mesh.face([(*a, eave), (*b, eave), (0, 0, ridge)], TILES)
    if not level == 2:
        cross(mesh, 0, 0, ridge, d["cross_top_m"], .55)


def export(name, build, ring):
    asset = "korycin_" + name
    prototype = "landmark_" + asset
    directory = LANDMARKS / asset
    dims = json.loads((directory / "dims.json").read_text(encoding="utf-8"))
    axis = dims["axis"]
    u = np.asarray(axis["u"])
    u /= np.linalg.norm(u)
    rotation = np.array([u, [-u[1], u[0]]])
    footprint = (np.asarray(ring) - ORIGIN).round(3)
    xy = (footprint[:-1] - axis["origin_en"]) @ rotation.T
    edge = np.roll(xy, -1, axis=0)
    if (xy[:, 0]*edge[:, 1] - xy[:, 1]*edge[:, 0]).sum() < 0:
        xy = xy[::-1]
    glb = GLB(M)
    tris, materials = [], set()
    for level, limit in enumerate(dims["budget"]):
        mesh = SurfaceMesh()
        build(mesh, dims["authored_overrides"], level, xy)
        primitives = list(mesh.primitives(Vector((0, 0, 0))))
        for prim in primitives:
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
        "footprint_local_en": footprint.tolist(),
        "tris": tris,
        "materials": sorted(materials),
    }
    (directory / f"{asset}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    site = json.loads((LANDMARKS / "korycin_church/bdot-shells.geojson").read_text(encoding="utf-8"))
    for name, build, feature in zip(("church", "belfry"), (church, belfry), site["features"]):
        export(name, build, feature["geometry"]["coordinates"][0][0])
