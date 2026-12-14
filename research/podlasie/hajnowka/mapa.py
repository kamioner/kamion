import osmium as os
from PIL import Image, ImageDraw, ImageFont
from pathlib import Path

nodes = {}
records = []
for z in os.FileProcessor(
    "Data/raw/osm/podlaskie-261108.osm.pbf", os.osm.NODE | os.osm.WAY
):
    if z.is_node():
        if not (23.48 < z.lon < 23.65 and 52.69 < z.lat < 52.79):
            continue
        nodes[z.id] = (z.lon, z.lat)
        if not z.tags:
            continue
        pts = [nodes[z.id]]
    else:
        if not z.nodes or z.nodes[0].ref not in nodes:
            continue
        pts = [nodes[n.ref] for n in z.nodes if n.ref in nodes]
    records.append((z.type_str() + str(z.id), dict(z.tags), pts))


m = Image.new("RGB", (960, 900), "#f5f3ed")
g = ImageDraw.Draw(m)


def label(x, y, s, size=16, c="#163346"):
    g.text(
        (x, y),
        s,
        font=ImageFont.truetype("arial.ttf", size),
        fill=c,
        stroke_width=2,
        stroke_fill="#f5f3ed",
    )


def xy(pt):
    return round(408 + (pt[0] - 23.582) * 10300), round(444 - (pt[1] - 52.74) * 17000)


layers = []
for i, t, p in records:
    q = list(map(xy, p))
    if len(q) < 2:
        continue
    land = t.get("landuse")
    if land in ("forest", "industrial") or t.get("natural") == "wood":
        g.polygon(q, "#dbc9b8" if land == "industrial" else "#c6dec3")
    if "building" in t:
        layers.append((0, q, "#c7c4bf", 0))
    if t.get("railway") == "rail":
        layers.append((2, q, "#78747b", 2))
    if t.get("highway") in (
        "residential",
        "service",
        "tertiary",
        "secondary",
        "unclassified",
        "secondary_link",
        "living_street",
    ):
        ref = t.get("ref")
        col = {"685": "#a44b08", "689": "#11689c", "685;689": "#723ea4"}.get(ref)
        if t.get("name") in ("Górna", "Wrzosowa"):
            col = "#01806f"
        if t.get("hgv") == "no":
            col = "#ee0037"
        layers.append((3 if col else 1, q, col or "#acb8bb", 5 if col else 1))
for _, q, c, w in sorted(layers, key=lambda x: x[0]):
    if w:
        g.line(q, c, w)
    else:
        g.polygon(q, c)
for i, t, p in records:
    k = {
        "w145421882": "A",
        "w453421209": "B",
        "w174547582": "C",
        "w185716144": "D",
        "w453116968": "E",
    }.get(i)
    if k or i in ["n295552954", "n1410821711", "n1410821733"]:
        x, y = xy(p[0])
        g.ellipse((x - 11, y - 11, x + 11, y + 11), "#183649" if k else "#65635f")
        g.text(
            (x, y),
            k or "P",
            font=ImageFont.truetype("arialbd.ttf", 14),
            anchor="mm",
            fill="white",
        )
for x, y, s in [
    (22, 310, "Bielsk Podlaski"),
    (444, 21, "Narew"),
    (230, 823, "Kleszczele"),
    (651, 697, "Białowieża"),
    (190, 457, "Górna"),
    (235, 721, "Wrzosowa"),
    (438, 404, "3 Maja"),
    (516, 503, "Zina"),
    (300, 342, "Bielska"),
]:
    label(x, y, s)
g.rectangle((702, 18, 944, 348), "#f5f3ed")
label(715, 26, "HAJNÓWKA   ↑ N", 23)
for j, (s, c) in enumerate(
    zip(
        [
            "DW685",
            "DW689",
            "Wspólny przebieg",
            "Obwodnica płd.-zach.",
            "Zakaz HGV",
            "Kolej",
            "Teren przemysłowy",
        ],
        ["#a44b08", "#11689c", "#723ea4", "#01806f", "#ee0037", "#78747b", "#dbc9b8"],
    )
):
    y = 70 + j * 25
    g.line((720, y, 748, y), c, 6)
    label(758, y - 9, s)
for j, s in enumerate(
    [
        "A  Węgiel       B  Skład",
        "C  Mleczarnia   D  Zioła",
        "E  Maszyny",
        "P  Paliwa · TIR nieustalone",
    ]
):
    label(717, 247 + j * 23, s)
label(
    15,
    870,
    "© OpenStreetMap contributors  ·  openstreetmap.org/copyright  ·  ODbL  ·  podlaskie-261108  ·  schemat",
    15,
)
m.save(Path(__file__).with_name("mapa.png"))
