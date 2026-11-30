"""Wypisanie najważniejszych rekordów pomiaru do kontroli raportu."""

from collections import defaultdict
import json
from pathlib import Path

data = json.loads(Path(__file__).with_name("pomiar.json").read_text(encoding="utf-8"))
fields = ("highway", "surface", "lanes", "oneway", "maxspeed", "maxspeed:forward", "maxspeed:backward")

def km(value):
    return f"{value / 1000:.3f}"

print(data["length_m"], data["start_2180"], data["finish_2180"], data["finish_node"])
print("MIEJSCOWOŚCI")
for row in data["places"]:
    print(km(row["m"]), round(row["distance_m"]), row["id"], row["tags"]["name"], row["tags"]["place"])
print("ODCINKI I TAGI")
totals = {field: defaultdict(float) for field in fields}
for row in data["segments"]:
    tags = row["tags"]
    for field in fields:
        totals[field][tags.get(field, "—")] += row["to_m"] - row["from_m"]
    print(km(row["from_m"]), km(row["to_m"]), row["way"], " ".join(f"{k}={v}" for k, v in tags.items()
          if k in fields + ("name", "bridge", "tunnel", "junction", "layer", "access", "hgv", "maxweight", "maxheight")))
for field, rows in totals.items():
    print(field, {k: km(v) for k, v in rows.items()})
print("POWIATY")
for row in data["counties"]:
    print(km(row["m"]), row["relation"], row["way"], row["tags"].get("name"), row["tags"].get("teryt:terc"))
print("SKRZYŻOWANIA")
for row in data["side_roads"]:
    k = row["tags"]
    if k.get("ref") or k.get("junction") or k.get("highway") in ("secondary", "primary", "trunk", "motorway", "construction"):
        print(*(km(m) for m in row["stations_m"]), row["way"], k)
print("PRZECIĘCIA")
for row in data["crossings"]:
    k = row["tags"]
    if not k.get("boundary"):
        print(km(row["m"]), row["way"], row["shared_nodes"], k)
print("OBIEKTY I WĘZŁY")
for row in data["nearby_points"]:
    k = row["tags"]
    if k.get("highway") not in ("milestone", "crossing", "bus_stop", "street_lamp") and any(
            key in k for key in ("historic", "tourism", "waterway", "amenity", "highway", "railway")):
        print(km(row["m"]), round(row["distance_m"]), row["id"], {a: b for a, b in k.items() if not a.startswith("brand")})
print("KOMÓRKI")
for row in data["tile_parts"]:
    print(row["ij"], km(row["from_m"]), km(row["to_m"]))
print("SĄSIEDZI", data["existing_contacts"])
print("RASTRY", data["raster_coverage"])
print("ZABUDOWA", sorted(enumerate(data["buildings_100m_per_km"]), key=lambda p: -p[1])[:15])
