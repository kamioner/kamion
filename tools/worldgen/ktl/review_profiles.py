"""Build an isolated six-tile Q5 review input. Never update the source archive."""
import argparse
from dataclasses import replace
from hashlib import sha256
import json
from pathlib import Path
import sqlite3

from shapely import wkb
from shapely.geometry import LineString

from .road_profiles import encode, generate, load


def authored_overrides(tiles, gpkg):
    # Audited OSM fragments only. BDOT10k 2002 OT_SKJZ_L has no crossfall.
    local_id = "22aec8cc-9b03-4fa4-9f93-f2da5ac63b76"
    with sqlite3.connect(gpkg.resolve().as_uri() + "?mode=ro", uri=True) as db:
        (blob,), = db.execute(
            """SELECT geometria FROM OT_SKJZ_L WHERE lokalnyid=? AND numerDrogi='106582B'
            AND kategoriaZarzadzania='gminna' AND klasaDrogi='droga dojazdowa'
            AND materialNawierzchni='masa bitumiczna' AND szerokoscNawierzchni=4""",
            (local_id,)).fetchall()
    envelope = (blob[3] >> 1) & 7
    line = wkb.loads(blob[8 + [0, 32, 48, 48, 64][envelope]:])
    matched = []
    for h, _, graph in tiles:
        for edge in graph["edges"]:
            if (edge["id"], edge["part"]) != (741079132, 0):
                continue
            axis = LineString([((h.east_cm+4*x)/100, (h.north_cm+4*y)/100)
                               for x, y in edge["coords_cm4"]])
            if not line.buffer(3).covers(axis):  # WORKING_VALUE alignment tolerance in m
                raise ValueError("axis outside audited BDOT corridor")
            matched.append(h.north_cm)
            edge.update(bdot_id=local_id, half_width_cm=200, edge_drop_cm=4)  # WORKING_VALUE 2%
            print(h.north_cm, axis.length, max(line.distance(axis.interpolate(i)) for i in range(int(axis.length)+1)))
    if sorted(matched) != [57676700, 57881500]:
        raise ValueError("expected both audited fragments")


def build(source, gpkg, output):
    files = [source/f"podlaskie-092-{i:03}.ktl" for i in range(92, 86, -1)]
    tiles = [load(p) for p in files]
    authored_overrides(tiles, gpkg)
    generate(tiles)
    manifest = json.loads((source/"manifest.json").read_text())
    manifest["tiles"] = {p.stem: manifest["tiles"][p.stem] for p in files}
    output.mkdir(parents=True, exist_ok=False)
    for path, (h, sections, graph) in zip(files, tiles, strict=True):
        digest = sha256(h.overrides_sha256 + json.dumps(graph, sort_keys=True).encode()).digest()
        data = encode((replace(h, overrides_sha256=digest), sections, graph))
        (output/path.name).write_bytes(data)
        item = manifest["tiles"][path.stem]
        item.update(bytes=len(data), sha256=sha256(data).hexdigest(), over_target=len(data)>2000000)
        item.pop("seconds", None)
        print(path.name, path.stat().st_size, len(data))
    (output/"manifest.json").write_text(json.dumps(manifest, indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("source", "gpkg", "output"):
        parser.add_argument(name, type=Path)
    build(**vars(parser.parse_args()))
