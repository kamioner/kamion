"""Offline vertical ray intersections, scene LOD2 and KTL TerrainJobs, +/- 5 cm."""
from pathlib import Path
from dataclasses import replace
import hashlib
import numpy as np
from ktl import export_batch as b, heights, schema, seam

out = Path(__file__).parent
archive = Path("F:/kamion-archiwum/ktl-podlasie")
x = np.arange(1, 2048, 2)


def rays(rows, step, right):
    # At odd metres neither ray crosses the diagonal within 5 cm.
    i = x // step
    u = (x % step) / step
    k = i + int(right)
    return (1-u)*rows[0, i] + u*rows[0, i+1] + .05/step*(rows[1, k]-rows[0, k])


def ktl_rows(z, north):
    rows = (z if north else z.T[::-1])[:5]
    # KtlRoot interpolates missing inner nodes from the enclosing 8 m cell.
    y = np.arange(1025)
    interp = lambda row: np.interp(y, y[::4], row[::4])
    inner = np.rint(.75*interp(rows[0]) + .25*interp(rows[4]))
    return np.array([rows[0], np.where(np.ma.getmaskarray(rows[1]), inner, rows[1])])/100


for tile in ("podlaskie-092-092", "podlaskie-090-108"):
    spec = seam.SCENE_LOCKS[tile]
    north = spec["side"] == "north"
    bbox = b.grid.bbox_of(tile)
    header, sections = schema.decode((archive / (tile+".ktl")).read_bytes())
    payload = sections[4][2]
    base = header.base_evrf_cm
    old = heights.unpack(payload, base)[0]
    fine = np.unpackbits(np.frombuffer(payload, "u1", heights.FLAGS), bitorder="little").reshape(32,32)
    raw = b.mosaic_nodes([b.nmt_index()[s] for s in sorted(b.needed_sheets(bbox))], bbox)
    assert np.isfinite(raw).all()
    z, report = seam.lock_tile(tile, raw, bbox)
    sw = header.east_cm, header.north_cm
    assert sw == (bbox[0]*100, bbox[1]*100)
    data = heights.pack(z, fine, sw, base, heights.shared_edges({sw:z}))
    # Isolated QA fixture. Only section 4 and source provenance change.
    candidate = out / "candidate"
    candidate.mkdir(exist_ok=True)
    tag = hashlib.sha256(header.source_sha256 + data).digest()
    blob = schema.encode(replace(header, source_sha256=tag), [
        schema.Section(i, version, count, data if i == 4 else original)
        for i, (version, count, original) in sections.items()])
    _, decoded = schema.decode(blob)
    assert all(decoded[i] == sections[i] for i in sections if i != 4)
    (candidate/(tile+".ktl")).write_bytes(blob)
    print("candidate SHA256", hashlib.sha256(blob).hexdigest())
    new = heights.unpack(decoded[4][2], base)[0]
    scene = seam.collision_rows(spec["conformed"].parent, spec["side"])
    a = rays(scene, 4, not north)
    before, after = [rays(ktl_rows(grid, north), 2, not north) for grid in (old,new)]
    position = bbox[0]+x if north else bbox[3]-x
    np.savetxt(out/(tile+".csv"), np.c_[position,a,before,after,abs(a-before),abs(a-after)],
               fmt="%.6f", delimiter=",", comments="",
               header=("east" if north else "north")+",scene,archive,candidate,abs_before,abs_after")
    print(tile, position[150], a[150], before[150], after[150])
    for h in (before,after):
        print(seam.edge_stats(a,h))
    if north:
        ref = np.genfromtxt(out/"edge-1.csv", delimiter=",", names=True)
        print("max vs Unity before", abs(a-ref["north_z"]).max(), abs(before-ref["south_z"]).max())

import json
manifest = json.loads((archive/"manifest.json").read_text())
entries = manifest.pop("tiles")
manifest["tiles"] = {}
for tile in ("podlaskie-092-092", "podlaskie-090-108"):
    blob = (out/"candidate"/(tile+".ktl")).read_bytes()
    entry = entries[tile]
    entry.update(bytes=len(blob), sha256=hashlib.sha256(blob).hexdigest())
    entry["counts"]["nmt_bytes"] = len(schema.decode(blob)[1][4][2])
    entry.pop("seconds", None)
    entry.pop("over_target", None)
    manifest["tiles"][tile] = entry
(out/"candidate"/"manifest.json").write_text(json.dumps(manifest, indent=2))
