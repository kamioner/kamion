"""Z1 sections 1.5, 2.2.8 and 3.2.21. Local EN metres, right of inbound traffic."""
import numpy as np
import shapely
from roads import standards as S
from roads.network import RURAL
from . import furniture as FU


class PrioritySites:
    def __init__(self, roads, junctions, islands, points, overrides=()):
        self.roads = roads
        self.patches = shapely.STRtree([
            shapely.make_valid(shapely.Polygon([p for p, tag in j.boundary]))
            for j in junctions if len(j.boundary) >= 3])
        self.islands = shapely.STRtree([i.poly for i in islands])
        self.crossings = shapely.STRtree([
            shapely.Point(q["e"], q["n"]) for q in points if q["kind"] == "highway=crossing"])
        self.authored_overrides = [o for o in overrides if o.get("kind") == "priority_site"]
        self.dropped = []
        self.custom = {f"override:{o['id']}" for o in overrides if o.get("kind") == "gate3_sign"
                       and any(part.get("face") in ("A-7", "B-20") for part in o.get("parts", []))}

    def conflicts(self, p, radius=0):
        return tuple(bool(len(tree.query(p, "dwithin", distance=radius)))
                     for tree in (self.roads, self.patches, self.islands))

    def find(self, pl, c, s, dn, src, advance=False):
        # WORKING_VALUE: 1 m search grid, conservative 25 m cap for both signs.
        # Measure from the end of the approach (or the OSM line on a long chain).
        end = c.length if dn > 0 else 0.
        trim = c.t_b if dn > 0 else c.t_a
        d = dn * (end - s)
        at_end = not advance and d <= max(trim + 3, 25)
        anchor = end if at_end else s
        # The OSM node is the yield/stop position. A rule site already includes 3 m.
        setback = 3. if src.startswith("osm:") else 0.
        start = s - dn * setback
        if at_end:
            start = end - dn * max(d + setback, trim + 3.)
        approach = end - dn * trim if at_end else anchor
        # Mirror markings.py: the stop line moves upstream of P-10.
        crossings = list(c.meta.get("crossings", ()))
        for i in self.crossings.query(shapely.Point(c.line.offset_point(s, 0.)), "dwithin", distance=25):
            sc, lat = c.line.project(self.crossings.geometries[i].coords[0])
            if abs(lat) <= c.hw_at(sc):
                crossings.append(sc)
        for step in range(1 if advance else 26):
            station = start - dn * step
            if c.meta.get("absorbed") or (not advance and dn * (anchor - station) > 25):
                break
            if not c.t_a + 1 <= station <= c.length - c.t_b - 1 or c.bridge[c.idx(station)]:
                continue
            if any(-10 <= dn * (sc - approach) <= 10 and
                   dn * (sc - station) < S.P10_WIDTH / 2 + S.P14_BEFORE_CROSSING + 1
                   for sc in crossings):
                continue
            side = "R" if dn > 0 else "L"
            kind, _, w, ext = FU.side_surface_offset(c, side, station)
            # Clearance measured to the plate edge, not its centre.
            half = S.SIGN_SIZE["triangle"] / 2
            offset = max(1.0, ext + half + .55) if kind == RURAL else 1.0
            p = c.line.offset_point(station, -dn * (c.hw_at(station) + offset))
            # WORKING_VALUE: limit an ortho correction to this arm, even on a multi-entry roundabout.
            for o in self.authored_overrides:
                if o.get("source", src) == src and np.linalg.norm(p - o["near_en"]) <= 5:
                    if o.get("exclude"):
                        self.dropped.append(src)
                        return None
                    p = c.line.offset_point(station, -dn * (c.hw_at(station) + o["extra_m"] + offset))
            if any(self.conflicts(shapely.Point(p), half + .5)) or pl.near("sign", p, 1.5):
                continue
            if kind != RURAL and not len(self.roads.query(shapely.Point(p), "dwithin", distance=2 + half)):
                continue
            return p, -dn * c.line.frame(station)[0], w, station
        self.dropped.append(src)
        return None

    def authored_clear(self, net, p, travel):
        if any(self.conflicts(shapely.Point(p), .5 + S.SIGN_SIZE["triangle"] / 2)):
            return False
        for c in net.chains:
            s, lat = c.line.project(p)
            if c.meta.get("absorbed") or not c.t_a < s < c.length - c.t_b:
                continue
            along = np.dot(c.line.frame(s)[0], travel)
            if abs(along) < .7 or lat * along >= 0 or c.dirn[c.idx(s)] * along < 0:
                continue
            if .5 <= abs(lat) - c.hw_at(s) <= 2 + S.SIGN_SIZE["triangle"] / 2:
                return True
        return False

    def verify(self, items):
        posts = {(it["src"], it["e"], it["n"]) for it in items if it["p"] == "sign_post"}
        for it in items:
            if it.get("src") in self.custom:
                assert not any(self.conflicts(shapely.Point(it["e"], it["n"]), S.SIGN_POST_D / 2)), it
            if it["p"] in ("plate_A-7", "plate_B-20"):
                assert (it["src"], it["e"], it["n"]) in posts, it
                assert not any(self.conflicts(shapely.Point(it["e"], it["n"]), S.SIGN_POST_D / 2)), it
