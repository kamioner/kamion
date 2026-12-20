"""Generator: junction_checks.authored.json dla dk65-grajewo-12 z roads.graph.json + szwów planu."""
import json

g = json.load(open("Data/Regions/dk65-grajewo-12/roads.graph.json"))
re_ = json.load(open("Data/Regions/dk65-grajewo-12/route_endpoints.json"))

junctions = []
for n in g["nodes"]:
    if n.get("degree", 0) >= 3:
        junctions.append({
            "id": "junc_" + n["id"].split(":")[0],
            "center_2180": [n["x"], n["y"]],
            "size_m": 160,
            "note": f"skrzyzowanie {n['id']} (degree {n['degree']})",
        })
junctions.append({
    "id": "seam_e_dk65_58807380",
    "center_2180": re_["start_epsg2180"],
    "size_m": 300,
    "note": "szew z dk65-grajewo-11, way 58807380, przecięcie planu (738059.000, 632118.290)",
})
junctions.append({
    "id": "seam_n_dk65_23356619",
    "center_2180": re_["end_epsg2180"],
    "size_m": 300,
    "note": "szew z dk65-grajewo-13, way 23356619, przecięcie planu (736020.354, 634111.000)",
})
junctions.append({
    "id": "seam_e_unclassified_767402761",
    "center_2180": [738059.0, 633195.601],
    "size_m": 240,
    "note": "węzeł brzegowy unclassified way 767402761 na wschodniej krawędzi kafla (x=738059)",
})

out = {
    "schema": "truck-sim-pl/junction-checks/1",
    "provenance": "wygenerowane przez artifacts/tile-dk65-grajewo-12-s25/gen_junction_checks12.py z roads.graph.json + route_endpoints.json (szwy planu d67-etap3); centres EPSG:2180. Porównanie z ortofoto GUGiK 2025 przez tools/worldgen/qa/junction_topview.py.",
    "junctions": junctions,
}
with open("Data/Regions/dk65-grajewo-12/junction_checks.authored.json", "w", encoding="utf-8") as f:
    json.dump(out, f, ensure_ascii=False, indent=1)
    f.write("\n")
print("junctions:", len(junctions))
for j in junctions:
    print(" ", j["id"], j["center_2180"], j["size_m"])
