from tools.worldgen.regions import REGIONS


def test_podlasie_first_twenty():
    cells = "104096 104095 105095 105094 105093 106093 106092 106091 106090 105090 " \
            "105089 104089 104088 104087 103087 103086 103085 102085 102084 102083"
    for card, cell in enumerate(cells.split(), 1):
        i, j = cell[:3], cell[3:]
        tile = REGIONS[f"podlaskie-{i}-{j}"]
        x = 776971 + (int(i) - 100) * 2048
        y = 595199 + (int(j) - 100) * 2048
        assert tile.bbox == (x, y, x + 2048, y + 2048)
        assert tile.origin == (x + 1024, y + 1024)
        assert tile.teryt_powiat == ("2002" if card < 16 else "2003")
        assert tile.teryt_powiat_extra == (("2002",) if card == 16 else ())


def test_podlasie_offline_coverage():
    from pyproj import Transformer
    from tools.worldgen.powiaty import powiaty_for_bbox, ring_bbox
    from tools.worldgen.regions import authored_sources

    transform = Transformer.from_crs(2180, 4326, always_xy=True)
    for k, tile in REGIONS.items():
        if not k.startswith("podlaskie-") or "osm_bbox_wgs84" not in authored_sources(k):
            continue
        assert powiaty_for_bbox(tile.bbox) == tile.powiaty
        left, bottom, right, top = authored_sources(k)["osm_bbox_wgs84"]
        x, y, u, v = transform.transform_bounds(*ring_bbox(tile.origin))
        assert left <= x and bottom <= y and right >= u and top >= v


def test_podlasie_cards_21_80():
    import csv
    from pathlib import Path

    plan = Path(__file__).parents[2] / "Data/Plans/podlasie-s25/cards21-80.csv"
    with plan.open(encoding="utf-8-sig") as stream:
        rows = list(csv.DictReader(stream))
    assert len({row["id"] for row in rows}) == len(rows) == 60
    for card, row in enumerate(rows, 21):
        tile = REGIONS[row["id"]]
        assert int(row["card"]) == card
        assert tile.status.endswith(f"karta {card})")
        assert tile.bbox == tuple(map(int, row["bbox"].split()))
        assert tile.origin == (tile.bbox[0] + 1024, tile.bbox[1] + 1024)
        expected = {34: ("2014", "1416"), 35: ("2014", "1416"), 76: ("1410", "2010")}
        assert tile.powiaty == expected.get(card, tuple(row["powiat"].split()))


def test_podlasie_offline_manifests_21_80():
    import csv
    import json
    from pathlib import Path

    data = Path(__file__).parents[2] / "Data"

    def manifest(name):
        return json.loads((data / "SourceManifests" / f"{name}.json").read_text("utf8"))

    with (data / "Plans/podlasie-s25/coverage.csv").open(encoding="utf-8-sig") as stream:
        rows = [r for r in csv.DictReader(stream) if 21 <= int(r["card"]) <= 80]
    assert len({r["id"] for r in rows}) == len(rows) == 60
    for card, row in enumerate(rows, 21):
        assert int(row["card"]) == card and row["adr"] == f"{385 + card:04}"
        tile = REGIONS[row["id"]]
        assert tile.status.endswith(f"karta {card})")
        assert row["counties"].split() == list(tile.powiaty)
        assert row["missing_nmt"] == row["missing_orto"] == "0"
        assert int(row["nodes"]) == (2048 + 64 + 1) ** 2
        assert int(row["pixels"]) == (2048 * 4) ** 2
        index = manifest(f"{tile.id}.gugik-availability")
        for product in ("NMT", "ORTO"):
            records = manifest(index["datasets"][product])["files"]
            assert records == index["products"][product]
            assert len(records) == int(row[product.lower()])
            for f in records:
                assert len(f["sha256"]) == 64 and f["size_bytes"] > 0
                if product == "NMT":
                    assert f["uklad_h"] == "PL-EVRF2007-NH" and f["char_przestrz"] == "1.00 m"
                else:
                    assert f["kolor"] == "RGB" and f["piksel"] == "0.25"


def test_podlasie_cards_81_160():
    import csv
    from pathlib import Path

    plan = Path(__file__).parents[2] / "Data/Plans/podlasie-s25/cards81-160.csv"
    with plan.open(encoding="utf-8-sig") as stream:
        rows = list(csv.DictReader(stream))
    assert len({r["id"] for r in rows}) == len(rows) == 80
    additional = {107: ("2805",), 110: ("2805",), 136: ("1426",)}
    for card, row in enumerate(rows, 81):
        tile = REGIONS[row["id"]]
        assert int(row["card"]) == card and tile.status.endswith(f"karta {card})")
        assert tile.bbox == tuple(map(int, row["bbox"].split()))
        assert tile.origin == (tile.bbox[0] + 1024, tile.bbox[1] + 1024)
        assert tile.powiaty == tuple(row["powiat"].split()) + additional.get(card, ())


def test_podlasie_cards_161_260():
    import csv
    from pathlib import Path

    plan = Path(__file__).parents[2] / "Data/Plans/podlasie-s25/cards161-260.csv"
    with plan.open(encoding="utf-8-sig") as stream:
        rows = list(csv.DictReader(stream))
    assert len({r["id"] for r in rows}) == len(rows) == 100
    additional = {252: ("2805", "2004")}
    for card, row in enumerate(rows, 161):
        tile = REGIONS[row["id"]]
        assert int(row["card"]) == card and tile.status.endswith(f"karta {card})")
        assert tile.bbox == tuple(map(int, row["bbox"].split()))
        assert tile.origin == (tile.bbox[0] + 1024, tile.bbox[1] + 1024)
        assert tile.powiaty == additional.get(card, tuple(row["powiat"].split()))
