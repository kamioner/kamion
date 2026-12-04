"""Offline B-268 pilot. Reads cached context GLBs and writes only task artifacts."""
import hashlib
import json
from collections import defaultdict
from itertools import pairwise
from math import ceil, cos, floor, pi, radians, sin
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / "artifacts/codex-b268-s25"
SOURCE = ROOT / "art-source/world/rail/dw671-line38/supports.authored.json"


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def xy(en, origin):
    # The cached glTF places east on -X and north on +Z. Blender imports +Z as -Y.
    return Vector((origin[0] - en[0], origin[1] - en[1]))


def xyz(point, height):
    return Vector((*point, height))


def tile_chunk(point, size):
    return floor((1024 - point.x) / size), floor((1024 + point.y) / size)


def material(name, color, roughness, metallic=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    for key, value in (("Base Color", (*color, 1)), ("Roughness", roughness), ("Metallic", metallic)):
        bsdf.inputs[key].default_value = value
    return mat


class Batch:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.slots = []

    def tube(self, rings, slot, cap=False):
        sides = len(rings[0])
        start = len(self.vertices)
        self.vertices.extend(v for ring in rings for v in ring)
        for index in range(len(rings) - 1):
            a = start + sides * index
            b = a + sides
            for i in range(sides):
                j = (i + 1) % sides
                self.faces.append((a + i, a + j, b + j, b + i))
                self.slots.append(slot)
        if cap:
            self.faces.extend((tuple(reversed(range(start, start + sides))),
                               tuple(range(b, b + sides))))
            self.slots.extend((slot, slot))

    def rod(self, a, b, radius, sides, slot, end_radius=None):
        axis = (b - a).normalized()
        across = axis.orthogonal().normalized()
        up = axis.cross(across)
        self.tube([ring(a, across, up, radius, sides),
                   ring(b, across, up, radius if end_radius is None else end_radius, sides)], slot, cap=True)

    def object(self, name, collection, materials):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        for mat in materials:
            mesh.materials.append(mat)
        for face, slot in zip(mesh.polygons, self.slots, strict=True):
            face.material_index = slot
        mesh.calc_loop_triangles()
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        return len(mesh.loop_triangles)


def ring(center, across, up, radius, sides):
    return [center + radius * (across * cos(2 * pi * i / sides) + up * sin(2 * pi * i / sides))
            for i in range(sides)]


def project(base, segments):
    best = None
    for a, b in segments:
        delta = b - a
        t = min(1.0, max(0.0, (base - a).dot(delta) / delta.length_squared))
        projected = a + t * delta
        dist = (base - projected).length
        if best is None or dist < best[0]:
            best = dist, projected, delta.normalized()
    return best


def import_context(folder):
    terrains, roads = [], []
    sources = []
    for x in range(3):
        for y in range(4, 8):
            path = folder / f"chunk_{x}_{y}.glb"
            with path.open("rb") as stream:
                sources.append({"file": path.name, "sha256": hashlib.file_digest(stream, "sha256").hexdigest()})
            previous = set(bpy.data.objects)
            bpy.ops.import_scene.gltf(filepath=str(path))
            for obj in set(bpy.data.objects) - previous:
                group = obj.name.split(".")[0]
                if group == "terrain_lod0":
                    terrains.append(obj)
                elif group == "road_collision":
                    roads.append(obj)
                    obj.hide_render = True
                elif group not in {"road", "markings", "rail_lod0", "rail_crossing", "banks", "water", "wires"}:
                    bpy.data.objects.remove(obj, do_unlink=True)
    depsgraph = bpy.context.evaluated_depsgraph_get()
    return ([BVHTree.FromObject(obj, depsgraph) for obj in terrains],
            [BVHTree.FromObject(obj, depsgraph) for obj in roads], sources)


def context_materials(textures):
    """Neutral previews of the context materials whose Unity shaders are absent."""
    colors = {
        "terrain_grass": (0.105, 0.137, 0.051),
        "road_asphalt": (0.095, 0.087, 0.079),
        "curb_concrete": (0.25, 0.23, 0.20),
        "rail_bed": (0.09, 0.066, 0.051),
        "rail_crossing_panel": (0.15, 0.13, 0.11),
        "marking_white": (0.53, 0.51, 0.44),
    }
    for mat in bpy.data.materials:
        name = mat.name.split(".")[0]
        if name not in colors or not mat.use_nodes:
            continue
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        bsdf = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
        for field in ("Base Color", "Metallic", "Roughness"):
            for link in list(bsdf.inputs[field].links):
                links.remove(link)
        bsdf.inputs["Base Color"].default_value = (*colors[name], 1)
        bsdf.inputs["Metallic"].default_value = 0.0
        bsdf.inputs["Roughness"].default_value = 0.89
        if name == "rail_bed":
            image = nodes.new("ShaderNodeTexImage")
            image.image = bpy.data.images.load(str(textures / "rail_bed.png"), check_existing=True)
            links.new(image.outputs["Color"], bsdf.inputs["Base Color"])
        elif name == "terrain_grass":
            coords = nodes.new("ShaderNodeTexCoord")
            noise = nodes.new("ShaderNodeTexNoise")
            noise.inputs["Scale"].default_value = 0.21
            noise.inputs["Detail"].default_value = 3
            ramp = nodes.new("ShaderNodeValToRGB")
            ramp.color_ramp.elements[0].color = (0.060, 0.091, 0.030, 1)
            ramp.color_ramp.elements[1].color = (0.145, 0.155, 0.066, 1)
            links.new(coords.outputs["Object"], noise.inputs["Vector"])
            links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
            links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])


def surface(point, bvhs):
    origin = xyz(point, 300)
    hit = [tree.ray_cast(origin, Vector((0, 0, -1)))[0] for tree in bvhs]
    return max(vertex.z for vertex in hit if vertex is not None)


def support_geometry(batch, base, ground, anchor, direction, values, high):
    sides = 8 if high else 4
    foot_bottom = xyz(base, ground - values["foot_embedment"])
    foot_top = xyz(base, ground + values["foot_above_ground"])
    stem_top = xyz(base, anchor.z + 1.52)
    batch.rod(foot_bottom, foot_top, 0.32, 4, 1)
    batch.rod(foot_top, stem_top, 0.14, 4, 0, end_radius=0.085)
    upper_anchor = anchor + Vector((0, 0, values["messenger_over_contact_at_mast"]))
    batch.rod(stem_top, upper_anchor, 0.036, sides, 0)
    batch.rod(xyz(base, anchor.z - 0.38), upper_anchor, 0.027, sides, 0)
    registration = anchor + xyz(direction * 0.36, 0.045)
    batch.rod(xyz(base, anchor.z + 0.12), registration, 0.023, sides, 0)
    if high:
        brace = xyz(base, anchor.z - 0.38)
        for fraction in (0.12, 0.19, 0.26):
            insulator = brace.lerp(upper_anchor, fraction)
            length = (upper_anchor - brace).normalized() * 0.036
            batch.rod(insulator - length, insulator + length, 0.072, 8, 1)
        batch.rod(registration, anchor, 0.017, sides, 0)
        batch.rod(xyz(base, anchor.z + 0.3), xyz(base, anchor.z + 0.47), 0.18, 8, 0)
    else:
        batch.rod(registration, anchor, 0.017, sides, 0)


def wire_span(batches, anchors, values, size, high):
    start, end = anchors
    delta = end - start
    plan_delta = delta.to_2d()
    length = plan_delta.length
    across = Vector((-delta.y, delta.x, 0)).normalized()
    up = Vector((0, 0, 1))
    sides = 6 if high else 3
    steps = ceil(length / values["wire_step"])
    cuts = {}
    for axis in (0, 1):
        if not delta[axis]:
            continue
        for boundary in range(-1024 + size, 1024, size):
            t = (boundary - start[axis]) / delta[axis]
            if 0 < t < 1:
                cuts.setdefault(t, {})[axis] = boundary
    breaks = [0.0, *sorted(cuts), 1.0]
    stations = {i / steps for i in range(steps + 1)} | set(cuts)

    def center(t, upper):
        offset = (values["messenger_over_contact_at_mast"] - 4 * values["messenger_sag"] * t * (1 - t)) if upper else 0
        return start.lerp(end, t) + up * offset

    def conductor_ring(t, upper):
        kind = "messenger_radius" if upper else "contact_radius"
        vertices = ring(center(t, upper), across, up, values[kind], sides)
        # Put each split ring in the actual vertical boundary plane.
        for axis, boundary in cuts.get(t, {}).items():
            for vertex in vertices:
                vertex[axis] = boundary
        return vertices

    seam_rows = []
    for upper in (False, True):
        previous = None
        for a, b in pairwise(breaks):
            chunk = tile_chunk(center((a + b) / 2, False).to_2d(), size)
            rings = [conductor_ring(t, upper) for t in sorted(t for t in stations if a <= t <= b)]
            batches[chunk].tube(rings, 2)
            if previous is not None:
                last_chunk, last_ring = previous
                seam_rows.append({"conductor": "messenger" if upper else "contact", "chunks": [last_chunk, chunk],
                                  "ring_vertices": sides, "gap_m": max((v - w).length for v, w in zip(last_ring, rings[0], strict=True))})
            previous = chunk, rings[-1]
    if high:
        for i in range(1, ceil(length / values["dropper_spacing"])):
            t = i * values["dropper_spacing"] / length
            lower = center(t, False)
            batch = batches[tile_chunk(lower.to_2d(), size)]
            batch.rod(lower, center(t, True), values["dropper_radius"], 4, 2)
    return length, seam_rows, len(stations) - steps - 1


def render(scene, output, cameras, heights, layers):
    camera_data = bpy.data.cameras.new("Cab eye")
    camera_data.sensor_fit = "VERTICAL"
    camera = bpy.data.objects.new("Cab eye", camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    world = scene.world
    world.use_nodes = True
    sky = world.node_tree.nodes.get("Background")
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.object
    sun.rotation_euler = (0.46, -0.58, -0.65)
    bpy.ops.object.light_add(type="AREA", location=(732, 533, 165))
    fill = bpy.context.object
    fill.data.shape = "DISK"
    fill.data.size = 165
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 48
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    for weather, energy, fill_energy, angle, color in (
        ("clear", 2.45, 220000, 0.035, (0.26, 0.40, 0.56)),
        ("overcast", 0.30, 690000, 0.80, (0.47, 0.51, 0.56)),
    ):
        sun.data.energy, sun.data.angle, fill.data.energy = energy, angle, fill_energy
        sky.inputs[0].default_value = (*color, 1)
        for entry, ground in zip(cameras, heights, strict=True):
            east, north = entry["pos_en"]
            yaw, pitch = radians(entry["heading_deg"]), radians(entry["pitch_deg"])
            camera.location = (-east, -north, ground + entry["eye_m"])
            camera.rotation_euler = Vector((-sin(yaw) * cos(pitch), -cos(yaw) * cos(pitch), sin(pitch))).to_track_quat("-Z", "Y").to_euler()
            camera_data.angle = radians(entry["fov_deg"])
            for label in ("before", "high", "low"):
                layers["high"].hide_render = label != "high"
                layers["low"].hide_render = label != "low"
                scene.render.filepath = str(output / f"{entry['id']}-{weather}-{label}.png")
                bpy.ops.render.render(write_still=True)
    layers["high"].hide_render = False
    layers["low"].hide_render = True
    layers["low"].hide_viewport = True


def export_profile(collection, profile):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in collection.objects:
        obj.select_set(True)
    target = OUT / f"dw671-line38-{profile}.glb"
    bpy.ops.export_scene.gltf(filepath=str(target), use_selection=True, export_yup=True)
    with target.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    spec = load(SOURCE)
    region = spec["region"]
    source_dir = ROOT / "Data/Regions" / region
    world = ROOT / "Data/raw/derived" / region / "world"
    output = OUT / "blender"
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    scene = bpy.context.scene
    terrain, road, hashes = import_context(world)
    context_materials(world.parent / "textures")
    values, size = spec["design_working_values_m"], spec["chunk_size_m"]
    ways = load(source_dir / "generated/rail_sources.json")["osm"]["ways"]
    way, = [w for w in ways if w["osm_way"] == spec["osm_way"] and w["tags"].get("electrified") == "contact_line"]
    axis = [xy(en, spec["origin_en"]) for en in way["coords"]]
    segments = list(pairwise(axis))
    masts, pole_rows = [], []
    for index, pole in enumerate(spec["authored_overrides"]):
        base = xy(pole["en"], spec["origin_en"])
        distance, on_axis, tangent = project(base, segments)
        normal = Vector((-tangent.y, tangent.x))
        ground = surface(base, terrain)
        rail_head = surface(on_axis, terrain) + 0.342  # ADR 0217 working profile above centre terrain
        anchor = xyz(on_axis + normal * values["stagger"] * (-1) ** index, rail_head + values["contact_over_rail"])
        masts.append((base, ground, anchor, tangent))
        pole_rows.append({"id": pole["id"], "en": pole["en"], "chunk": tile_chunk(base, size),
                          "offset_from_axis_m": distance, "ground_evrf2007_m": ground,
                          "contact_evrf2007_m": anchor.z})
    assert all(2.2 < pole["offset_from_axis_m"] < 6 for pole in pole_rows), pole_rows
    # The crossing pierces span P2–P3. Measure the mesh centreline against the cached road level.
    crossing = load(source_dir / "generated/rail.json")["crossings"][0]
    cross_point = Vector((-crossing["e"], -crossing["n"]))
    second, third = (mast[2] for mast in masts[1:3])
    offset = third - second
    t = (cross_point - second.to_2d()).dot(offset.to_2d()) / offset.to_2d().length_squared
    clearance = second.lerp(third, t).z - crossing["z_road"] - values["contact_radius"]
    assert 0 < t < 1 and clearance > 5.0, clearance
    mats = [material("B268 galvanized steel", (0.18, 0.20, 0.18), 0.68, 0.32),
            material("B268 footing and insulator", (0.24, 0.24, 0.21), 0.79),
            material("B268 conductor", (0.08, 0.077, 0.065), 0.55, 0.25)]
    result = {"context_sha256": hashes, "supports": pole_rows, "crossing_contact_clearance_m": clearance,
              "separate_authored_tiles": 1, "tile_seams": 0, "before_traction_triangles": 0, "profiles": {}}
    layers = {}
    for profile in ("high", "low"):
        high = profile == "high"
        batches = defaultdict(Batch)
        for base, ground, anchor, direction in masts:
            support_geometry(batches[tile_chunk(base, size)], base, ground, anchor, direction, values, high)
        spans = []
        for index, (first, last) in enumerate(pairwise(masts)):
            length, seams, new_stations = wire_span(batches, (first[2], last[2]), values, size, high)
            assert all(seam["gap_m"] == 0 and seam["chunks"][0] != seam["chunks"][1] for seam in seams), seams
            spans.append({"between": [pole_rows[index]["id"], pole_rows[index + 1]["id"]], "plan_length_m": length,
                          "seams": seams, "extra_triangles_for_chunk_cuts": 4 * (6 if high else 3) * new_stations})
        collection = bpy.data.collections.new(f"B268 {profile.upper()}")
        scene.collection.children.link(collection)
        layers[profile] = collection
        chunks = {f"{x}_{y}": {"triangles": batch.object(f"rail_catenary_{profile}_{x}_{y}", collection, mats),
                                  "materials_used": len(set(batch.slots))} for (x, y), batch in sorted(batches.items())}
        result["profiles"][profile] = {"triangles": sum(chunk["triangles"] for chunk in chunks.values()),
                                       "chunks": chunks, "spans": spans, "glb_sha256": export_profile(collection, profile)}
    assert result["profiles"]["low"]["triangles"] < result["profiles"]["high"]["triangles"]
    (OUT / "geometry-audit.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    ids = {"rail_xing_from_sw", "rail_xing_close_ne"}
    cameras = [cam for cam in load(source_dir / "control_cameras_place.authored.json")["cameras"] if cam["id"] in ids]
    assert len(cameras) == len(ids)
    heights = [surface(Vector((-cam["pos_en"][0], -cam["pos_en"][1])), road) for cam in cameras]
    render(scene, output, cameras, heights, layers)
    bpy.data.orphans_purge(do_recursive=True)
    bpy.ops.file.pack_all()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / "dw671-line38.blend"))


if __name__ == "__main__":
    main()
