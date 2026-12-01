"""Build the Suchowola skyline GLBs with shared world materials in Blender."""
import hashlib
import json
import math
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_grajewo_church import beam, box, panel, rect
from make_radule_church import GLB, M, REPO, SurfaceMesh, Vector, np

LANDMARKS = REPO / "art-source/world/landmarks"
ORIGIN = np.array([771851, 643327])
WALL, TRIM, ROOF, IRON = "plaster_white", "plaster_light", "roof_sheet_grey", "fence_anthracite"
STEEL, GOLD = "truss_steel", "monument_gilt"


def arch_panel(mesh, project, u, half, bottom, spring, mat, detail):
    points = [(u-half, bottom), (u+half, bottom)] + [
        (u + half * math.cos(angle), spring + half * math.sin(angle))
        for angle in np.linspace(0, math.pi, 7 if detail else 4)
    ]
    outward = Vector(project(0, 0, 1)) - Vector(project(0, 0))
    mesh.face([project(x, z, .022) for x, z in points], mat, normal=outward)


def pediment(mesh, west, y, half, base, top):
    contour = [(-half, base), (half, base), (0, top)]
    project = panel(west, y, -1, 0)
    mesh.extrude([project(x, z, -.35) for x, z in contour],
                 [project(x, z, .25) for x, z in contour], WALL)


def church(mesh, dims, level):
    nave = dims["nave"]
    west, east = nave["u_m"]
    south, north = nave["v_m"]
    eave, ridge = nave["eave_m"], nave["ridge_m"]
    mid = (south + north) / 2
    box(mesh, west, east, south, north, -2, eave, WALL)
    for u, normal in ((west, (-1, 0, 0)), (east, (1, 0, 0))):
        mesh.face([(u, south, eave), (u, north, eave), (u, mid, ridge)], WALL, normal=normal)
    for y in (south, north):
        mesh.face([(west, y, eave), (east, y, eave), (east, mid, ridge), (west, mid, ridge)],
                  ROOF, normal=(0, (1 if y == north else -1) * (ridge-eave), (north-south)/2))

    apse = dims["apse"]
    ring = [(east + apse["east_radius_m"] * math.cos(a), apse["center_v_m"] + apse["half_width_m"] * math.sin(a))
            for a in np.linspace(-math.pi/2, math.pi/2, (13, 9, 6)[level])]
    mesh.prism(ring, -2, apse["eave_m"], WALL)
    for a, b in zip(ring, ring[1:]):
        mesh.face([(*a, apse["eave_m"]), (*b, apse["eave_m"]),
                   (east, apse["center_v_m"], apse["ridge_m"])], ROOF)
    # Axial gable between the towers. The stepped shoulder reads even in the west silhouette.
    box(mesh, west-.34, west+2.6, -3.76, 3.76, -2, 16.9, WALL)
    pediment(mesh, west-.34, 0, 3.9, 16.9, dims["front_pediment_m"])
    for tower in dims["towers"]:
        x, y = tower["u_m"], tower["v_m"]
        a, b = tower["width_m"]/2, tower["depth_m"]/2
        cornice, top = dims["tower_cornice_m"], tower["top_m"]
        box(mesh, x-a, x+a, y-b, y+b, -2, cornice, WALL)
        roof_ring = rect(x-a-.12, x+a+.12, y-b-.12, y+b+.12)
        tip = top - dims["spire_cross_m"]
        for p, q in zip(roof_ring, roof_ring[1:] + roof_ring[:1]):
            mesh.face([(*p, cornice), (*q, cornice), (x, y, tip if level < 2 else top)], ROOF)
        if level == 2:
            continue
        beam(mesh, (x, y, tip-.07), (x, y, top), .084, IRON)
        beam(mesh, (x, y-.46, top-.44), (x, y+.46, top-.44), .075, IRON)
        for h in (cornice-.29, 19.1, 14.15) if level == 0 else (cornice-.29,):
            box(mesh, x-a-.17, x+a+.17, y-b-.17, y+b+.17, h, h+.26, TRIM)
        pediment(mesh, x-a, y, b+.2, cornice-.03, cornice+.92)
        for dx, dy, edge in ((-1, 0, a), (1, 0, a), (0, -1, b), (0, 1, b)):
            view = panel(x+dx*edge, y+dy*edge, dx, dy)
            arch_panel(mesh, view, 0, .87, 19.48, 21.72, IRON, level == 0)
        if level == 0:
            arch_panel(mesh, panel(x-a, y, -1, 0), 0, .76, 14.5, 16.85, "glass", True)
    if level < 2:
        for side in (-1, 1):
            y = south if side == -1 else north
            view = panel(0, y, 0, side)
            for x in (-15, -9.5, -4, 1.5, 7, 12.5, 18):
                arch_panel(mesh, view, -side*x, .76, 3.75, 7.7, "glass", level == 0)
    if level == 0:
        # Facade detail is inferred from the west reference and omitted in the skyline LOD.
        front = panel(west-.34, 0, -1, 0)
        arch_panel(mesh, front, 0, .99, .27, 3.85, "wood_planks_stain", True)
        pediment(mesh, west-.34, 0, 1.46, 4.65, 5.3)
        box(mesh, west-.56, west+.18, south-.14, north+.14, 10.01, 10.34, WALL)
        box(mesh, west-.49, west+.18, south-.12, north+.12, 9.79, 10.01, TRIM)
        for y, face in ((-8.8, west-.05), (-2.44, west-.34), (2.44, west-.34), (8.35, west-.05)):
            view = panel(face, y, -1, 0)
            arch_panel(mesh, view, 0, .62, 3.45, 6.05, TRIM, True)
            box(mesh, face-.12, face+.04, y-.75, y+.75, 3.35, 3.51, WALL)
        for y in (-10.6, -6.3, 5.95, 10.2):
            box(mesh, west-.20, west+.04, y-.17, y+.17, 1.28, 9.79, WALL)
        for face_y in (-2.94, 2.94):
            box(mesh, west-.52, west-.32, face_y-.15, face_y+.15, .55, 16.9, TRIM)


def papal_arch(mesh, dims, level):
    span, rise, depth, width = (dims[k] for k in ("span_m", "rise_m", "truss_depth_m", "transverse_width_m"))
    radius = (span-depth) / 2

    def chord(a, across, radial):
        return ((radius + radial) * math.cos(a), across,
                (rise - depth/2 + radial) * math.sin(a))

    panels = (18, 12, 8)[level]
    angles = np.linspace(0, math.pi, panels+1)
    if level == 2:
        # Keep a continuous outer and inner chord, with open sky between them.
        for radial in (-depth/2, depth/2):
            sections = [[chord(a, across, radial + offset) for across, offset in
                         ((-width/2, -.12), (width/2, -.12), (width/2, .12), (-width/2, .12))]
                        for a in angles]
            for a, b in zip(sections, sections[1:]):
                for i in range(4):
                    j = (i+1) % 4
                    mesh.face([a[i], b[i], b[j], a[j]], STEEL)
    else:
        for i, (a, b) in enumerate(zip(angles, angles[1:])):
            for across in (-width/2, width/2):
                low, high = -depth/2, depth/2
                for radial in (low, high):
                    beam(mesh, chord(a, across, radial), chord(b, across, radial), .12, STEEL)
                beam(mesh, chord(a, across, low), chord(a, across, high), .08, STEEL, sides=3)
                beam(mesh, chord(a, across, low), chord(b, across, high), .073, STEEL, sides=3)
                if level == 0:
                    beam(mesh, chord(a, across, high), chord(b, across, low), .073, STEEL, sides=3)
            if level == 0:
                for radial in (-depth/2, depth/2):
                    beam(mesh, chord(a, -width/2, radial), chord(a, width/2, radial), .08, STEEL, sides=3)
                    start, end = (-1, 1) if i % 2 == 0 else (1, -1)
                    beam(mesh, chord(a, start*width/2, radial), chord(b, end*width/2, radial), .07, STEEL, sides=3)

    for x in (-radius, radius):
        box(mesh, x-.64, x+.64, -width*.57, width*.57, -1.4, .25, "viaduct_concrete")
    cross_z = rise-.7
    beam(mesh, (0, .92, cross_z-dims["cross_height_m"]*.64),
         (0, .92, cross_z+dims["cross_height_m"]*.36), .16, GOLD)
    beam(mesh, (-.92, .92, cross_z+.38), (.92, .92, cross_z+.38), .15, GOLD)


def export(asset, build, footprint=None):
    directory = LANDMARKS / asset
    dims = json.loads((directory / "dims.json").read_text(encoding="utf-8"))
    axis = np.asarray(dims["axis"]["u"])
    axis /= np.linalg.norm(axis)
    rotation = np.array([axis, [-axis[1], axis[0]]])
    glb = GLB(M)
    tris, materials = [], set()
    for level, limit in enumerate(dims["budget"]):
        mesh = SurfaceMesh()
        build(mesh, dims["authored_overrides"], level)
        prims = list(mesh.primitives(Vector((0, 0, 0))))
        for p in prims:
            p["V"][:, :2] = p["V"][:, :2] @ rotation
            p["N"][:, :2] = p["N"][:, :2] @ rotation
        count = sum(len(p["T"]) for p in prims)
        print(f"{asset} LOD{level}: {count}/{limit}", flush=True)
        if not 0 < count <= limit:
            raise ValueError(f"{asset} LOD{level} exceeds its triangle budget")
        suffix = f".lod{level}" if level else ""
        glb.add_mesh(f"landmark_{asset}{suffix}", prims)
        tris.append(count)
        materials.update(p["mat"] for p in prims)
    payload = glb.bytes({"asset": asset})
    (directory / f"{asset}.glb").write_bytes(payload)
    meta = {
        "prototype": "landmark_" + asset,
        "glb_sha256": hashlib.sha256(payload).hexdigest(),
        "dims_sha256": hashlib.sha256(json.dumps(dims, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
        "tris": tris,
        "materials": sorted(materials),
    }
    if footprint is not None:
        meta["footprint_local_en"] = (np.asarray(footprint) - ORIGIN).round(3).tolist()
    (directory / f"{asset}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    raw = json.loads((LANDMARKS / "suchowola_church/bdot-shell.geojson").read_text(encoding="utf-8"))
    export("suchowola_church", church, raw["features"][0]["geometry"]["coordinates"][0][0])
    export("suchowola_papal_arch", papal_arch)
