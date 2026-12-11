"""ADR 0240: audit which instanced prop prototypes are too thin for the main-light shadow map of a tier.

Pomiar z danych (bez Unity): dla LOD0 kazdego prototypu z `street_props.glb` rzutuje geometrie na ziemie wzdluz
kierunku slonca, rasteryzuje sylwetke cienia co 1 cm i liczy
  - bbox [m] (to samo, co `Mesh.bounds.size` w Unity - wejscie reguly `ThinShadowCasterPolicy`),
  - srednia szerokosc cienia w = 2 * pole / obwod [m] (pret: srednica; plyta: mniejszy wymiar),
  - udzial pola, ktory przezywa erozje o `normalBias * texel` z kazdej strony (to robi URP ApplyShadowBias na
    krawedzi sylwetki, gdzie N jest prostopadla do L),
  - udzial pola o lokalnej szerokosci >= 2 texele (otwarcie morfologiczne) = "rozdzielane przez mape cieni".
Mediana po azymutach slonca. Wynik: JSON + tabela; test spojnosci z regula C# w `--check`.

uv run --project tools/worldgen python tools/rendering/thin_shadow_audit.py [--glb <path>] [--out <json>]
"""
import argparse, json, math, struct, sys
from pathlib import Path
import numpy as np
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
CELL = 0.01          # m, raster of the silhouette
SUN_ELEV_DEG = 35.0  # WORKING_VALUE: typical preset elevation; lower sun = longer, not thinner, shadows
AZIMUTHS = [0, 45, 90, 135]
SKIP = ("car_", "van_", "tractor_", "trailer_", "container_")   # bodies, never thin; keep the audit fast
UNSIGNED_COMPONENT_TYPES = {5121: "u1", 5123: "<u2", 5125: "<u4"}

# --- mirror of game/Assets/_Project/Rendering/Runtime/ThinShadowCasterPolicy.cs (keep in sync; EditMode
# ThinShadowCasterTests pins the C# side with bounding boxes copied from this audit) ---
THIN_PREFIXES = ("lamp_", "signal_pole", "sign_post", "sign_g3_", "sign_gantry_", "sign_cantilever_", "bollard", "railing_",
                 "fence_", "sliding_gate", "barrier_arm", "barrier_boom", "chain_", "wire_")
THIN_EXACT = ("pylon",)
MAX_ROD_WIDTH_M = 0.20  # WORKING_VALUE, ~2.5 Low texels
# --check: family members that are individually resolvable but follow their family (one lamp row must not mix).
FAMILY_EXCEPTIONS = ("lamp_old_concrete_9m", "lamp_old_concrete_led_9m", "sign_g3_G3518e7fb6")  # led_9m: ADR 0216b (#120), same pole


def is_thin(name, size):
    """size = bbox (x, y, z), y up. Category first, geometry as the fallback for unknown prototypes."""
    if name.startswith("tree_"):
        return False
    if name in THIN_EXACT or any(name.startswith(p) for p in THIN_PREFIXES):
        return True
    return 0.0 < rod_width(size) < MAX_ROD_WIDTH_M


def rod_width(size):
    """Middle bbox dimension: small for rods / posts / chains (two small dimensions), large for plates and boxes."""
    return sorted(size)[1]


def load_glb(path):
    data = Path(path).read_bytes()
    if data[:4] != b"glTF":
        raise ValueError("not a GLB (git lfs pull --include=art-source/world/props/street_props.glb)")
    if len(data) < 12:
        raise ValueError(f"incomplete GLB header: {len(data)} of 12 bytes")
    _, version, size = struct.unpack_from("<4sII", data)
    if version != 2:
        raise ValueError(f"expected GLB version 2, got {version}")
    if size != len(data):
        raise ValueError(f"GLB header declares {size} bytes, file contains {len(data)} bytes")

    def read_chunk(offset):
        if size - offset < 8:
            raise ValueError(f"incomplete chunk header at byte {offset}: {size - offset} of 8 bytes")
        length, kind = struct.unpack_from("<I4s", data, offset)
        start = offset + 8
        end = start + length
        if end > size:
            raise ValueError(f"chunk {kind!r} declares {length} bytes, only {size - start} fit in the GLB")
        if length % 4:
            raise ValueError(f"chunk {kind!r} length {length} is not aligned to 4 bytes")
        return kind, start, end

    kind, start, offset = read_chunk(12)
    if kind != b"JSON":
        raise ValueError(f"expected JSON as the first chunk, got {kind!r}")
    js = json.loads(data[start:offset])
    if not isinstance(js, dict):
        raise ValueError("GLB JSON must be an object")

    bin0 = b""
    json_end = offset
    while offset < size:
        kind, start, end = read_chunk(offset)
        if kind == b"JSON" or (kind == b"BIN\0" and offset != json_end):
            raise ValueError(f"unexpected chunk {kind!r} at byte {offset}")
        if kind == b"BIN\0":
            bin0 = data[start:end]
        offset = end

    buffers = js.get("buffers", [])
    if not isinstance(buffers, list) or (buffers and not isinstance(buffers[0], dict)):
        raise ValueError("invalid GLB buffers array")
    if buffers and "uri" not in buffers[0]:
        # The embedded buffer excludes the chunk's optional alignment padding.
        length = buffers[0].get("byteLength")
        if type(length) is not int or length < 0:
            raise ValueError(f"invalid embedded buffer byteLength: {length!r}")
        if not 0 <= len(bin0) - length <= 3:
            raise ValueError(f"embedded buffer declares {length} bytes, BIN chunk contains {len(bin0)} bytes")
        bin0 = bin0[:length]
    return js, bin0


def accessor_elements(js, bin0, source, dtype, shape, *, packed=False):
    view_index = source.get("bufferView")
    views = js.get("bufferViews", [])
    if type(view_index) is not int or not 0 <= view_index < len(views):
        raise ValueError(f"invalid bufferView index {view_index!r}")
    bv = views[view_index]
    buffer_index = bv.get("buffer")
    buffers = js.get("buffers", [])
    ref = f"bufferView {view_index}, buffer index {buffer_index!r}"
    if type(buffer_index) is not int:
        raise ValueError(f"{ref}: expected an integer")
    if not 0 <= buffer_index < len(buffers):
        raise ValueError(f"{ref}: outside [0, {len(buffers)})")
    if buffer_index != 0 or "uri" in buffers[0] or not bin0:
        raise ValueError(f"{ref}: expected the embedded BIN buffer (index 0 without URI)")

    view_offset = bv.get("byteOffset", 0)
    view_end = view_offset + bv.get("byteLength", len(bin0) - view_offset)
    if not 0 <= view_offset <= view_end <= len(bin0):
        raise ValueError(f"bufferView range [{view_offset}, {view_end}) is outside the {len(bin0)}-byte BIN buffer")
    view = memoryview(bin0)[view_offset:view_end]
    component_size = np.dtype(dtype).itemsize
    item_size = component_size * shape[1]
    stride = item_size if packed else bv.get("byteStride") or item_size
    if stride < item_size:
        raise ValueError("byteStride is smaller than one element")
    # A stride separates element starts. The last element needs only its own bytes.
    return np.ndarray(shape, dtype=dtype, buffer=view, offset=source.get("byteOffset", 0),
                      strides=(stride, component_size))


def accessor(js, bin0, idx):
    a = js["accessors"][idx]
    component_types = {**UNSIGNED_COMPONENT_TYPES, 5120: "i1", 5122: "<i2", 5126: "<f4"}
    comp = component_types[a["componentType"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    count = a["count"]
    shape = (count, n)
    try:
        arr = accessor_elements(js, bin0, a, comp, shape) if "bufferView" in a else np.zeros(shape, dtype=comp)
        if "sparse" in a:
            sparse = a["sparse"]
            sparse_count = sparse["count"]
            if not 0 < sparse_count <= count:
                raise ValueError(f"sparse count {sparse_count} is outside 1..{count}")
            indices = sparse["indices"]
            index_type = UNSIGNED_COMPONENT_TYPES.get(indices["componentType"])
            if index_type is None:
                raise ValueError("sparse indices must use an unsigned integer componentType")
            targets = accessor_elements(js, bin0, indices, index_type, (sparse_count, 1), packed=True)[:, 0]
            if np.any(targets >= count):
                raise ValueError(f"sparse index {int(targets.max())} is outside [0, {count})")
            if np.any(targets[1:] <= targets[:-1]):
                raise ValueError("sparse indices must be strictly increasing")
            values = accessor_elements(js, bin0, sparse["values"], comp, (sparse_count, n), packed=True)
            arr = arr.copy()
            arr[targets] = values
    except ValueError as exc:
        raise ValueError(f"Accessor {idx}: {exc}") from exc

    arr = arr.astype(np.float64 if comp == "<f4" else np.int64)
    if a.get("normalized"):
        arr = arr / {"u1": 255.0, "<u2": 65535.0, "i1": 127.0, "<i2": 32767.0}[comp]
    return arr


def select_prototypes(js, prefix):
    nodes = js.get("nodes", [])
    # GlbReader rejects non-null transforms even on nodes without a mesh.
    for index, node in enumerate(nodes):
        for field in ("translation", "rotation", "scale", "matrix"):
            if node.get(field) is not None:
                name = node.get("name", "")
                raise ValueError(f"node {index} {name!r}: unsupported transform field {field!r}")

    meshes = js.get("meshes", [])
    selected = []
    seen_names = {}
    excluded = 0
    for index, node in enumerate(nodes):
        name = node.get("name", "")
        if "mesh" not in node or "." in name or not name.startswith(prefix):
            continue   # .lod1 / .lod2 / .col / .contact
        if name.startswith(SKIP):
            excluded += 1
            continue
        if name in seen_names:
            raise ValueError(f"duplicate LOD0 node name {name!r}: nodes {seen_names[name]} and {index}")
        seen_names[name] = index
        mesh_index = node["mesh"]
        ref = f"node {name!r}, mesh index {mesh_index!r}"
        if type(mesh_index) is not int:
            raise ValueError(f"{ref}: expected an integer")
        if not isinstance(meshes, list):
            raise ValueError(f"{ref}: expected a meshes array")
        if not 0 <= mesh_index < len(meshes):
            raise ValueError(f"{ref}: outside [0, {len(meshes)})")
        mesh = meshes[mesh_index]
        if not isinstance(mesh, dict) or not isinstance(mesh.get("primitives"), list):
            raise ValueError(f"{ref}: expected a mesh with a primitives array")
        primitives = mesh["primitives"]
        if primitives:
            selected.append((name, primitives))
    return selected, excluded


def referenced_accessor(js, idx, field):
    ref = f"{field}={idx!r}"
    if type(idx) is not int:
        raise ValueError(f"{ref}: expected an integer accessor index")
    accessors = js.get("accessors")
    if not isinstance(accessors, list):
        raise ValueError(f"{ref}: expected an accessors array")
    if not 0 <= idx < len(accessors):
        raise ValueError(f"{ref}: accessor index is outside [0, {len(accessors)})")
    return accessors[idx]


def triangle_indices(js, bin0, idx, position_count):
    a = referenced_accessor(js, idx, "indices")
    component_type = a.get("componentType")
    if a.get("type") != "SCALAR" or a.get("normalized", False) or component_type not in UNSIGNED_COMPONENT_TYPES:
        raise ValueError(f"index accessor {idx}: expected a non-normalized SCALAR with unsigned integer "
                         f"componentType (5121, 5123, 5125); got type={a.get('type')!r}, "
                         f"normalized={a.get('normalized', False)!r}, componentType={component_type!r}")

    indices = accessor(js, bin0, idx)[:, 0]
    # Check the final indices after the decoder has applied sparse replacements.
    if indices.size:
        highest = int(indices.max())
        if highest >= position_count:
            raise ValueError(f"index accessor {idx}: vertex index {highest} is outside [0, {position_count})")
    return indices


def vertex_positions(js, bin0, idx):
    a = referenced_accessor(js, idx, "attributes.POSITION")
    component_type = a.get("componentType")
    if a.get("type") != "VEC3" or type(component_type) is not int or component_type != 5126:
        raise ValueError(f"POSITION accessor {idx}: expected FLOAT/VEC3; got type={a.get('type')!r}, "
                         f"componentType={component_type!r} (KHR_mesh_quantization is unsupported)")
    normalized = a.get("normalized", False)
    if normalized is not False:
        raise ValueError(f"POSITION accessor {idx}: FLOAT requires normalized to be absent or false; "
                         f"got normalized={normalized!r}")
    return accessor(js, bin0, idx)


def triangle_positions(js, bin0, primitives):
    tris = []
    for index, prim in enumerate(primitives):
        try:
            attributes = prim.get("attributes", {})
            if not isinstance(attributes, dict):
                raise ValueError(f"attributes.POSITION=<missing>: expected an attributes object, got {attributes!r}")
            if "POSITION" not in attributes:
                raise ValueError("attributes.POSITION=<missing>: expected an integer accessor index")
            pos = vertex_positions(js, bin0, attributes["POSITION"])
            indices = triangle_indices(js, bin0, prim["indices"], len(pos)) if "indices" in prim else np.arange(len(pos))
            if not len(indices) or len(indices) % 3:
                raise ValueError(f"TRIANGLES requires a nonzero multiple of 3 vertex indices; got {len(indices)}")
            triangles = pos[indices.reshape(-1, 3)]
            if not np.isfinite(triangles).all():
                raise ValueError("POSITION contains non-finite coordinates in referenced vertices")
            tris.append(triangles)
        except ValueError as exc:
            raise ValueError(f"primitive {index}: {exc}") from exc
    return np.concatenate(tris)


def _rasterize_silhouette(tris, az_deg):
    el, az = math.radians(SUN_ELEV_DEG), math.radians(az_deg)
    k = 1.0 / math.tan(el)
    dx = 0.0 if az_deg % 180 == 90 else math.cos(az) * k
    dz = 0.0 if az_deg % 180 == 0 else math.sin(az) * k
    # The projected determinant comes from the triangle normal and projection direction.
    # Test cancellation at float precision independently of the raster's cell cutoff.
    first, second, third = tris.transpose(1, 0, 2)
    normal = np.cross(second - first, third - first)
    terms = normal * (dx, -1.0, dz)
    tolerance = 4 * np.finfo(terms.dtype).eps * np.abs(terms).sum(axis=1)
    has_projection = bool(np.any(np.abs(terms.sum(axis=1)) > tolerance))
    p = np.stack([tris[..., 0] + tris[..., 1] * dx, tris[..., 2] + tris[..., 1] * dz], axis=-1)   # (n, 3, 2)
    lo = p.reshape(-1, 2).min(0) - 4 * CELL
    hi = p.reshape(-1, 2).max(0) + 4 * CELL
    w, h = np.ceil((hi - lo) / CELL).astype(int) + 1
    mask = np.zeros((h, w), dtype=bool)
    q = (p - lo) / CELL
    for a, b, c in q:
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int)
        x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
        l1 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
        l2 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
        inside = (l1 >= -1e-6) & (l2 >= -1e-6) & (l1 + l2 <= 1 + 1e-6)
        mask[y0:y1, x0:x1] |= inside
    return mask, has_projection


def silhouette(tris, az_deg):
    """Ground-plane shadow mask (bool raster, CELL) of triangles (n, 3, 3), y up."""
    mask, _ = _rasterize_silhouette(tris, az_deg)
    return mask


def measure(tris, texel_m, normal_bias):
    out = {"width": [], "survive_bias": [], "resolved": []}
    azimuths = []
    r_bias = normal_bias * texel_m / CELL
    r_open = texel_m / CELL          # opening radius 1 texel = features >= 2 texels wide survive
    for az in AZIMUTHS:
        m, has_projection = _rasterize_silhouette(tris, az)
        area = int(m.sum())
        status = "measured" if area else "raster_empty" if has_projection else "no_projection"
        azimuths.append({"azimuth_deg": az, "status": status, "raster_pixels": area})
        if area == 0:
            continue
        dt = ndimage.distance_transform_edt(m)
        perim = (m & ~ndimage.binary_erosion(m)).sum()
        out["width"].append(2.0 * area * CELL / max(perim, 1))
        out["survive_bias"].append(float((dt > r_bias).sum()) / area)
        eroded = dt > r_open
        resolved = 0.0
        if eroded.any():
            opened = ndimage.distance_transform_edt(~eroded) <= r_open
            resolved = float((opened & m).sum()) / area
        out["resolved"].append(resolved)
    return {**{k: float(np.median(v)) if v else None for k, v in out.items()},
            "median_sample_count": len(out["resolved"]), "azimuths": azimuths}


def join_negative_float_options(argv):
    # argparse may mistake a separate value such as -inf or -1e-3 for a flag.
    args = list(argv)
    for index, option in enumerate(argv[:-1]):
        if option == "--":
            break
        value = argv[index + 1]
        if option in ("--texel", "--normal-bias") and value.startswith("-"):
            try:
                float(value)
            except ValueError:
                continue
            args[index:index + 2] = [f"{option}={value}", None]
    return [arg for arg in args if arg is not None]


def write_report(path, report):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(report, indent=1), encoding="utf-8")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--glb", default=str(ROOT / "art-source/world/props/street_props.glb"))
    ap.add_argument("--out", default=str(ROOT / "artifacts/shadows-0240/thin_shadow_audit.json"))
    ap.add_argument("--texel", type=float, default=0.078, help="Low main-light shadow texel [m] (ESTIMATED, ADR 0240)")
    ap.add_argument("--normal-bias", type=float, default=1.0, help="tier shadowNormalBias [texels]")
    ap.add_argument("--only", default="")
    ap.add_argument("--check", action="store_true",
                    help="exit 1 on disagreements or 2 if measurements are missing or incomplete")
    a = ap.parse_args(join_negative_float_options(sys.argv[1:]))
    if not math.isfinite(a.texel) or a.texel <= 0:
        ap.error("--texel: expected a finite number > 0")
    if not math.isfinite(a.normal_bias) or a.normal_bias < 0:
        ap.error("--normal-bias: expected a finite number >= 0")
    rows = []
    report = {"schema": "kamion/thin-shadow-audit/1", "texel_m": a.texel, "normal_bias": a.normal_bias,
              "sun_elev_deg": SUN_ELEV_DEG, "cell_m": CELL, "prototypes": rows}
    out = Path(a.out)
    try:
        js, bin0 = load_glb(a.glb)
        selected, excluded = select_prototypes(js, a.only)
    except (OSError, ValueError) as exc:
        report.update(measurement_status="no_measurement", glb=a.glb, only=a.only,
                      empty_reason="invalid_glb", error=str(exc))
        write_report(out, report)
        ap.error(f'GLB "{a.glb}": {exc}')
    # Validate the entire selection before decoding or measuring any triangles.
    for name, primitives in selected:
        for index, prim in enumerate(primitives):
            mode = prim.get("mode", 4)
            if mode != 4:
                report.update(measurement_status="no_measurement", glb=a.glb, only=a.only,
                              empty_reason="unsupported_topology",
                              unsupported_primitive={"prototype": name, "index": index, "mode": mode})
                write_report(out, report)
                ap.error(f'GLB "{a.glb}", prototype {name!r}, primitive {index}: '
                         f'unsupported mode {mode!r}; expected 4 (TRIANGLES)')

    # Validate decoded geometry for the entire selection before measuring any prototype.
    geometry = []
    for name, primitives in selected:
        try:
            tris = triangle_positions(js, bin0, primitives)
            first, second, third = tris.astype(np.float64, copy=False).transpose(1, 0, 2)
            # A nonzero cross product means positive 3D area, even below one raster cell.
            if not np.any(np.abs(np.cross(second - first, third - first)) > 0):
                raise ValueError("no triangles with positive 3D area")
            geometry.append((name, tris))
        except ValueError as exc:
            error = f'GLB "{a.glb}", prototype {name!r}, {exc}'
            report.update(measurement_status="no_measurement", glb=a.glb, only=a.only,
                          empty_reason="invalid_geometry", error=error)
            write_report(out, report)
            ap.error(error)

    missing_thin = []
    unexpected_thin = []
    coverage_errors = []
    for name, tris in geometry:
        size = (tris.reshape(-1, 3).max(0) - tris.reshape(-1, 3).min(0)).tolist()
        m = measure(tris, a.texel, a.normal_bias)
        thin = bool(is_thin(name, size))
        samples = m["median_sample_count"]
        missing = [az for az in m["azimuths"] if az["status"] != "measured"]
        raster_missing = [az for az in missing if az["status"] == "raster_empty"]
        status = "measured"
        if not samples:
            status = "no_measurement"
        elif raster_missing:
            status = "incomplete"
        if a.check and status == "measured":
            # Unresolvable shadows must be thin. Clearly resolvable, wide shadows must cast.
            if m["resolved"] < 0.70 and not thin:
                missing_thin.append(name)
            if m["resolved"] >= 0.90 and m["width"] >= 0.20 and thin and name not in FAMILY_EXCEPTIONS:
                unexpected_thin.append(name)
        r = {"name": name, "tris": int(len(tris)), "bbox_m": [round(s, 3) for s in size],
             "rod_width_m": round(rod_width(size), 3), "thin": thin, "measurement_status": status,
             "median_sample_count": samples, "azimuths": m["azimuths"]}
        for field, metric in (("shadow_width_m", "width"), ("survive_bias", "survive_bias"), ("resolved", "resolved")):
            r[field] = round(m[metric], 3) if samples else None
        rows.append(r)
        summary = (f"w {r['shadow_width_m']:5.3f} bias {r['survive_bias']:4.2f} res {r['resolved']:4.2f}"
                   if samples else "w n/a bias n/a res n/a")
        coverage = f"{samples}/{len(m['azimuths'])} rasterized ({status})"
        if missing:
            coverage += ": " + ", ".join(f"{az['azimuth_deg']} deg {az['status']}" for az in missing)
        if not samples or (a.check and raster_missing):
            coverage_errors.append(f'GLB "{a.glb}", prototype {name!r}: {coverage}')
        print(f"{r['name']:28s} tris {r['tris']:5d} bbox {r['bbox_m'][0]:6.2f} {r['bbox_m'][1]:6.2f} {r['bbox_m'][2]:6.2f} rod {r['rod_width_m']:5.2f} "
              f"{summary} {'THIN ' if thin else ''}{coverage}", flush=True)
    if not any(r["median_sample_count"] for r in rows):
        report["measurement_status"] = "no_measurement"
    elif all(r["measurement_status"] == "measured" for r in rows):
        report["measurement_status"] = "measured"
    else:
        report["measurement_status"] = "incomplete"
    if rows and report["measurement_status"] != "measured":
        report.update(glb=a.glb, only=a.only)
    if not rows:
        report["glb"] = a.glb
        report["only"] = a.only
        report["empty_reason"] = "excluded_by_scope" if excluded else "no_matching_prototypes"
        report["excluded_prototypes"] = excluded
    write_report(out, report)

    if coverage_errors:
        ap.error("\n".join(coverage_errors))
    if a.check:
        if not rows:
            reason = (f"all {excluded} matching LOD0 prototypes excluded by audit scope"
                      if excluded else "no matching LOD0 prototypes")
            prefix = repr(a.only) if a.only else "<none>"
            ap.error(f'no prototypes measured in GLB "{a.glb}" (prefix {prefix}): {reason}')
        bad = missing_thin + unexpected_thin
        n_thin = sum(r["thin"] for r in rows)
        print(f"CHECK: {len(rows)} prototypes, {n_thin} thin, {len(bad)} disagreements {bad}")
        return 1 if bad else 0
    return 0


if __name__ == "__main__":
    sys.exit(main())
