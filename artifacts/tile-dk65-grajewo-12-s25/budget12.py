import json

q = json.load(open("Data/Regions/dk65-grajewo-12/generated/streetscape_qa.json", encoding="utf-8"))
fe = q["mesh_budget"]["frame_estimate"]
hi = max(fe, key=lambda x: x["tris_high"])
lo = max(fe, key=lambda x: x["tris_low"])
print("n_cams", len(fe))
print("max_high", hi["camera"], hi["tris_high"])
print("max_low", lo["camera"], lo["tris_low"])
for row in fe:
    print(row["camera"], row["tris_high"], row["tris_low"])
