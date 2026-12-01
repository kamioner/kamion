"""Build the church of St Agnes, with separate authored silhouettes at each LOD."""
import hashlib
import json
import math
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))

from make_grajewo_church import arch, box, cross, disc, panel, rect, rings
from make_radule_church import GLB, M, REPO, SurfaceMesh, Vector, np

ASSET = "goniadz_church"
PROTOTYPE = f"landmark_{ASSET}"
SOURCE = REPO / "art-source/world/landmarks" / ASSET
ORIGIN = np.array([747275, 631039])
WALL, ROOF, DARK, BASE, WOOD = (
    "plaster_white", "grajewo_roof_graphite", "hall_flashing", "fieldstone_plinth", "wood_planks_stain",
)


def skin(mesh, a, b, material):
    for i, p in enumerate(a):
        j = (i + 1) % len(a)
        mesh.face([p, a[j], b[j], b[i]], material)


def walls(mesh, polygon, bottom, top, material=WALL):
    skin(mesh, [(*p, bottom) for p in polygon], [(*p, top) for p in polygon], material)


def roof(mesh, limits, profile):
    """Hipped roof with a steep lower pitch and a shallower upper pitch."""
    x0, x1, y0, y1 = limits
    edge = None
    for z, inset_x, inset_y in profile:
        ring = [(*p, z) for p in rect(x0 + inset_x, x1 - inset_x, y0 + inset_y, y1 - inset_y)]
        if edge:
            skin(mesh, edge, ring, ROOF)
        edge = ring


def polygon_roof(mesh, polygon, eave, peak):
    for i, p in enumerate(polygon):
        mesh.face([(*p, eave), (*polygon[(i + 1) % len(polygon)], eave), peak], ROOF)


def windows(mesh, project, centres, z, radius, level):
    for centre in centres:
        sides = 12 if level == 0 else 8
        disc(mesh, project, centre, z, radius, sides, DARK, .035)
        if level == 0:
            for a, b, c, d in (
                (centre - .035, z - radius, centre + .035, z + radius),
                (centre - radius, z - .032, centre + radius, z + .032),
            ):
                mesh.face([project(u, h, .059) for u, h in ((a, b), (c, b), (c, d), (a, d))], WALL)


def helm(mesh, x, y, profile, level):
    # Square sheet-metal skirts and faceted bulbs have distinct shoulders in the photographs.
    if level == 2:
        rings(mesh, [(x, y, z, r * math.sqrt(2)) for z, r in profile],
              ROOF, sides=4, phase=math.pi / 4, cap=False)
        return
    sections = []
    for z, r in profile:
        cut = min(.30, r * .27)
        sections.append([(x + u, y + v, z) for u, v in (
            (-r + cut, -r), (r - cut, -r), (r, -r + cut), (r, r - cut),
            (r - cut, r), (-r + cut, r), (-r, r - cut), (-r, -r + cut),
        )])
    for a, b in zip(sections, sections[1:]):
        skin(mesh, a, b, ROOF)


def tower(mesh, x, y, eave, d, level):
    half = 2.72
    base = rect(x-half, x+half, y-half, y+half)
    upper = rect(x-2.46, x+2.46, y-2.46, y+2.46)
    if level == 2:
        walls(mesh, base, -2.0, eave)
    else:
        walls(mesh, base, -2.0, 19.35)
        walls(mesh, upper, 19.25, eave)
    if level < 2:
        for h, width, thick in ((19.3, 2.86, .28), (19.8, 2.68, .14), (eave-.33, 2.73, .25)):
            box(mesh, x-width, x+width, y-width, y+width, h, h+thick, WALL)
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            windows(mesh, panel(x+2.46*dx, y+2.46*dy, dx, dy), [0], 22.18, .83, level)
            if level == 0:
                project = panel(x+half*dx, y+half*dy, dx, dy)
                for z in (4.6, 8.15, 11.7, 15.25):
                    mesh.face([project(u, h, .025) for u, h in (
                        (-.20, z), (.20, z), (.20, z+.80), (-.20, z+.80)
                    )], DARK)
    profile = [(eave-.10, 2.95), (eave+1.92, 1.77), (eave+2.48, 1.77),
               (eave+3.46, .74), (eave+4.49, 1.17), (eave+5.33, .61),
               (d["helm_tip_m"], .10)]
    helm(mesh, x, y, profile, level)
    if level < 2:
        cross(mesh, x, y, d["helm_tip_m"]-.18, d["cross_top_m"], .57, .067)
    else:
        # A tapered finial holds the height of both towers in the distant silhouette.
        polygon_roof(mesh, rect(x-.11, x+.11, y-.11, y+.11), d["helm_tip_m"]-.01,
                     (x, y, d["cross_top_m"]))


def body(mesh, d, level):
    for name in ("nave", "chancel", "north_aisle", "south_aisle"):
        limits = d[name]
        x0, x1, y0, y1 = limits
        if level == 2 and name == "nave":
            x0 = -18.58
        if name in ("nave", "chancel"):
            is_nave = name == "nave"
            eave = 15.30 if is_nave else 14.15
            ridge = d["nave_ridge_m"] if is_nave else 22.56
            if level < 2:
                roof(mesh, [x0-.45, x1+.45, y0-.37, y1+.37],
                     [(eave-.08, 0, 0), (18.7, .85, 2.65), (ridge, 1.95, (y1-y0)/2+.37)])
        else:
            eave = 6.95
            slope = (-1 if name == "north_aisle" else 1)
            wall_side = y0 if slope < 0 else y1
            high_y = wall_side + slope * .6
            low_y = y1 + .26 if slope < 0 else y0 - .26
            mesh.face([(x0, low_y, eave), (x1, low_y, eave), (x1, high_y, 9.54), (x0, high_y, 9.54)],
                      ROOF, normal=(0, -slope, 1))
            for x, sign in ((x0, -1), (x1, 1)):
                mesh.face([(x, low_y, eave), (x, high_y, eave), (x, high_y, 9.54)], WALL, normal=(sign, 0, 0))
        walls(mesh, rect(x0, x1, y0, y1), -2.0, eave)

    if level == 2:
        # A continuous distant ridge avoids a gap at the small crossing hip.
        roof(mesh, [-18.94, 21.85, -8.02, 3.82],
             [(15.23, 0, 0), (18.7, 1, 2.65), (d["nave_ridge_m"], 2.35, 5.92)])
        # Close the strip above the lower chancel cornice under the shared far roof.
        x0, x1, y0, y1 = d["chancel"]
        walls(mesh, rect(x0, x1, y0, y1), 14.14, 15.66)
    else:
        # The crossing carries a transverse hip. It laps both longitudinal
        # roof sections at the height measured in the GUGiK crossing planes.
        roof(mesh, [3.95, 10.77, -8.15, 3.89],
             [(16.7, 0, 0), (19.15, 1.15, .55), (d["nave_ridge_m"]-.08, 3.41, 2.25)])

    for name, eave, top in (("chapel", 10.05, 16.64), ("north_annex", 6.95, 9.36), ("south_annex", 6.95, 9.41)):
        if level == 2 and name != "chapel":
            continue
        outline = d[name]
        walls(mesh, outline, -2.0, eave)
        x, y = np.mean(outline, axis=0)
        overhang = [(x + (a-x)*1.06, y + (b-y)*1.06) for a, b in outline]
        polygon_roof(mesh, overhang, eave-.07, (x, y, top))
        if name == "chapel":
            profile = [(top-.85, .72), (top+.05, .75), (top+.78, .18), (top+1.9, .06)]
            helm(mesh, x, y, profile if level < 2 else [profile[0], profile[-1]], level)
            if level == 0:
                cross(mesh, x, y, top+1.85, top+2.8, .25, .038)

    # The slender ridge lantern remains distinct from the main roof at distance.
    profile = [(21.1, 1.07), (22.75, 1.06), (23.55, .58),
               (25.10, .45), (25.55, .70), (26.8, .12), (28.2, .06)]
    helm(mesh, 6.55, -1.50, profile if level < 2 else profile[::2], level)


def facades(mesh, d, level):
    for side in (-1, 1):
        for name, centres, z, r in (
            ("nave", [-9.9, -5.3, -.75, 3.8], 12.62, .83),
            ("chancel", [12.3, 17.6], 11.72, .79),
            ("north_aisle" if side > 0 else "south_aisle", [-10, -5.3, -.7, 3.6], 4.93, .73),
        ):
            x0, x1, y0, y1 = d[name]
            y = y1 if side > 0 else y0
            project = panel(0, y, 0, side)
            windows(mesh, project, [-x*side for x in centres], z, r, level)
            for x in [(a+b)*.5 for a, b in zip(centres, centres[1:])]:
                h0 = 9.55 if name in ("nave", "chancel") else .23
                h1 = 14.85 if name == "nave" else 13.82 if name == "chancel" else 6.85
                box(mesh, x-.19, x+.19, y-.12, y+.12, h0, h1, WALL)
            if level == 0 and h0 < 1:
                box(mesh, x0, x1, y-.09, y+.09, -.12, .43, BASE)
    outline = d["chapel"]
    for a, b in zip(outline, outline[1:] + outline[:1]):
        mid = np.mean([a, b], axis=0)
        if mid[1] > -13.7:
            continue
        edge = Vector((b[0]-a[0], b[1]-a[1], 0)).normalized()
        windows(mesh, panel(*mid, edge.y, -edge.x), [0], 7.76, .86, level)

    box(mesh, -18.62, -15.85, -6.25, 1.16, -2, 15.68, WALL)
    roof(mesh, [-18.89, -15.51, -6.45, 1.36], [(15.65, 0, 0), (18.43, 1.69, 1.82)])
    front = panel(-18.62, -2.52, -1, 0)
    windows(mesh, front, [0], 11.1, 1.03, level)
    if level == 0:
        arch(mesh, front, 0, .35, 3.41, 1.19, 8, glazing=WOOD, trim=.18, depth=.15)
        for z, x in ((.05, -19.35), (.17, -19.12), (.29, -18.89)):
            box(mesh, x, -18.60, -4.06, -.98, -.13, z, BASE)
        for x, y, sign in ((-7.5, -12.06, -1), (-5.5, 7.22, 1)):
            view = panel(x, y, 0, sign)
            arch(mesh, view, 0, .21, 2.21, .66, 6, glazing=WOOD, trim=.10)


def main():
    dims = json.loads((SOURCE / "dims.json").read_text(encoding="utf-8-sig"))
    ring = json.loads((SOURCE / "bdot-shells.geojson").read_text(encoding="utf-8"))["features"][0]
    footprint = (np.array(ring["geometry"]["coordinates"][0][0]) - ORIGIN).round(3)
    u = np.asarray(dims["axis"]["u"])
    u /= np.linalg.norm(u)
    rotation = np.array([u, [-u[1], u[0]]])
    design = dims["authored_overrides"]
    glb = GLB(M)
    tris, materials = [], set()
    for level, limit in enumerate(dims["budget"]):
        mesh = SurfaceMesh()
        body(mesh, design, level)
        for (x, y), eave in zip(design["tower_centres_uv"], design["tower_eaves_m"]):
            tower(mesh, x, y, eave, design, level)
        if level < 2:
            facades(mesh, design, level)
        primitives = list(mesh.primitives(Vector((0, 0, 0))))
        for prim in primitives:
            prim["V"][:, :2] = prim["V"][:, :2] @ rotation
            prim["N"][:, :2] = prim["N"][:, :2] @ rotation
        count = sum(len(p["T"]) for p in primitives)
        print(f"{PROTOTYPE} LOD{level}: {count}/{limit}", flush=True)
        if not 0 < count <= limit:
            raise ValueError(f"{PROTOTYPE} LOD{level} exceeds its triangle budget")
        glb.add_mesh(PROTOTYPE + (f".lod{level}" if level else ""), primitives)
        tris.append(count)
        materials.update(p["mat"] for p in primitives)
    payload = glb.bytes({"asset": ASSET})
    (SOURCE / f"{ASSET}.glb").write_bytes(payload)
    meta = {"prototype": PROTOTYPE, "glb_sha256": hashlib.sha256(payload).hexdigest(),
            "dims_sha256": hashlib.sha256(json.dumps(dims, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
            "footprint_local_en": footprint.tolist(), "tris": tris, "materials": sorted(materials)}
    (SOURCE / f"{ASSET}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
