"""KTL2 building payload from worldgen buildings.geojson (EPSG:2180).

Local draft for the section writer, without directory, CRC or compression.
Little endian, u32 count then records:
  u8 flags (bit 0 i32 instead of u16 for ALL coordinates and heights,
            bit 1 context only), u32 part, five u16-length UTF8 strings
  (id, footprint source, function, height source, LoD2 roof code, empty = missing),
  u8 presence mask followed by present values in bit order from HEIGHTS,
  u16 ring count, then u16 point count and EN pairs per open ring.
Exterior CCW, holes CW. EN in 4 cm from SW, ground in cm above EVRF base,
other heights in cm above building ground. No inferred roof geometry.
"""
from decimal import Decimal, ROUND_HALF_EVEN
from struct import pack

from shapely.geometry import Polygon, box, shape
from shapely.geometry.polygon import orient

# LoD2 zmax-zmin is a ridge height proxy, not a surveyed ridge line.
HEIGHTS = ("ground_z_evrf2007", "height_m", "lod2_eave_rel_m", "height_lod2_2017_m")
LOD_SOURCES = {"gugik_lod1_2024", "gugik_lod2_2017"}


def _units(meters, scale):
    return int((Decimal(str(meters)) * scale).to_integral_value(rounding=ROUND_HALF_EVEN))


def _missing(props, name):
    value = props.get(name)
    return value is None or (name in HEIGHTS and Decimal(str(value)).is_nan())


def _ring(ring, sw):
    points = []
    for e, n, *_ in ring.coords:
        point = (_units(e, 25) - sw[0], _units(n, 25) - sw[1])
        if not points or point != points[-1]:
            points.append(point)
    if points and points[0] == points[-1]:
        points.pop()
    return points


def _quantized_ring(ring):
    points = []
    for e, n, *_ in ring.coords:
        point = (_units(e, 1), _units(n, 1))
        if not points or point != points[-1]:
            points.append(point)
    if points and points[0] == points[-1]:
        points.pop()
    return points


def _repair_snapped(snapped, orig_area, expected_holes):
    """Repair only micro-slivers/spikes introduced by 4 cm grid quantization."""
    fixed = snapped.buffer(0)
    if fixed.is_empty:
        return None
    reason = "buffer0"
    if fixed.geom_type == "MultiPolygon":
        parts = sorted(fixed.geoms, key=lambda g: g.area, reverse=True)
        dropped = sum(p.area for p in parts[1:])
        if orig_area <= 0 or dropped / orig_area >= 0.01:
            return None
        fixed = parts[0]
        reason = "pinched_multipolygon"
    if fixed.geom_type != "Polygon" or len(fixed.interiors) != expected_holes:
        return None
    if orig_area <= 0 or abs(fixed.area - orig_area) / orig_area >= 0.01:
        return None
    fixed = orient(fixed, sign=1)
    rings = [_quantized_ring(r) for r in (fixed.exterior, *fixed.interiors)]
    if any(len(r) < 3 for r in rings):
        return None
    repaired = Polygon(rings[0], rings[1:])
    if (not repaired.is_valid or not repaired.exterior.is_ccw
            or any(r.is_ccw for r in repaired.interiors)
            or len(repaired.interiors) != expected_holes
            or abs(repaired.area - orig_area) / orig_area >= 0.01):
        return None
    return rings, repaired, reason


def _encode(key, props, rings, context, base_cm):
    fields = [key[0], props.get("footprint_source"), props.get("function"),
              props.get("height_source"), props.get("roof_type_lod2")]
    heights = {i: _units(props[name], 100) - (base_cm if i == 0 else 0)
               for i, name in enumerate(HEIGHTS)
               if not _missing(props, name)}
    wide = any(not 0 <= v <= 65535 for v in heights.values()) or any(
        not 0 <= v <= 65535 for ring in rings for point in ring for v in point)
    fmt = "i" if wide else "H"
    data = bytearray(pack("<BI", wide | (context << 1), key[1]))
    for field in fields:
        raw = str(field if field is not None else "").encode("utf8")
        data.extend(pack("<H", len(raw)) + raw)
    data.extend(pack("<B" + fmt * len(heights), sum(1 << i for i in heights), *heights.values()))
    data.extend(pack("<H", len(rings)))
    for ring in rings:
        data.extend(pack("<H", len(ring)))
        for point in ring:
            data.extend(pack("<" + fmt * 2, *point))
    return data, wide


def _record_rejection(rejected, key, owner, reason, before_m2, props):
    if rejected is None:
        raise ValueError(f"{reason} {key}")
    rejected.append(dict(
        id=key[0],
        part=key[1],
        owner=owner,
        reason=reason,
        before_m2=before_m2,
        footprint_source=props.get("footprint_source"),
        height_source=props.get("height_source"),
    ))


def export(features, bbox, base_cm, rejected=None):
    """Return (raw bytes, audit rows). Count only owners in area totals.

    Grid origins must be aligned to 4 cm for identical world samples.
    Ownership uses the original bounding box midpoint. Keep crossing shapes
    whole for context. Repair only <1% spike/sliver artifacts from 4 cm
    quantization; when ``rejected`` is a list, record unrecoverable records
    there instead of raising so one damaged footprint cannot abort a batch.
    """
    west, south, east, north = bbox
    tile = box(*bbox)
    sw = tuple(_units(v, 25) for v in (west, south))
    if (west, south) != tuple(v / 25 for v in sw):
        raise ValueError("SW outside 4 cm grid")
    data = bytearray()
    audit = []
    seen = set()
    for feature in sorted(features, key=lambda f: str(f["id"])):
        props = feature["properties"]
        fid = str(feature["id"])
        geom = shape(feature["geometry"])
        if geom.geom_type not in ("Polygon", "MultiPolygon") or geom.is_empty:
            _record_rejection(rejected, (fid, 0), None, "invalid geometry",
                              float(getattr(geom, "area", 0.0)), props)
            continue
        for part, poly in enumerate(getattr(geom, "geoms", (geom,))):
            key = (fid, part)
            a, b, c, d = poly.bounds
            owner = west <= (a + c) / 2 < east and south <= (b + d) / 2 < north
            if key in seen:
                _record_rejection(rejected, key, owner, "duplicate footprint", poly.area, props)
                continue
            seen.add(key)
            if not poly.is_valid:
                _record_rejection(rejected, key, owner, "invalid footprint", poly.area, props)
                continue
            if not owner and not tile.intersects(poly):
                continue
            poly = orient(poly, sign=1)
            rings = [_ring(r, sw) for r in (poly.exterior, *poly.interiors)]
            if any(len(r) < 3 for r in rings):
                _record_rejection(rejected, key, owner, "collapsed ring", poly.area, props)
                continue
            snapped = Polygon(rings[0], rings[1:])
            repaired_reason = None
            if (not snapped.is_valid or not snapped.exterior.is_ccw
                    or any(r.is_ccw for r in snapped.interiors)):
                repaired = _repair_snapped(snapped, poly.area * 625, len(poly.interiors))
                if repaired is None:
                    _record_rejection(rejected, key, owner, "invalid quantized footprint", poly.area, props)
                    continue
                rings, snapped, repaired_reason = repaired
            record, wide = _encode(key, props, rings, not owner, base_cm)
            data.extend(record)
            row = dict(id=key[0], part=part, owner=owner, wide=wide,
                       holes=len(rings)-1, before_m2=poly.area,
                       after_m2=snapped.area / 625, size=len(record),
                       footprint_source=props.get("footprint_source"),
                       height_source=props.get("height_source"),
                       fallback_height=props.get("height_source") not in LOD_SOURCES,
                       missing=[k for k in (*HEIGHTS, "roof_type_lod2")
                                if _missing(props, k)])
            if repaired_reason is not None:
                row["repaired"] = repaired_reason
            audit.append(row)
    return pack("<I", len(audit)) + data, audit
