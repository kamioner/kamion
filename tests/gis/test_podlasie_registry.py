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
