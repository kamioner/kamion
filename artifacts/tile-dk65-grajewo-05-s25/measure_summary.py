import json
from pathlib import Path

d = Path("Data/raw/derived/dk65-grajewo-05/world")
high_glb = sum(f.stat().st_size for f in d.glob("chunk_*.glb") if not f.name.endswith(".low.glb"))
low_glb = sum(f.stat().st_size for f in d.glob("chunk_*.low.glb"))
n_high = len([f for f in d.glob("chunk_*.glb") if not f.name.endswith(".low.glb")])
n_low = len(list(d.glob("chunk_*.low.glb")))
all_world = sum(f.stat().st_size for f in d.rglob("*") if f.is_file())
ff_h = (d / "far_field.glb").stat().st_size if (d / "far_field.glb").exists() else 0
ff_l = (d / "far_field.low.glb").stat().st_size if (d / "far_field.low.glb").exists() else 0
rb = Path("game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk65-grajewo-05_route.bytes")
rb_size = rb.stat().st_size if rb.exists() else 0
sqa = json.loads(Path("Data/Regions/dk65-grajewo-05/generated/streetscape_qa.json").read_text(encoding="utf-8"))
ffqa = json.loads(Path("Data/Regions/dk65-grajewo-05/generated/far_field_qa.json").read_text(encoding="utf-8"))
rc = json.loads(Path("Data/Regions/dk65-grajewo-05/generated/road_consistency_qa.json").read_text(encoding="utf-8"))
tw = json.loads(Path("Data/Regions/dk65-grajewo-05/generated/terrain_walls_qa.json").read_text(encoding="utf-8"))
wm = json.loads(Path("Data/Regions/dk65-grajewo-05/generated/world_manifest.json").read_text(encoding="utf-8"))
rs = json.loads(Path("Data/Regions/dk65-grajewo-05/route_start.json").read_text(encoding="utf-8"))

inst = 0
chunks_list = sqa.get("mesh_budget", {}).get("chunks") or sqa.get("mesh_budget", {}).get("per_chunk") or []
if chunks_list:
    inst = sum(c.get("instances", 0) for c in chunks_list)
inst_files = sum(len(json.loads(f.read_text(encoding="utf-8")).get("instances", [])) for f in d.glob("instances_*.json")) if any(d.glob("instances_*.json")) else 0

print(f"chunks GLB: high {n_high} / low {n_low}")
print(f"GLB High: {high_glb} B ({high_glb / 1048576:.2f} MiB); Low: {low_glb} B ({low_glb / 1048576:.2f} MiB)")
print(f"world/ total: {all_world} B ({all_world / 1048576:.2f} MiB)")
print(f"far_field.glb High {ff_h} B, Low {ff_l} B")
print(f"instances (mesh_budget): {inst}; (instances_*.json files): {inst_files}")
print(f"route_start: {len(rs.get('points', rs.get('pts', [])))} pts; KRTG bytes {rb_size} B")
print(f"road_consistency: {json.dumps(rc)[:400]}")
print(f"terrain_walls: {json.dumps(tw)[:300]}")
print(f"far_field_qa: {json.dumps(ffqa)[:400]}")
# streetscape budget: find max tris cameras
mb = sqa.get("mesh_budget", {})
print("mesh_budget keys:", list(mb.keys()))
for k in ("cameras", "max_tris", "per_camera", "route_cameras"):
    if k in mb:
        v = mb[k]
        s = json.dumps(v)
        print(f"mesh_budget.{k}: {s[:600]}")
print("streetscape_qa keys:", list(sqa.keys()))
