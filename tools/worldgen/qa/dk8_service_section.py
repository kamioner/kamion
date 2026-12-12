"""B-234. Fixed west-facing transect in EPSG:2180. Run from repository root."""
import hashlib
import json
from pathlib import Path

REGION = Path("Data/Regions/bialystok-industrial-c")
OUT = Path("artifacts/codex-g6-serwisowka-s25")
MAIN = "w266084696:2440731892-2466608894"
SERVICE = "w238234015:2466608885-2460796468"
WALL = 319142228
NORTH = 596435.667  # vertex on MAIN
HALF_BAND = 5  # m, WORKING_VALUE for discrete tree stems


def classify(main, screen, service, tree, *, observer, target):
    """Orient by independent sightline anchors, never by the expected object order."""
    if target == observer or len({main, screen, service, tree}) != 4:
        return "UNVERIFIED"
    sign = 1 if target > observer else -1
    if not sign * (service - main) > 0:
        return "WRONG_SIDE"
    return "OK" if 0 < sign * (screen - main) < sign * (service - main) < sign * (tree - main) else "SWAPPED"


def crossing(coords):
    from shapely.geometry import LineString

    cut = LineString([(777385, NORTH), (777450, NORTH)])
    point = cut.intersection(LineString(coords))
    if point.is_empty or point.geom_type != "Point":
        raise ValueError("UNVERIFIED: expected one intersection")
    return point.x


def noise_wall(pbf):
    import osmium
    from pyproj import Transformer

    project = Transformer.from_crs(4326, 2180, always_xy=True)
    ways = osmium.FileProcessor(str(pbf)).with_locations().with_filter(
        osmium.filter.TagFilter(("wall", "noise_barrier"), ("barrier", "noise_barrier")))
    for way in ways:
        if way.is_way() and way.id == WALL:
            return [project.transform(n.lon, n.lat) for n in way.nodes]
    raise ValueError("UNVERIFIED: missing noise barrier")


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def read(path):
    return json.loads(path.read_text(encoding="utf8"))


def main():
    import yaml
    from shapely.geometry import LineString

    OUT.mkdir(parents=True, exist_ok=True)
    meta = read(REGION / "ortho.json")
    tif = Path(meta["file"])
    if digest(tif) != meta["sha256"]:
        raise ValueError("UNVERIFIED: ortho hash mismatch")
    origin = yaml.safe_load((REGION / "region.yaml").read_text(encoding="utf8"))["origin"]
    graph = REGION / "roads.graph.json"
    edges = {e["id"]: e for e in read(graph)["edges"]}
    pbf = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
    lines = [edges[MAIN]["geometry"], noise_wall(pbf), edges[SERVICE]["geometry"]]
    road, wall, service = map(crossing, lines)
    chunk = tif.parent / "world/instances_1_3.json"
    stems = []
    for idx, obj in enumerate(read(chunk)["instances"]):
        kind = obj["p"]
        if not kind.startswith("tree_") or kind in ("tree_floor", "tree_shrub"):
            continue
        x, y = origin["x"] + obj["e"], origin["y"] + obj["n"]
        if 777385 <= x < road and abs(y - NORTH) <= HALF_BAND:
            stems.append((x, y, idx, kind))
    if not stems:
        raise ValueError("UNVERIFIED: no stems in transect")
    tree, north, index, kind = max(stems)
    xs = [road, wall, service, tree]
    ids = [MAIN, f"OSM {WALL}", SERVICE, f"{chunk.stem}[{index}] {kind}"]
    data = dict(status=classify(*xs, observer=777450, target=777385),
                photo_pose="UNVERIFIED", crs="EPSG:2180", north=NORTH,
                half_band_m=HALF_BAND, stem_count=len(stems), stem_north=north,
                east_m=dict(zip(ids, xs)), west_from_main_m=[road-x for x in xs],
                sha256={str(p): digest(p) for p in (graph, pbf, tif, chunk)})
    (OUT / "section.json").write_text(json.dumps(data, indent=2), encoding="utf8")
    print(json.dumps(data, indent=2))

    # Look south along the service road, with the west side on camera right.
    axis = LineString(lines[2])
    def local(y):
        x = axis.intersection(LineString([(777385, y), (777450, y)])).x
        return [x-origin["x"], y-origin["y"], 200.0]

    camera = dict(id="b234-south", type="persp", kind="photo_match", seat="road",
                  pos=local(NORTH+15), look_at=local(NORTH-15), fov_deg=62,
                  note="WORKING_VALUE: service road control only, photo pose UNVERIFIED")
    cameras = dict(schema="truck-sim-pl/gate3-cameras/1", region=REGION.name, cameras=[camera])
    (OUT / "camera.json").write_text(json.dumps(cameras, indent=2), encoding="utf8")
    draw(tif, lines, stems, xs, ids, camera["pos"][0]+origin["x"])


def draw(tif, lines, stems, xs, ids, camera_x):
    import matplotlib.pyplot as plt
    import rasterio
    from rasterio.windows import from_bounds

    fig, ax = plt.subplots(figsize=(9.6, 7.6))
    fig.subplots_adjust(left=.1, right=.97, top=.88, bottom=.28)
    with rasterio.open(tif) as src:
        box = from_bounds(777385, 596414, 777450, 596457, src.transform)
        rgb = src.read([1, 2, 3], window=box).transpose(1, 2, 0)
    ax.imshow(rgb, extent=(777385, 777450, 596414, 596457))
    ax.set(xlim=(777385, 777450), ylim=(596414, 596457), ylabel="N [m]", xlabel="E [m]   •   EPSG:2180")
    ax.ticklabel_format(useOffset=False, style="plain")
    colors = ["#ffa824", "#ff52bb", "#39ddff", "#9dff53"]
    for coords, color in zip(lines, colors):
        ax.plot(*zip(*coords), color=color, lw=2)
    ax.axhspan(NORTH-HALF_BAND, NORTH+HALF_BAND, color="white", alpha=.13)
    for x, y, *_ in stems:
        ax.scatter(x, y, color=colors[-1], s=18, edgecolors="black", linewidths=.5)
    ax.annotate("", (777386, NORTH), (xs[0], NORTH), arrowprops=dict(color="white", arrowstyle="->"))
    ax.annotate("S", (xs[2], NORTH+2), (camera_x, NORTH+15), color="white",
                ha="center", arrowprops=dict(color="white", arrowstyle="->"))
    for i, (x, label, name, color) in enumerate(zip(xs, ids, ["DK8", "Ekran", "Serwisówka", "Pierwszy pień"], colors)):
        ax.text(x, NORTH, str(i+1), ha="center", va="center", bbox=dict(fc=color, boxstyle="circle"))
        fig.text(.12, .195-.038*i, f"{i+1}   {name}    {xs[0]-x:.2f} m    |    {label}", fontsize=11)
    fig.suptitle("B-234   •   Od osi DK8 na zachód   |   północ u góry\nS — kamera kontrolna, kierunek zdjęcia UNVERIFIED")
    fig.text(.12, .022, "GUGiK / © OpenStreetMap contributors / instancje świata   •   pas ±5 m (WORKING_VALUE)")
    fig.savefig(OUT / "plan.png", dpi=100)
    plt.close(fig)


if __name__ == "__main__":
    main()
