"""KTL2 coverage v1, raw LE payload for the section writer (ADR 0546).

u32 polygon count, then (u64 source, u8 material, u8 priority, u16 variant,
u32 ring count). Each ring: u32 point count and u16 E,N pairs at 4 cm from
SW, implicit closure, exterior first (clockwise), holes counterclockwise.
Record order gives part indices within source. Edges are shared for drawing;
point ownership is [west,east) x [south,north). Supply both sides' context.
"""
from dataclasses import dataclass
from enum import IntEnum
from struct import Struct

import numpy as np
import shapely as sg


class Material(IntEnum):
    GROUND = 0
    FIELD = 1
    FOREST = 2
    PARCEL = 3
    SHOULDER = 4
    WATER = 5


@dataclass(frozen=True)
class Mask:
    source: int  # stable nonzero ID, 0 reserved for uncovered ground
    material: Material
    geometry: sg.Geometry  # EPSG:2180 metres
    variant: int = 0
    priority: int | None = None  # WORKING_VALUE default follows material order


_COUNT = Struct("<I")
_RECORD = Struct("<QBBHI")
_POINT = Struct("<HH")


def _polygons(geometry):
    if geometry.is_empty:
        return
    if isinstance(geometry, sg.Polygon):
        yield geometry
    elif hasattr(geometry, "geoms"):
        for part in geometry.geoms:
            yield from _polygons(part)


def _snap(geometry):
    # Round ties to even before GEOS repairs collapsed edges on the lattice.
    rounded = sg.transform(geometry, np.rint)
    return sg.set_precision(sg.make_valid(rounded), 1)


def pack_parcels(bbox, masks):
    """Return (payload, directory count). Larger priority wins, then lower ID.

    Node all boundaries together before assigning faces. Independent differences
    can round one crossing twice, leaving slivers and T-junctions.
    """
    bounds = np.asarray(bbox, dtype=float) * 25
    if bounds.shape != (4,) or not np.allclose(bounds, np.rint(bounds), rtol=0, atol=1e-8):
        raise ValueError("bbox must align to the 4 cm grid")
    west, south, east, north = map(round, bounds)
    width, height = east - west, north - south
    if not (0 < width <= 65535 and 0 < height <= 65535):
        raise ValueError("tile outside u16 range")
    tile = sg.set_precision(sg.box(0, 0, width, height), 1)
    origin = np.array([west, south])
    clip = sg.box(*tile.bounds)
    border = set(clip.exterior.coords)
    inputs = []
    for mask in masks:
        material = Material(mask.material)
        priority = int(material) if mask.priority is None else mask.priority
        if not (0 < mask.source < 2**64 and 0 <= priority <= 255 and 0 <= mask.variant <= 65535):
            raise ValueError("invalid mask metadata")
        key = (mask.source, int(material), priority, mask.variant)
        local = sg.transform(mask.geometry, lambda xy: xy * 25 - origin)
        # Clip in floating point before rounding shared boundary intersections.
        valid = sg.make_valid(local)
        # Include endpoints contributed only by the neighbour (zero area here).
        for x, y in sg.get_coordinates(valid.intersection(clip.boundary)):
            border.add((round(x), round(y)))
        for poly in _polygons(valid.intersection(clip)):
            for part in _polygons(_snap(poly)):
                inputs.append((key, part.normalize()))

    inputs.sort(key=lambda item: (item[0], item[1].wkb))
    polygons = [part for _, part in inputs]
    tree = sg.STRtree(polygons)
    def perimeter(point):
        x, y = point
        if y == 0:
            return x
        if x == width:
            return width + y
        if y == height:
            return 2 * width + height - x
        return 2 * (width + height) - y

    boundary = sg.LinearRing(sorted(border, key=perimeter))
    lines = sg.union_all([boundary, *(p.boundary for p in polygons)], grid_size=1)
    faces = sg.polygonize(sg.get_parts(lines))
    records = []
    for face in faces.geoms:
        hits = tree.query(face.representative_point(), predicate="within")
        key = min((inputs[i][0] for i in hits), default=(0, 0, 0, 0),
                  key=lambda k: (-k[2], k))
        records.append((key, face.normalize()))
    if sum(face.area for _, face in records) != tile.area:
        raise ValueError("incomplete coverage after planar subdivision")

    data = bytearray(_COUNT.pack(len(records)))
    for key, face in sorted(records, key=lambda item: (item[0], item[1].wkb)):
        data.extend(_RECORD.pack(*key, 1 + len(face.interiors)))
        for ring in (face.exterior, *face.interiors):
            data.extend(_COUNT.pack(len(ring.coords) - 1))
            for x, y in ring.coords[:-1]:
                data.extend(_POINT.pack(int(x), int(y)))
    return bytes(data), len(records)
