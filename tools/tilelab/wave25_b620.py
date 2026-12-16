"""B-620. Offline fence comparison in one local (E, N) frame, metres."""

from dataclasses import dataclass

import shapely as sg

Point = tuple[float, float]
Segment = tuple[Point, Point]


@dataclass(frozen=True, order=True)
class Intrusion:
    parcel_id: int
    segment: Segment
    start: Point
    end: Point
    length_m: float


@dataclass(frozen=True)
class Comparison:
    before: tuple[Intrusion, ...]
    after: tuple[Intrusion, ...]
    new: tuple[Intrusion, ...]
    touches_before: sg.Geometry
    touches_after: sg.Geometry


def _hit(parcel_id, edge, line):
    start, end = sorted((line.coords[0], line.coords[-1]))
    return Intrusion(parcel_id, edge, start, end, line.length)


def _lines(geometry):
    if geometry.is_empty:
        return
    if isinstance(geometry, sg.LineString):
        yield geometry
    elif hasattr(geometry, "geoms"):
        for part in geometry.geoms:
            yield from _lines(part)


def compare_fences(parcel_id: int, before: sg.Polygon, after: sg.Polygon,
                   gate: sg.Polygon | sg.LineString, corridor: sg.Polygon) -> Comparison:
    """Gate is a cutout area or a coincident span. All parcel rings carry fences.

    New means no coincident old fence, with exact overlay and no safety buffer.
    Touches include isolated contacts and boundary runs, excluding entry/exit
    points of interior spans. Segment endpoints identify edges in either winding.
    """
    for shape in (before, after, corridor, gate):
        if shape.is_empty or not shape.is_valid or shape.has_z:
            raise ValueError("Expected valid nonempty planar geometry")

    def measure(parcel, previous=None):
        hits, added, contacts = [], [], []
        for ring in (parcel.exterior, *parcel.interiors):
            for a, b in zip(ring.coords, ring.coords[1:]):
                if a == b:
                    continue
                edge = tuple(sorted((a, b)))
                fence = sg.LineString(edge).difference(gate)
                clipped = fence.intersection(corridor)
                inside = clipped.difference(corridor.boundary)
                contacts.append(clipped.difference(inside))
                for span in _lines(inside):
                    hits.append(_hit(parcel_id, edge, span))
                    if previous is not None:
                        for part in _lines(span.difference(previous)):
                            added.append(_hit(parcel_id, edge, part))
        return tuple(sorted(hits)), tuple(sorted(added)), sg.union_all(contacts).normalize()

    old, _, old_contacts = measure(before)
    current, new, contacts = measure(after, before.boundary.difference(gate))
    return Comparison(old, current, new, old_contacts, contacts)
