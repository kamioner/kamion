"""Run from repo root with wgpy. Lab sidecars only, dimensions WORKING_VALUE."""
import csv
import io
import re
from pathlib import Path

import numpy as np
import pyogrio
from PIL import Image
from shapely import LineString, STRtree, box
from shapely.geometry.polygon import orient

from tools.worldgen.ktl.grid import bbox_ij
from tools.worldgen.ktl.footprints import _ring

out = Path("art-source/world/vegetation/Q10Village")
out.mkdir(exist_ok=True)
for name in ("painted_plaster_wall", "red_brick", "raw_plank_wall"):
    src = Path("art-source/world/cc0/_raw") / name / f"{name}_diff_2k.jpg"
    image = Image.open(src).convert("RGB").transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    with (out / (name + ".bc1")).open("wb") as file:
        for i in range(10):
            side = 512 >> i
            mip = image.resize((side, side), Image.Resampling.LANCZOS)
            data = io.BytesIO()
            mip.resize((max(4, side),)*2).save(data, "DDS", pixel_format="DXT1")
            block = data.getvalue()[128:]
            assert len(block) == max(8, side*side//2)
            file.write(block)

modules = Path("game/Assets/_Project/World/Runtime/Procedural/VillageModules.cs").read_text()
groups = re.findall(r"// House\d(.*?)\},", modules, re.S)
assert len(groups) == 4
# WORKING_VALUE: the unused House0 doorway bay on the south facade.
# BDOT documents the footprint and residential zone, not individual entrances.
authored_overrides = {"9d72aa80-3578-11ef-a4e0-480fcf3c9bd7": 1}
with (out / "entries.csv").open("w", newline="", encoding="utf8") as file:
    writer = csv.writer(file, lineterminator="\n")
    for ij in [(80, 80), (82, 85)]:
        bbox = bbox_ij(*ij)
        def read(layer):
            path = next(Path("Data/raw/gugik/bdot10k-2013/gpkg").glob(f"*OT_{layer}.gpkg"))
            return pyogrio.read_dataframe(path, bbox=bbox)
        zones = read("PTZB_A")
        homes = read("BUBD_A")
        roads = STRtree([g for layer in ("SKDR_L", "SKJZ_L") for g in read(layer).geometry])
        buildings = STRtree(homes.geometry)
        count = 0
        for index, row in enumerate(homes.itertuples()):
            if row.FUNKCJAOGOLNABUDYNKU != "budynki mieszkalne":
                continue
            for part, poly in enumerate(getattr(row.geometry, "geoms", [row.geometry])):
                points = np.array(_ring(orient(poly).exterior, (0, 0))) / 25
                edges = np.roll(points, -1, axis=0) - points
                lengths = np.linalg.norm(edges, axis=1)
                k = authored_overrides.get(row.LOKALNYID, lengths.argmax())
                length = lengths[k]
                if length < 2:
                    continue
                axis = edges[k] / length
                normal = np.array([axis[1], -axis[0]])
                # Accept only a complete corridor inside one housing polygon.
                for variant, group in enumerate(groups):
                    cells = re.findall(r"Cell\(([\d.]+)f, ([\d.]+)f, .*?, (\d)\)", group)
                    span = float(cells[-1][0]) + float(cells[-1][1]) + .45
                    offset = next(float(x)+float(w)/2 for x,w,m in cells if m=="3")
                    door = points[k]+axis*(length/2+(offset-span/2 if length>=span else 0))
                    corridor = LineString([door, door+normal*2]).buffer(.65, cap_style="flat")
                    zone = next((z for z in zones.itertuples() if z.RODZAJ in
                                 ("jednorodzinna","zagrodowa","wielorodzinna") and
                                 z.geometry.contains(corridor.buffer(.06))), None)
                    if zone is None or not box(*bbox).contains(corridor.buffer(6)):
                        continue
                    if roads.query(corridor, predicate="dwithin", distance=5).size:
                        continue
                    if any(j != index for j in buildings.query(corridor.buffer(.06), predicate="intersects")):
                        continue
                    if poly.intersects(LineString([door+normal*.08, door+normal*2]).buffer(.6, cap_style="flat")):
                        continue
                    writer.writerow([row.LOKALNYID, part, variant, zone.LOKALNYID,
                                     *np.rint(door*100).astype(int), *np.rint(axis*10000).astype(int),
                                     authored_overrides.get(row.LOKALNYID, -1)])
                    count += 1
        print(ij, len(homes), count)
