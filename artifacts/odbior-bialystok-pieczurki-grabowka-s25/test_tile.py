import json, hashlib, pytest, math
from pathlib import Path
tile="bialystok-pieczurki-grabowka"
root=Path("Data/Regions")
def read(name,region=tile):
    return json.loads((root/region/name).read_bytes())
@pytest.mark.parametrize("way,neighbor",[(614216220,"bialystok-pieczurki"),(1453402568,"bialystok-pieczurki"),(81710303,"bialystok-bagnowka-sowlany")])
def test_border(way,neighbor):
    def portal(region):
        g=read("roads.graph.json",region)
        nodes={n["id"]:n for n in g["nodes"] if n.get("boundary")}
        return [(nodes[e[k]],e["attrs"]["width"]["v"]) for e in g["edges"] if e["osm_way"]==way for k in ("from","to") if e[k] in nodes]
    a,b=min(((a,b) for a in portal(tile) for b in portal(neighbor)),key=lambda p:math.dist([p[0][0][k] for k in "xy"],[p[1][0][k] for k in "xy"]))
    print(way,a,b)
    assert all(a[0][k]==b[0][k] for k in ("x","y","z_terrain"))
    assert a[1]==b[1]
def test_route():
    r=read("route_start.json")
    edges={e["id"] for e in read("roads.graph.json")["edges"]}
    assert set(r["edge"]) <= edges
    print(r["length_m"],len(r["points_en"]))
    assert r["edge"][0].startswith("w614216220:") and r["edge"][-1].startswith("w81710303:")
@pytest.mark.parametrize("src",["nmt","orto"])
def test_inputs(src):
    for f in json.loads(Path(f"Data/SourceManifests/wave-offline-{src}-{tile}.json").read_bytes())["files"]:
        assert hashlib.file_digest(open(f["local_path"],"rb"),"sha256").hexdigest()==f["sha256"]
