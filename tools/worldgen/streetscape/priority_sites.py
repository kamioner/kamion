"""Z1 sections 1.5, 2.2.8 and 3.2.21. Local EN metres, right of inbound traffic."""
import numpy as np
import shapely
from roads import standards as S
from roads.network import RURAL
from . import furniture as FU


class PrioritySites:
    def __init__(self, roads, junctions, islands, points):
        self.roads = roads
        self.patches = shapely.STRtree([
            shapely.make_valid(shapely.Polygon([p for p, tag in j.boundary]))
            for j in junctions if len(j.boundary) >= 3])
        self.islands = shapely.STRtree([i.poly for i in islands])
        self.crossings = shapely.STRtree([
            shapely.Point(q["e"], q["n"]) for q in points if q["kind"] == "highway=crossing"])
        self.dropped = []

    def conflicts(self, p, radius=0):
        return tuple(bool(len(tree.query(p, "dwithin", distance=radius)))
                     for tree in (self.roads, self.patches, self.islands))

    def find(self, pl, c, s, dn, src, advance=False):
        # WORKING_VALUE: 1 m search grid, conservative 25 m cap for both signs.
        # Measure from the end of the approach (or the OSM line on a long chain).
        end = c.length if dn > 0 else 0.
        trim = c.t_b if dn > 0 else c.t_a
        d = dn * (end - s)
        anchor = end if d <= max(trim + 3, 25) else s
        start = s if advance else anchor - dn * max(3., d if anchor == end else 3.,
                                                     trim + 3 if anchor == end else 0.)
        # Mirror markings.py: the stop line moves upstream of P-10.
        crossings = list(c.meta.get("crossings", ()))
        for i in self.crossings.query(shapely.Point(c.line.offset_point(s, 0.)), "dwithin", distance=25):
            sc, lat = c.line.project(self.crossings.geometries[i].coords[0])
            if abs(lat) <= c.hw_at(sc):
                crossings.append(sc)
        for step in range(1 if advance else 26):
            station = start - dn * step
            if c.meta.get("absorbed") or dn * (anchor - station) > 25 and not advance:
                break
            if not c.t_a + 1 <= station <= c.length - c.t_b - 1 or c.bridge[c.idx(station)]:
                continue
            if any(-13 <= dn * (sc - anchor) <= 10 and
                   dn * (sc - station) < S.P10_WIDTH / 2 + S.P14_BEFORE_CROSSING + 1
                   for sc in crossings):
                continue
            side = "R" if dn > 0 else "L"
            kind, _, w, ext = FU.side_surface_offset(c, side, station)
            # Clearance measured to the plate edge, not its centre.
            half = S.SIGN_SIZE["triangle"] / 2
            offset = max(1.0, ext + half + .55) if kind == RURAL else 1.0
            p = c.line.offset_point(station, -dn * (c.hw_at(station) + offset))
            if any(self.conflicts(shapely.Point(p), half + .5)) or pl.near("sign", p, 1.5):
                continue
            return p, -dn * c.line.frame(station)[0], w, station
        self.dropped.append(src)
        return None

    def verify(self, items):
        for it in items:
            if it["p"] in ("plate_A-7", "plate_B-20"):
                assert not any(self.conflicts(shapely.Point(it["e"], it["n"]), S.SIGN_POST_D / 2)), it
