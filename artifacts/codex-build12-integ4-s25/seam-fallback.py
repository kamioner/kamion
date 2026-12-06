import functools
import json
from collections import Counter, defaultdict

import numpy as np
import yaml

from integrate import EVIDENCE, OUT, ROOT, csv_rows, save
from tools.worldgen.qa import seams
from tools.worldgen.qa import seam_z as sz

sz.SS.read_glb = functools.lru_cache(maxsize=8)(sz.SS.read_glb)


@functools.lru_cache(maxsize=8)
def network(tile):
    data = seams.load_tile(tile)
    return data, seams.build_plain(data)


@functools.lru_cache(maxsize=16)
def region(tile):
    return yaml.safe_load((ROOT / "Data/Regions" / tile / "region.yaml").read_bytes())


def generated_end(tile, chain_name, edge, xy, inward, way):
    data, net = network(tile)
    chain = next((c for c in net.chains if c.id == chain_name), None)
    if chain is None:
        return None
    original = np.array(xy)
    origin = np.array(data.origin)
    ends = ((i, np.asarray(chain.line.p[i]) + origin) for i in (0, -1))
    i, centre = min(ends, key=lambda a: np.linalg.norm(a[1] - original))
    delta = (chain.line.p[1] if i == 0 else chain.line.p[-2]) - chain.line.p[i]
    if np.linalg.norm(delta) == 0:
        return None
    slope = delta / np.linalg.norm(delta)
    axis = 0 if edge["axis"] == "x" else 1
    if np.dot(slope, inward) <= 0.02 or abs(centre[axis] - edge["at"]) > 0.25:
        return None
    centre += slope * ((edge["at"] - centre[axis]) / slope[axis])
    sec = net.sec_list[int(chain.sec_idx[i])]
    return sz.End(chain_name, way, sec.highway, tuple(centre), tuple(slope), sec.bridge, sec.surface_osm)


def probe(seam, crossing):
    a, b = seam["a"], seam["b"]
    normal = np.asarray(seam["edge"]["normal_ab"])
    tangent = np.array([-normal[1], normal[0]])
    row = dict(a=a, b=b, way=crossing["osm_way"], xy=crossing["xy"],
               chain_a=crossing["chain_left"], chain_b=crossing["chain_right"],
               probe_xy_a=None, probe_xy_b=None, z_a=None, z_b=None, dz=None, lod0_range=None,
               collision_a=None, collision_b=None, collision_dz=None, collision_range=None,
               status="UNVERIFIED")
    ends = [generated_end(t, row[field], seam["edge"], row["xy"], n, row["way"])
            for t, field, n in ((a, "chain_a", -normal), (b, "chain_b", normal))]
    if any(end is None for end in ends):
        return row, None
    ea, eb = ends
    sa, sb = [sz.section(t, region(t), e, n, tangent)
              for t, e, n in ((a, ea, -normal), (b, eb, normal))]
    za, zb, dz, lr, lod = sz.compare(sa, sb, "lod0")
    ca, cb, dc, cr, physics = sz.compare(sa, sb, "collision")
    status = next((s for s in ("FAIL", "UNVERIFIED") if s in (lod, physics)), "PASS")
    row.update(probe_xy_a=ea.xy, probe_xy_b=eb.xy, z_a=za, z_b=zb, dz=dz, lod0_range=lr,
               collision_a=ca, collision_b=cb, collision_dz=dc, collision_range=cr, status=status)
    return row, {a: sa, b: sb}


def main():
    key = lambda a, b: tuple(sorted((a, b)))
    rows = json.loads((EVIDENCE / "seam-z-registry.json").read_bytes())
    seams_doc = json.loads((EVIDENCE / "seams.json").read_bytes())["main"]["seams"]
    by_pair = defaultdict(list)
    for row in rows:
        by_pair[key(row["a"], row["b"])].append(row)
    by_geometry = {key(s["a"], s["b"]): s for s in seams_doc}
    registry = (EVIDENCE / "seam-z-registry-pairs.txt").read_text().splitlines()
    summaries, fallback, details, failures, unresolved_rows = [], [], [], [], []
    for pair in registry:
        k = key(*pair.split(":"))
        primary = by_pair[k]
        seam = by_geometry.get(k)
        shared = [r for r in seam["roads"] if r["chain_left"] and r["chain_right"]] if seam else []
        local_fallback = []
        recovered = []
        # Fallback follows the generated carriageway centres from the geometry audit.
        # Each fallback is linked to the closest crossing of the same way, including repeated cuts.
        for crossing in shared:
            same = sorted((p for p in primary if p["osm_way"] == crossing["osm_way"]),
                          key=lambda p: np.linalg.norm(np.subtract(p["xy"], crossing["xy"])))
            anchor = same[0] if same and np.linalg.norm(np.subtract(same[0]["xy"], crossing["xy"])) < 5 else None
            if anchor and anchor["status"] != "UNVERIFIED":
                continue
            result, sections = probe(seam, crossing)
            local_fallback.append(result)
            if result["status"] == "PASS" and anchor:
                recovered.append(id(anchor))
            if sections:
                details.append(dict(**result, sections=sections))
        unknown = [r for r in primary if r["status"] == "UNVERIFIED" and id(r) not in recovered]
        unresolved = len(unknown)
        unresolved_rows.extend(dict(pair=pair, way=r["osm_way"], xy=r["xy"],
                                    lod0_range=r["lod0_dz_range"], collision_range=r["collision_dz_range"])
                               for r in unknown)
        bad = [r for r in primary if r["status"] == "FAIL"]
        bad_fallback = [r for r in local_fallback if r["status"] == "FAIL"]
        loose_fallback = sum(r["status"] == "UNVERIFIED" for r in local_fallback)
        if bad or bad_fallback:
            status = "FAIL"
        elif unresolved or loose_fallback:
            status = "UNVERIFIED"
        elif primary or local_fallback:
            status = "PASS"
        else:
            status = "NO_SHARED_ROAD" if seam else "NO_SHARED_EDGE"
        summary = dict(pair=pair, geometry_shared_roads=len(shared), primary=len(primary),
                       primary_pass=sum(r["status"] == "PASS" for r in primary), primary_fail=len(bad),
                       raw_unverified=sum(r["status"] == "UNVERIFIED" for r in primary),
                       recovered=len(set(recovered)), unresolved_primary=unresolved, focus_fail=0,
                       fallback_pass=sum(r["status"] == "PASS" for r in local_fallback),
                       fallback_fail=len(bad_fallback), fallback_unverified=loose_fallback, status=status)
        summaries.append(summary)
        fallback.extend(local_fallback)
        for row in bad:
            material = {t: sorted({p["material"] for p in observations if p["material"]})
                        for t, observations in row["sections"].items()}
            failures.append(dict(pair=pair, way=row["osm_way"], xy=row["xy"], mode="osm_axis",
                                 lod0=row["dz"], lod0_range=row["lod0_dz_range"], collision=row["collision_dz"],
                                 collision_range=row["collision_dz_range"], material=json.dumps(material)))
        for row in bad_fallback:
            failures.append(dict(pair=pair, way=row["way"], xy=row["xy"], mode="generated_axis",
                                 lod0=row["dz"], lod0_range=row["lod0_range"], collision=row["collision_dz"],
                                 collision_range=row["collision_range"], material="see GLB sections"))
        if status != "PASS":
            print(summary, flush=True)
    save("seam-z-coverage.csv", summaries)
    if fallback:
        save("seam-z-glb-fallback.csv", fallback)
    if unresolved_rows:
        save("seam-z-unresolved.csv", unresolved_rows)
    if failures:
        save("seam-z-failures.csv", failures)
    (EVIDENCE / "seam-z-glb-fallback-sections.json").write_text(json.dumps(details), encoding="utf-8")
    print("Pairs", Counter(r["status"] for r in summaries), "fallback", Counter(r["status"] for r in fallback))
    return any(r["status"] in ("FAIL", "UNVERIFIED") for r in summaries)


if __name__ == "__main__":
    raise SystemExit(main())


