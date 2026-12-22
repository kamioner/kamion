"""Fast offline check for asphalt gaps and height steps in built collision GLBs along GPS routes.

Why this exists (task helium-dziury-kolizji-s25):
`tests/gis/route_corridor.py` treats `collision_asphalt`, `collision_curb`, `collision_paving`, `collision_grass`
and `terrain_lod2` equally as drivable surfaces. When `collision_asphalt` is missing on a road (e.g. link w646816248
in `dw669-wiadukt`, where merging three junctions removed 4.5-21+ m of asphalt collision), the ray falls back to
terrain 0.42-0.67 m below the road crown and the truck stops on the terrain/kerb lip.

This module samples every polyline every `STEP_M = 1.0` m along:
  * the GPS centreline (`lat = 0.0`),
  * the wheel tracks of a 2.55 m truck (`lat = -1.0, +1.0`),
  * optionally the kinematic tractrix wheel tracks of tractor + 13.6 m semitrailer (`roads.swept_path.Combination`).

At each sample it queries `road_collision` (`collision_asphalt`, `collision_curb`, `collision_paving`,
`collision_grass`) and `terrain_lod2` in `Data/raw/derived/<tile>/world/chunk_*_*.low.glb`, keeping vertical
continuity from the previous station so viaduct decks over ground roads do not mask holes below (and vice versa).

It reports:
  * contiguous runs without `collision_asphalt` (separating `paving` yards/aprons from `terrain`/`curb`/`grass`/`none`),
  * detrended 1 m height steps (`|dz - trend| > STEP_WARN_M`, severe `>= STEP_SEVERE_M`),
  * entry drops / exit rises at each gap,
  * stop-risk verdict (`TAK` / `RYZYKO` / `NIE (plac/kostka)` / `NIE`).

No Unity, read-only over built world data.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import numpy as np
import shapely

THIS_DIR = Path(__file__).resolve().parent
REPO = THIS_DIR.parents[1]
if str(THIS_DIR) not in sys.path:
    sys.path.insert(0, str(THIS_DIR))

import route_corridor as RC  # noqa: E402

STEP_M = 1.0
WHEEL_LAT = (-1.0, 0.0, 1.0)
STEP_WARN_M = 0.08
STEP_SEVERE_M = 0.15
CONT_DOWN_M = 3.0
CONT_UP_M = 2.5
CHUNK_SIZE_M = 256.0
DRIVABLE_MATS = ("collision_asphalt", "collision_curb", "collision_paving", "collision_grass")
MAT_SHORT = {
    "collision_asphalt": "asphalt",
    "collision_curb": "curb",
    "collision_paving": "paving",
    "collision_grass": "grass",
    "terrain": "terrain",
}
MAT_ORDER = ("asphalt", "paving", "curb", "grass", "terrain")


class SurfaceIndex:
    """Vectorized C-backed STRtree index for batch vertical ray queries over ENU triangles."""

    def __init__(self, tris: np.ndarray):
        self.tris = np.asarray(tris, dtype=np.float64)
        if not len(self.tris):
            self.tree = None
            return
        a = self.tris[:, 0]
        b = self.tris[:, 1]
        c = self.tris[:, 2]
        v0 = b[:, :2] - a[:, :2]
        v1 = c[:, :2] - a[:, :2]
        den = v0[:, 0] * v1[:, 1] - v1[:, 0] * v0[:, 1]
        keep = np.abs(den) > 1e-12
        self.tris = self.tris[keep]
        if not len(self.tris):
            self.tree = None
            return
        self.a = self.tris[:, 0]
        self.v0 = v0[keep]
        self.v1 = v1[keep]
        self.den = den[keep]
        self.dz1 = self.tris[:, 1, 2] - self.a[:, 2]
        self.dz2 = self.tris[:, 2, 2] - self.a[:, 2]
        ring = np.empty((len(self.tris), 4, 2), dtype=np.float64)
        ring[:, :3, :] = self.tris[:, :, :2]
        ring[:, 3, :] = self.tris[:, 0, :2]
        self.tree = shapely.STRtree(shapely.polygons(ring))

    def query_batch(self, xy: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
        """Return (point_indices, hit_z) for all point/triangle intersections (xy is (N, 2))."""
        if self.tree is None or not len(xy):
            return _EMPTY_I, _EMPTY
        pts = shapely.points(xy)
        pi, ti = self.tree.query(pts, predicate="intersects")
        if not len(pi):
            return _EMPTY_I, _EMPTY
        px = xy[pi, 0] - self.a[ti, 0]
        py = xy[pi, 1] - self.a[ti, 1]
        v0 = self.v0[ti]
        v1 = self.v1[ti]
        den = self.den[ti]
        u = (px * v1[:, 1] - v1[:, 0] * py) / den
        v = (v0[:, 0] * py - px * v0[:, 1]) / den
        z = self.a[ti, 2] + u * self.dz1[ti] + v * self.dz2[ti]
        return pi, z


_EMPTY = np.zeros(0, dtype=np.float64)
_EMPTY_I = np.zeros(0, dtype=np.int64)


class TileCollision:
    """Fast reader for one tile's built `world/chunk_*_*.low.glb` collision meshes."""

    def __init__(self, tile: str, repo: Path = REPO):
        self.tile = tile
        self.world_dir = repo / "Data" / "raw" / "derived" / tile / "world"
        if not self.world_dir.is_dir():
            raise FileNotFoundError(f"world dir missing: {self.world_dir}")
        self.chunk_files = sorted(self.world_dir.glob("chunk_*_*.low.glb"))
        self._chunk_bounds: list[tuple[Path, float, float, float, float]] = []
        self._loaded_raw: dict[Path, dict[str, np.ndarray]] = {}
        self.tile_bbox: tuple[float, float, float, float] | None = None
        min_e = min_n = float("inf")
        max_e = max_n = float("-inf")
        for f in self.chunk_files:
            bb = _chunk_bbox_en(f)
            if bb is None:
                continue
            self._chunk_bounds.append((f, bb[0], bb[1], bb[2], bb[3]))
            min_e = min(min_e, bb[0])
            min_n = min(min_n, bb[1])
            max_e = max(max_e, bb[2])
            max_n = max(max_n, bb[3])
        if min_e < float("inf"):
            self.tile_bbox = (min_e, min_n, max_e, max_n)

    def _get_chunk_raw(self, f: Path) -> dict[str, np.ndarray]:
        raw = self._loaded_raw.get(f)
        if raw is not None:
            return raw
        doc, data, binoff = RC.read_glb(f)
        by_mat: dict[str, list[np.ndarray]] = {}
        for m, t in RC.node_triangles(doc, data, binoff, "road_collision").items():
            if m in DRIVABLE_MATS:
                by_mat.setdefault(MAT_SHORT[m], []).append(t)
        ter_list = list(RC.node_triangles(doc, data, binoff, "terrain_lod2").values())
        if ter_list:
            by_mat.setdefault("terrain", []).extend(ter_list)
        raw = {m: np.concatenate(v) for m, v in by_mat.items() if v}
        self._loaded_raw[f] = raw
        return raw

    def query_points_by_mat(self, xy: np.ndarray, pad: float = 1.0) -> list[dict[str, list[float]]]:
        """For each point i in xy (N, 2), return {mat_short: [hit z values]} using vectorized C-backed STRtree."""
        n = len(xy)
        out: list[dict[str, list[float]]] = [{} for _ in range(n)]
        if n == 0:
            return out
        xy = np.asarray(xy, dtype=np.float64)
        px0, py0 = float(xy[:, 0].min()) - pad, float(xy[:, 1].min()) - pad
        px1, py1 = float(xy[:, 0].max()) + pad, float(xy[:, 1].max()) + pad
        for f, x0, y0, x1, y1 in self._chunk_bounds:
            if x1 < px0 or x0 > px1 or y1 < py0 or y0 > py1:
                continue
            # Only load chunks that actually contain at least one sample point
            inside = (xy[:, 0] >= x0 - pad) & (xy[:, 0] <= x1 + pad) & (xy[:, 1] >= y0 - pad) & (xy[:, 1] <= y1 + pad)
            if not np.any(inside):
                continue
            p_idx = np.nonzero(inside)[0]
            sub_xy = xy[p_idx]
            spx0, spy0 = float(sub_xy[:, 0].min()) - pad, float(sub_xy[:, 1].min()) - pad
            spx1, spy1 = float(sub_xy[:, 0].max()) + pad, float(sub_xy[:, 1].max()) + pad
            raw = self._get_chunk_raw(f)
            for m, tris in raw.items():
                lo = tris[:, :, :2].min(1)
                hi = tris[:, :, :2].max(1)
                sel = (hi[:, 0] >= spx0) & (lo[:, 0] <= spx1) & (hi[:, 1] >= spy0) & (lo[:, 1] <= spy1)
                if not np.any(sel):
                    continue
                idx = SurfaceIndex(tris[sel])
                local_pi, zs = idx.query_batch(sub_xy)
                for lp, z in zip(local_pi.tolist(), zs.tolist()):
                    out[int(p_idx[lp])].setdefault(m, []).append(z)
        return out

    def dist_to_tile_border(self, x: float, y: float) -> float:
        if self.tile_bbox is None:
            return float("inf")
        x0, y0, x1, y1 = self.tile_bbox
        return min(x - x0, x1 - x, y - y0, y1 - y)


def _chunk_bbox_en(path: Path) -> tuple[float, float, float, float] | None:
    """Fast header-only read of chunk EN bbox from glTF terrain_lod2/road_collision accessor min/max."""
    import struct
    with path.open("rb") as fp:
        hdr = fp.read(20)
        if len(hdr) < 20:
            return None
        jlen, = struct.unpack("<I", hdr[12:16])
        doc = json.loads(fp.read(jlen))
    x0 = y0 = float("inf")
    x1 = y1 = float("-inf")
    for node in doc.get("nodes", ()):
        if node.get("name") not in ("road_collision", "terrain_lod2"):
            continue
        mesh = doc["meshes"][node["mesh"]]
        for prim in mesh.get("primitives", ()):
            ai = prim.get("attributes", {}).get("POSITION")
            if ai is None:
                continue
            acc = doc["accessors"][ai]
            mn = acc.get("min")
            mx = acc.get("max")
            if not mn or not mx:
                continue
            # glTF (-E, U, N) -> ENU (E=-x, N=z)
            e0, e1 = -mx[0], -mn[0]
            n0, n1 = mn[2], mx[2]
            x0 = min(x0, e0)
            x1 = max(x1, e1)
            y0 = min(y0, n0)
            y1 = max(y1, n1)
    if x0 == float("inf"):
        return None
    return (x0, y0, x1, y1)


def densify_polyline(points: np.ndarray, step: float = STEP_M) -> tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    """Return (ss, Q, T, Nl) sampled at `step` m including the exact end point."""
    P = np.asarray(points, dtype=np.float64)
    if len(P) < 2:
        return np.zeros(0), np.zeros((0, 2)), np.zeros((0, 2)), np.zeros((0, 2))
    d = np.hypot(*np.diff(P, axis=0).T)
    keep = np.concatenate([[True], d > 1e-6])
    P = P[keep]
    if len(P) < 2:
        return np.zeros(0), np.zeros((0, 2)), np.zeros((0, 2)), np.zeros((0, 2))
    s = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))])
    total = float(s[-1])
    ss = np.arange(0.0, total, step)
    if len(ss) == 0 or total - ss[-1] > 1e-3:
        ss = np.append(ss, total)
    Q = np.column_stack([np.interp(ss, s, P[:, 0]), np.interp(ss, s, P[:, 1])])
    if len(Q) >= 2:
        T = np.gradient(Q, axis=0)
    else:
        T = np.array([[1.0, 0.0]])
    T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
    Nl = np.column_stack([-T[:, 1], T[:, 0]])
    return ss, Q, T, Nl


def _pick_z(zs: np.ndarray, prev: float | None, down: float = CONT_DOWN_M, up: float = CONT_UP_M) -> float | None:
    if not len(zs):
        return None
    if prev is None:
        return float(zs.max())
    near = zs[(zs >= prev - down) & (zs <= prev + up)]
    if not len(near):
        return None
    return float(near.max())


def sample_track(
    tc: TileCollision,
    xy: np.ndarray,
    z_seed: float | None = None,
    hits_list: list[dict[str, list[float]]] | None = None,
) -> dict:
    """Sample collision surfaces along an arbitrary sequence of (x, y) points (e.g. a wheel track)."""
    n = len(xy)
    has_asphalt = np.zeros(n, dtype=bool)
    has_paving = np.zeros(n, dtype=bool)
    has_curb = np.zeros(n, dtype=bool)
    has_grass = np.zeros(n, dtype=bool)
    has_terrain = np.zeros(n, dtype=bool)
    z_eff = np.full(n, np.nan, dtype=np.float64)
    z_asp = np.full(n, np.nan, dtype=np.float64)
    z_ter = np.full(n, np.nan, dtype=np.float64)
    top_mat = ["none"] * n

    if hits_list is None:
        hits_list = tc.query_points_by_mat(xy)

    prev_eff: float | None = z_seed
    if prev_eff is None and n >= 2:
        # Avoid seeding prev_eff on an overhead viaduct deck/sidewalk when the polyline starts underneath it:
        # if station 0 has hits spanning > 3 m vertically, anchor to the first unambiguous single-level asphalt hit.
        z0_all = [z for zs in hits_list[0].values() for z in zs]
        if z0_all and max(z0_all) - min(z0_all) > 3.0:
            for j in range(min(n, len(hits_list))):
                azs = hits_list[j].get("asphalt")
                all_j = [z for zs in hits_list[j].values() for z in zs]
                if azs and max(all_j) - min(all_j) < 2.5:
                    prev_eff = min(z0_all, key=lambda z: abs(z - max(azs)))
                    break
    for i in range(n):
        hits = hits_list[i]
        if not hits:
            continue
        # Filter every material against prev_eff to isolate viaduct decks from ground roads.
        cand_eff: list[tuple[float, str]] = []
        for m in MAT_ORDER:
            zs_list = hits.get(m)
            if not zs_list:
                continue
            z = _pick_z(np.asarray(zs_list, dtype=np.float64), prev_eff)
            if z is None:
                continue
            if m == "asphalt":
                has_asphalt[i] = True
                z_asp[i] = z
            elif m == "paving":
                has_paving[i] = True
            elif m == "curb":
                has_curb[i] = True
            elif m == "grass":
                has_grass[i] = True
            elif m == "terrain":
                has_terrain[i] = True
                z_ter[i] = z
            cand_eff.append((z, m))
        if not cand_eff:
            all_hits = [(float(z), m) for m, zs_list in hits.items() for z in zs_list]
            if prev_eff is None:
                z, m = max(all_hits, key=lambda t: t[0])
            else:
                z, m = min(all_hits, key=lambda t: abs(t[0] - prev_eff))
            z_eff[i] = z
            top_mat[i] = m
            if prev_eff is None or abs(z - prev_eff) <= 1.5:
                prev_eff = z
            continue
        z_max = max(z for z, _ in cand_eff)
        best_m = next(m for m in MAT_ORDER if any(mm == m and z >= z_max - 0.005 for z, mm in cand_eff))
        z_eff[i] = z_max
        top_mat[i] = best_m
        prev_eff = z_max

    return {
        "has_asphalt": has_asphalt,
        "has_paving": has_paving,
        "has_curb": has_curb,
        "has_grass": has_grass,
        "has_terrain": has_terrain,
        "z_eff": z_eff,
        "z_asp": z_asp,
        "z_ter": z_ter,
        "top_mat": top_mat,
    }


def detrended_steps(ss: np.ndarray, z: np.ndarray, warn_m: float = STEP_WARN_M) -> list[dict]:
    """Per-sample vertical jumps relative to local median grade (in metres per step)."""
    if len(z) < 2:
        return []
    ds = np.maximum(np.diff(ss), 1e-6)
    dz = np.diff(z)
    slope = dz / ds
    out = []
    for i in range(len(dz)):
        if np.isnan(dz[i]):
            continue
        win = np.concatenate([slope[max(0, i - 4):i], slope[i + 1:i + 5]])
        win = win[~np.isnan(win)]
        trend = float(np.median(win)) if len(win) else 0.0
        jump = float(dz[i] - trend * ds[i])
        if abs(jump) >= warn_m:
            out.append({
                "i": int(i),
                "s": round(float(ss[i]), 2),
                "s_next": round(float(ss[i + 1]), 2),
                "dz": round(float(dz[i]), 3),
                "jump": round(jump, 3),
            })
    return out


def _track_gaps(ss: np.ndarray, Q: np.ndarray, prof: dict, lat_label: str, step_warn_m: float) -> list[dict]:
    has_a = prof["has_asphalt"]
    z_eff = prof["z_eff"]
    z_asp = prof["z_asp"]
    top_mat = prof["top_mat"]
    n = len(ss)
    if n == 0:
        return []
    st_list = detrended_steps(ss, z_eff, warn_m=0.0)
    jump_by_i = {st["i"]: st["jump"] for st in st_list}
    dz_by_i = {st["i"]: st["dz"] for st in st_list}

    gaps = []
    i = 0
    while i < n:
        if has_a[i]:
            i += 1
            continue
        j = i
        while j + 1 < n and not has_a[j + 1]:
            j += 1
        s0, s1 = float(ss[i]), float(ss[j])
        # Span length: from sample i to j, plus step allowance so a single missing 1 m sample is ~1.0 m.
        half_lo = (ss[i] - ss[i - 1]) * 0.5 if i > 0 else 0.0
        half_hi = (ss[j + 1] - ss[j]) * 0.5 if j + 1 < n else 0.0
        length_m = (s1 - s0) + half_lo + half_hi
        if i == j and length_m < 0.01:
            length_m = 0.0
        surfs = sorted(set(top_mat[i:j + 1]))
        entry_drop = float(z_eff[i] - z_eff[i - 1]) if i > 0 and not np.isnan(z_eff[i]) and not np.isnan(z_eff[i - 1]) else None
        exit_rise = float(z_eff[j + 1] - z_eff[j]) if j + 1 < n and not np.isnan(z_eff[j]) and not np.isnan(z_eff[j + 1]) else None
        # Worst detrended step across [i-1 .. j]
        max_step = 0.0
        for k in range(max(0, i - 1), min(n - 1, j + 1)):
            jv = jump_by_i.get(k)
            if jv is not None and abs(jv) > abs(max_step):
                max_step = jv
        # Compare adjacent asphalt height against min terrain height inside the gap
        adj_a = []
        if i > 0 and not np.isnan(z_asp[i - 1]):
            adj_a.append(float(z_asp[i - 1]))
        if j + 1 < n and not np.isnan(z_asp[j + 1]):
            adj_a.append(float(z_asp[j + 1]))
        gap_zs = z_eff[i:j + 1]
        valid_gap_zs = gap_zs[~np.isnan(gap_zs)]
        max_drop_below_asp = None
        if adj_a and len(valid_gap_zs):
            ref_a = sum(adj_a) / len(adj_a)
            max_drop_below_asp = float(ref_a - np.min(valid_gap_zs))

        has_void = "none" in surfs
        pure_paving = surfs == ["paving"]
        if has_void:
            stops = "TAK"
        elif (abs(max_step) >= STEP_SEVERE_M or (exit_rise is not None and exit_rise >= STEP_SEVERE_M)
              or (entry_drop is not None and entry_drop <= -0.25)):
            stops = "TAK"
        elif (max_drop_below_asp is not None and max_drop_below_asp >= 0.25 and "terrain" in surfs):
            stops = "TAK"
        elif (max_drop_below_asp is not None and max_drop_below_asp >= 0.15 and "terrain" in surfs and length_m >= 3.0):
            stops = "TAK"
        elif abs(max_step) >= step_warn_m or (exit_rise is not None and exit_rise >= step_warn_m) \
                or (entry_drop is not None and entry_drop <= -0.10):
            stops = "RYZYKO"
        elif pure_paving:
            stops = "NIE (plac/kostka)"
        elif any(s in surfs for s in ("terrain", "grass")) and length_m >= 2.0:
            stops = "RYZYKO"
        else:
            stops = "NIE"

        mid_k = (i + j) // 2
        gaps.append({
            "lat": lat_label,
            "s_start": round(s0, 2),
            "s_end": round(s1, 2),
            "length_m": round(float(length_m), 2),
            "n_samples": int(j - i + 1),
            "surfaces": surfs,
            "pure_paving": pure_paving,
            "starts_at_edge": i == 0,
            "ends_at_edge": j == n - 1,
            "entry_drop_m": round(entry_drop, 3) if entry_drop is not None else None,
            "exit_rise_m": round(exit_rise, 3) if exit_rise is not None else None,
            "max_step_m": round(float(max_step), 3),
            "max_drop_below_asp_m": round(max_drop_below_asp, 3) if max_drop_below_asp is not None else None,
            "start_en": [round(float(Q[i, 0]), 2), round(float(Q[i, 1]), 2)],
            "end_en": [round(float(Q[j, 0]), 2), round(float(Q[j, 1]), 2)],
            "mid_en": [round(float(Q[mid_k, 0]), 2), round(float(Q[mid_k, 1]), 2)],
            "stops": stops,
        })
        i = j + 1
    return gaps


def _merge_events(track_gaps: list[dict], merge_dist_m: float = 2.0) -> list[dict]:
    """Group overlapping gaps across wheel tracks (L/C/R/trailer) into logical road events."""
    if not track_gaps:
        return []
    sev_rank = {"TAK": 3, "RYZYKO": 2, "NIE (plac/kostka)": 1, "NIE": 0}
    ordered = sorted(track_gaps, key=lambda g: (g["s_start"], g["s_end"], g["lat"]))
    events: list[dict] = []
    for g in ordered:
        merged = False
        for ev in events:
            if g["s_start"] <= ev["s_end"] + merge_dist_m and g["s_end"] >= ev["s_start"] - merge_dist_m:
                ev["s_start"] = min(ev["s_start"], g["s_start"])
                ev["s_end"] = max(ev["s_end"], g["s_end"])
                ev["max_length_m"] = max(ev["max_length_m"], g["length_m"])
                ev["center_length_m"] = g["length_m"] if g["lat"] == "C" else ev["center_length_m"]
                ev["tracks"].append(g["lat"])
                ev["surfaces"] = sorted(set(ev["surfaces"]) | set(g["surfaces"]))
                ev["pure_paving"] = ev["pure_paving"] and g["pure_paving"]
                ev["starts_at_edge"] = ev["starts_at_edge"] or g["starts_at_edge"]
                ev["ends_at_edge"] = ev["ends_at_edge"] or g["ends_at_edge"]
                if g["entry_drop_m"] is not None:
                    if ev["entry_drop_m"] is None or g["entry_drop_m"] < ev["entry_drop_m"]:
                        ev["entry_drop_m"] = g["entry_drop_m"]
                if g["exit_rise_m"] is not None:
                    if ev["exit_rise_m"] is None or g["exit_rise_m"] > ev["exit_rise_m"]:
                        ev["exit_rise_m"] = g["exit_rise_m"]
                if abs(g["max_step_m"]) > abs(ev["max_step_m"]):
                    ev["max_step_m"] = g["max_step_m"]
                if g["max_drop_below_asp_m"] is not None:
                    if ev["max_drop_below_asp_m"] is None or g["max_drop_below_asp_m"] > ev["max_drop_below_asp_m"]:
                        ev["max_drop_below_asp_m"] = g["max_drop_below_asp_m"]
                if sev_rank[g["stops"]] > sev_rank[ev["stops"]]:
                    ev["stops"] = g["stops"]
                if g["lat"] == "C":
                    ev["mid_en"] = g["mid_en"]
                ev["per_track"].append(g)
                merged = True
                break
        if not merged:
            events.append({
                "s_start": g["s_start"],
                "s_end": g["s_end"],
                "max_length_m": g["length_m"],
                "center_length_m": g["length_m"] if g["lat"] == "C" else 0.0,
                "tracks": [g["lat"]],
                "surfaces": list(g["surfaces"]),
                "pure_paving": g["pure_paving"],
                "starts_at_edge": g["starts_at_edge"],
                "ends_at_edge": g["ends_at_edge"],
                "entry_drop_m": g["entry_drop_m"],
                "exit_rise_m": g["exit_rise_m"],
                "max_step_m": g["max_step_m"],
                "max_drop_below_asp_m": g["max_drop_below_asp_m"],
                "mid_en": g["mid_en"],
                "start_en": g["start_en"],
                "end_en": g["end_en"],
                "stops": g["stops"],
                "per_track": [g],
            })
    for ev in events:
        ev["tracks"] = sorted(set(ev["tracks"]))
    return events


def check_polyline(
    tc: TileCollision,
    points: np.ndarray,
    *,
    step: float = STEP_M,
    lats: tuple[float, ...] = WHEEL_LAT,
    step_warn_m: float = STEP_WARN_M,
    include_trailer: bool = False,
) -> dict:
    """Check one polyline (tile-local EN) against `tc` collision meshes."""
    ss, Q, T, Nl = densify_polyline(points, step=step)
    if len(ss) == 0:
        return {"length_m": 0.0, "stations": 0, "gaps": [], "events": [], "steps": []}

    all_gaps: list[dict] = []
    all_steps: list[dict] = []
    # Precompute all track coordinates so we build ONE fast subset grid for the whole polyline
    tracks_xy: list[tuple[str, np.ndarray]] = []
    for lat in lats:
        label = "C" if abs(lat) < 1e-6 else ("L" if lat > 0 else "R")
        if abs(abs(lat) - 1.0) > 1e-3 and abs(lat) > 1e-6:
            label = f"{lat:+.2f}"
        tracks_xy.append((label, Q + Nl * lat))

    if include_trailer and len(ss) >= 20:
        tg_dir = REPO / "tools" / "worldgen"
        if str(tg_dir) not in sys.path:
            sys.path.insert(0, str(tg_dir))
        from roads.swept_path import Combination, _unit
        v = Combination()
        t0 = _unit(Q[1] - Q[0])
        pr = Q[0] - t0 * v.L1
        pk = pr + t0 * v.c
        pt = pk - t0 * v.l2
        th = v.trailer_track / 2 + v.trailer_tyre_w / 2
        tr_l = np.zeros_like(Q)
        tr_r = np.zeros_like(Q)
        for i in range(len(Q)):
            if i > 0:
                pf = Q[i]
                u1 = _unit(pf - pr)
                pr = pf - u1 * v.L1
                pk = pr + u1 * v.c
                u2 = _unit(pk - pt)
                pt = pk - u2 * v.l2
            else:
                u2 = t0
            n2 = np.array([-u2[1], u2[0]])
            rear_mid = pk - u2 * v.trailer_axles[1]
            tr_l[i] = rear_mid + n2 * th
            tr_r[i] = rear_mid - n2 * th
        tracks_xy.append(("TL", tr_l))
        tracks_xy.append(("TR", tr_r))

    all_xy = np.vstack([xy for _, xy in tracks_xy])
    all_hits = tc.query_points_by_mat(all_xy)
    offset = 0

    for label, xy in tracks_xy:
        hits_slice = all_hits[offset:offset + len(xy)]
        offset += len(xy)
        prof = sample_track(tc, xy, hits_list=hits_slice)
        t_gaps = _track_gaps(ss, xy, prof, label, step_warn_m)
        if label != "C":
            # At angled tile borders an outer track (L/R/TL/TR) steps outside the chunk mesh before/after the centreline
            # (especially the trailer rear axle starting ~11 m behind s=0). Do not flag pure `none` border overhang.
            t_gaps = [
                g for g in t_gaps
                if not (
                    g["surfaces"] == ["none"]
                    and (g["starts_at_edge"] or g["ends_at_edge"])
                )
            ]
        all_gaps.extend(t_gaps)
        if label not in ("TL", "TR"):
            for st in detrended_steps(ss, prof["z_eff"], warn_m=step_warn_m):
                st["lat"] = label
                st["en"] = [round(float(xy[st["i"], 0]), 2), round(float(xy[st["i"], 1]), 2)]
                all_steps.append(st)

    events = _merge_events(all_gaps)
    return {
        "length_m": round(float(ss[-1]), 2),
        "stations": int(len(ss)),
        "gaps": all_gaps,
        "events": events,
        "steps": all_steps,
    }


def load_graph_index(tile: str, repo: Path = REPO) -> dict:
    """Load `Data/Regions/<tile>/roads.graph.json` for OSM way attribution and junction proximity."""
    gp = repo / "Data" / "Regions" / tile / "roads.graph.json"
    if not gp.exists():
        return {"edges": [], "nodes": {}, "deg": {}, "origin": (0.0, 0.0)}
    import yaml
    reg = yaml.safe_load((repo / "Data" / "Regions" / tile / "region.yaml").read_text(encoding="utf-8"))
    ox, oy = float(reg["origin"]["x"]), float(reg["origin"]["y"])
    g = json.loads(gp.read_text(encoding="utf-8"))
    deg: dict[str, int] = {}
    for e in g["edges"]:
        deg[e["from"]] = deg.get(e["from"], 0) + 1
        deg[e["to"]] = deg.get(e["to"], 0) + 1
    nodes = {n["id"]: (float(n["x"]) - ox, float(n["y"]) - oy) for n in g["nodes"]}
    edges = []
    for e in g["edges"]:
        geom = [(float(p[0]) - ox, float(p[1]) - oy) for p in e["geometry"]]
        if len(geom) < 2:
            continue
        arr = np.asarray(geom, dtype=np.float64)
        a = e.get("attrs", {})
        edges.append({
            "id": e["id"],
            "osm_way": e.get("osm_way") or e["id"].split(":")[0],
            "from": e["from"],
            "to": e["to"],
            "highway": (a.get("highway") or {}).get("v", ""),
            "name": (a.get("name") or {}).get("v", ""),
            "ref": (a.get("ref") or {}).get("v", ""),
            "oneway": (a.get("oneway") or {}).get("v", ""),
            "bridge": (a.get("bridge") or {}).get("v", ""),
            "tunnel": (a.get("tunnel") or {}).get("v", ""),
            "length_m": float(e.get("length_m") or 0.0),
            "pts": arr,
            "lo": arr.min(0),
            "hi": arr.max(0),
        })
    return {"edges": edges, "nodes": nodes, "deg": deg, "origin": (ox, oy)}


def _pt_seg_dist(px: float, py: float, pts: np.ndarray) -> float:
    a = pts[:-1]
    b = pts[1:]
    ab = b - a
    ap = np.array([px, py]) - a
    l2 = np.sum(ab * ab, axis=1)
    l2 = np.where(l2 > 1e-12, l2, 1.0)
    t = np.clip(np.sum(ap * ab, axis=1) / l2, 0.0, 1.0)
    proj = a + ab * t[:, None]
    d = np.hypot(px - proj[:, 0], py - proj[:, 1])
    return float(d.min())


def attribute_point(gidx: dict, tc: TileCollision, e: float, n: float) -> dict:
    """Nearest OSM edge, junction distance/degree, and tile border distance for a tile-local EN point."""
    best = None
    best_d = float("inf")
    for ed in gidx["edges"]:
        if e < ed["lo"][0] - 25 or e > ed["hi"][0] + 25 or n < ed["lo"][1] - 25 or n > ed["hi"][1] + 25:
            continue
        d = _pt_seg_dist(e, n, ed["pts"])
        if d < best_d:
            best_d = d
            best = ed
    # Nearest degree >= 3 node (junction)
    j_dist = float("inf")
    j_deg = 0
    j_node = None
    for nid, (nx_, ny_) in gidx["nodes"].items():
        dg = gidx["deg"].get(nid, 0)
        if dg < 3:
            continue
        d = math.hypot(e - nx_, n - ny_)
        if d < j_dist:
            j_dist = d
            j_deg = dg
            j_node = nid
    # Count other degree >= 3 nodes within 35 m of that junction (cluster risk!)
    cluster_n = 0
    if j_node is not None and j_dist < 40.0:
        jx, jy = gidx["nodes"][j_node]
        for nid, (nx_, ny_) in gidx["nodes"].items():
            if gidx["deg"].get(nid, 0) >= 3 and math.hypot(nx_ - jx, ny_ - jy) <= 35.0:
                cluster_n += 1
    border_d = tc.dist_to_tile_border(e, n)
    info = {
        "edge_dist_m": round(best_d, 2) if best else None,
        "osm_way": best["osm_way"] if best else None,
        "edge_id": best["id"] if best else None,
        "highway": best["highway"] if best else None,
        "name": best["name"] if best else None,
        "ref": best["ref"] if best else None,
        "bridge": bool(best and best["bridge"] and best["bridge"] != "no"),
        "tunnel": bool(best and best["tunnel"] and best["tunnel"] != "no"),
        "edge_len_m": round(best["length_m"], 1) if best else None,
        "junction_dist_m": round(j_dist, 1) if j_node else None,
        "junction_deg": j_deg,
        "junction_cluster_35m": cluster_n,
        "border_dist_m": round(border_d, 1) if math.isfinite(border_d) else None,
    }
    info["cause"] = guess_cause(info)
    return info


def guess_cause(info: dict, pure_paving: bool = False, is_approach: bool = False) -> str:
    if is_approach and pure_paving:
        return "dojazd do rampy / plac z kostki (collision_paving)"
    if is_approach:
        return "dojazd do rampy poza siatką jezdni (snap/plac)"
    if pure_paving:
        return "kostka / plac (collision_paving) zamiast asfaltu"
    bd = info.get("border_dist_m")
    if bd is not None and bd <= 20.0:
        return "granica kafla / szew (brak domknięcia asfaltu na krawędzi)"
    if info.get("bridge"):
        return "wiadukt/most (nieciągłość pokładu lub przęsła)"
    if info.get("tunnel"):
        return "tunel / wiadukt nad drogą"
    hw = info.get("highway") or ""
    cn = info.get("junction_cluster_35m") or 0
    jd = info.get("junction_dist_m")
    if cn >= 2 and jd is not None and jd <= 30.0:
        return f"scalony klaster {cn} skrzyżowań (<=35 m)"
    if hw.endswith("_link") and jd is not None and jd <= 30.0:
        return "łącznik/rampa przy skrzyżowaniu (przycięcie ramienia)"
    if hw.endswith("_link"):
        return "łącznik/rampa (geometria zjazdu)"
    if jd is not None and jd <= 20.0:
        return f"skrzyżowanie (węzeł deg {info.get('junction_deg')}, d={jd} m)"
    if hw == "service":
        return "droga serwisowa/dojazdowa (plac lub brak asfaltu)"
    return "przerwa w geometrii asfaltu (do weryfikacji lokalnej)"


def check_known_w646816248(repo: Path = REPO) -> dict:
    """Direct regression proof on dw669-wiadukt link w646816248 (89.8,-296.6) -> (99.7,-274.1)."""
    tc = TileCollision("dw669-wiadukt", repo=repo)
    pts = np.array([[89.798, -296.609], [99.7, -274.1]], dtype=np.float64)
    res = check_polyline(tc, pts, step=1.0, lats=WHEEL_LAT)
    return res


if __name__ == "__main__":
    import argparse
    ap = argparse.ArgumentParser(description="Check built collision GLBs for asphalt gaps and steps.")
    ap.add_argument("--proof-w646816248", action="store_true")
    args = ap.parse_args()
    if args.proof_w646816248:
        res = check_known_w646816248()
        print(json.dumps(res, indent=2, ensure_ascii=False))
