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

