"""B-209. Pasy widoczne na orto GUGiK 2024, bez odbioru wjazdu ani doku."""
import csv
import json
from pathlib import Path

import pytest
from shapely.geometry import LineString, Point

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json"
PLAN = ROOT / "Data/Plans/d67-etap5"
FOOD, STORE = "n12544025166", "w1246216306"

# EPSG:2180, ręczny odczyt 0,25 m/px. Odcinki i półszerokości WORKING_VALUE.
# N-34-107-A-b-3-3 (FOOD) i N-34-95-C-c-4-4 (STORE: otwarta brama NW ~10 m przy w151082706,
# zaktualizowano z punktu wewnętrznego placu 61,40 m od osi; zob. artifacts/helium-oferty-place2-s25).
STRIPS = {
    FOOD: LineString([(776271, 607048.5), (776308.5, 607048.5)]).buffer(2.75, cap_style=2),
    STORE: LineString([(772574.0, 616254.0), (772588.0, 616260.0)]).buffer(3.0, cap_style=2),
}


def jobs():
    trips = json.loads(CATALOG.read_text(encoding="utf-8"))["trips"]
    return [next(t for t in trips if t["id"] == "etap5-" + d) for d in ("tam", "powrot")]


def check_job(job, reverse):
    assert job["stage"] == 5 and job["cargoPreset"] == "Cargo24t"
    assert job["surveyAccepted"] is False
    endpoints = (STORE, FOOD) if reverse else (FOOD, STORE)
    for key, osm in zip(("pickup", "goal"), endpoints):
        assert job[key + "Osm"] == osm
        assert STRIPS[osm].contains(Point(job[key + "X"], job[key + "Y"])), "poza placem"

    tiles = [f"dk8-korycin-{i:02}" for i in range(3, 11)]
    with (PLAN / "szwy.csv").open(encoding="utf-8-sig") as file:
        seams = {(a, b): tuple(map(float, xy.split())) for a, b, xy, _ in csv.reader(file)
                 if a in tiles and b in tiles}
    sides = "NWNNNNW"
    if reverse:
        tiles.reverse()
        sides = sides[::-1].translate(str.maketrans("NW", "SE"))
    assert job["tiles"] == tiles and job["goalTile"] == tiles[-1]
    assert len(job["joins"]) == len(sides)
    for join, a, b, side in zip(job["joins"], tiles, tiles[1:], sides):
        assert (join["from"], join["to"], join["side"]) == (a, b, side), "kierunek"
        assert (join["x"], join["y"]) == seams[(b, a) if reverse else (a, b)]


def test_dk8_round_trip():
    outbound, inbound = jobs()
    check_job(outbound, False)
    check_job(inbound, True)
    for a, b in (("pickup", "goal"), ("goal", "pickup")):
        for axis in "XY":
            assert outbound[a + axis] == inbound[b + axis]


@pytest.mark.parametrize("reverse", [False, True])
def test_reject_building_and_wrong_direction(reverse):
    job = jobs()[reverse]
    job["goalX"], job["goalY"] = (776277.32, 607072.65) if reverse else (772653, 616221)
    with pytest.raises(AssertionError, match="poza placem"):
        check_job(job, reverse)
    job = jobs()[reverse]
    job["joins"][0]["side"] = "W" if reverse else "S"
    with pytest.raises(AssertionError, match="kierunek"):
        check_job(job, reverse)
