"""Materialize one independent work order per missing product set."""
import csv
from collections import defaultdict
import sys
from pathlib import Path

from pokrycie import OUT, read_json

sys.path.insert(0, str(Path("tools/worldgen").resolve()))
from powiaty import powiaty_for_bbox

EXISTING_JOBS = {
    "dw676-suprasl-01": "Od Wygody do kolejnego pola DW676. Sprawdź obie jezdnie i rondo turbinowe 513377576 zgodnie z planem etapu 4.",
    "dw676-suprasl-02": "Kontynuuj DW676 między Jaroszówką a Ogrodniczkami. Potwierdź przejezdność pary szwów W/E, w tym przecięcia łącznic.",
    "dw676-suprasl-03": "Kontynuuj DW676 w okolicach Karakul. Szew wschodni należy też do etapu 4 poza miastem.",
}


def road_summary(roads):
    totals = defaultdict(int)
    for way in roads:
        totals[(way["name"] or way.get("ref") or f'way {way["way"]}')] += way["metres"]
    return ", ".join(sorted(totals, key=lambda n: (-totals[n], n))[:7])


def way_seams(roads, axis, coordinate):
    hits = []
    for way in roads:
        for point in way["seams"]:
            if abs(point[axis] - coordinate) <= 0.02:
                label = way["name"] or way["ref"] or way["class"]
                hits.append((point[1-axis], f'{label} [{way["way"]}] ({point[0]:.2f}, {point[1]:.2f})'))
    return ", ".join(value for _, value in sorted(set(hits)))


def task(row, order, inventory, names):
    rid = row["region"]
    x, y = int(row["i"]), int(row["j"])
    cell = inventory[(x, y)]
    xmin, ymin, xmax, ymax = cell["bbox"]
    ox, oy = (xmin + xmax) // 2, (ymin + ymax) // 2
    counties = list(powiaty_for_bbox(cell["bbox"]))
    primary = "2061"
    assert primary in counties
    extra = ", ".join(f"`{code}`" for code in counties if code != primary) or "brak"
    existing = rid in EXISTING_JOBS
    title = f"# {rid} — {'uzupełnienie definicji DW676' if existing else 'nowy kafel Białegostoku'}"
    shift = f"Zlecenie etapu 4. Lider powinien przypisać jednego wykonawcę także w kolejce DW676." if existing else f"Nowy kafel nr {order} na mapie. Fala miejska {row['etap']}."
    seams = []
    for side, offset, axis, value in (
        ("N", (0, 1), 1, ymax), ("E", (1, 0), 0, xmax),
        ("S", (0, -1), 1, ymin), ("W", (-1, 0), 0, xmin),
    ):
        neighbour = names.get((x + offset[0], y + offset[1]), "poza zakresem obecnego planu")
        crossings = way_seams(cell["roads"], axis, value) or "brak głównych osi w inwentaryzacji. Sprawdź drogi niższych klas"
        seams.append(f"| {side} / {value} | {neighbour} | {crossings} |")
    table = "\n".join(seams)
    roads = road_summary(cell["roads"]) or "brak dróg z klas motorway–tertiary w tym polu"
    minor = cell["minor_way_count"]
    leading = road_summary(cell["longest_minor_ways"]) or "brak w wycinku"
    industrial = [r for r in cell["landuse"] if r["landuse"] == "industrial"][:3]
    sites = ", ".join(f'way {r["way"]} (~{r["m2"]} m² w polu, punkt {r["point"][0]:.0f}/{r["point"][1]:.0f})' for r in industrial)
    site_line = f"Kandydaci OSM **UNVERIFIED** do przejazdu i fikcyjnego zlecenia: {sites}." if sites else "Działka pod zlecenie UNVERIFIED. Priorytetem jest przejazd lub teren kontekstowy."
    return f"""{title}

{shift} {row['cel']}

- Pole `({x},{y})` na siatce 2048 m. EPSG:2180 bbox `[{xmin}, {ymin}, {xmax}, {ymax}]`. Kotwica `[{ox}, {oy}]`, Z z NMT w PL-EVRF2007-NH.
- Powiat podstawowy `{primary}`, dodatkowe {extra}. Przecięcie z PRG {cell['city_km2']:.6f} km². Generuj cały prostokąt, zachowując połączenia dróg poza granicą miasta.
- Główne osie z przypiętego PBF: {roads}. Dodatkowe waye klas drogowych w całym polu: {minor} (najdłuższe: {leading}).
- {site_line} Wjazd ciężarówki, promień skrętu i ograniczenia udokumentuj po porównaniu grafu, aktualnych otwartych danych i ortofoto. Marka w grze jest fikcyjna.

## Punkty szwu do kontroli

Współrzędne E/N mierzone na OSM przed budową. Way ID i punkty pomogą wybrać węzły kontrolne oraz porównać obie jezdnie. Założenie o przejeździe pozostaje UNVERIFIED do czasu odbioru.

| Bok / linia [m] | Sąsiad | Przecięcia głównych osi (E, N) |
|---|---|---|
{table}

## Wykonanie

1. Ustaw `$rid = '{rid}'`. Pracuj w osobnym worktree od bazy przekazanej przez lidera. Przeczytaj `CLAUDE.md`, `docs/owner/AGENT-RULES.md`, `docs/06*` i [PRZEPIS.md](../PRZEPIS.md). Lider zapewnia rejestr oraz prywatny staging i przydziela numer ADR. Wspólne manifesty źródeł i pliki konfiguracji są po stronie lidera.
2. {'Użyj komend offline dla Data/Plans/d67-etap4 i skontroluj arkusze na obu szwach.' if existing else 'Wykonaj ingest z manifestem → build_region. Jeżeli lider dostarczy zaakceptowany indeks, wybierz offline-index z jego planem.'} Zapisz pin NMT, `route_endpoints.json` i punkty QA. Wybierz przebieg od szwu po legalnym i przejezdnym ciągu z priorytetu powyżej, potem uruchom `--check-route`.
3. Uruchom `build_world --context --refresh-restrictions` i `export-route` z recepty pod slotem heavy. Uruchom zestaw pomiarów GIS i cztery testy budżetowe. Kolejne testy GIS oraz szwy z dostępnymi sąsiadami są bramką przekazania. Obejrzyj zestawienia ortofoto z geometrią. Gdy zabraknie legalnego połączenia dla trasy kontrolnej, użyj procedury kafla kontekstowego z recepty i oddaj konkretny log błędu do lidera.
4. W opcjonalnym imporcie Win64 weź slot heavy, sprawdź PHONE_RUN, wykonaj VQA High clear/overcast przed i po tam, gdzie istnieje scena bazowa, i obejrzyj PNG. Gdy oddajesz wynik offline, oznacz import i VQA Unity jako oczekujące na odbiór lidera. Polecenia wykonuj na pierwszym planie. WIP i wpis STATUS.md z następną komendą po każdym etapie.

## Pliki i kryterium odbioru

- `Data/regions/{rid}/` (użyj pisowni śledzonej przez Git), w tym `region.yaml`, graf, teren, budynki, ortho, manifest, trasa, restrictions, authored overrides i `generated/` tego kafla.
- Zatwierdź dozwolone manifesty per kafel: `Data/SourceManifests/*{rid}*.json`. Opcjonalne KNAV/KRTG i ich .meta wyłącznie dla tego ID w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Zmień wyłącznie własny `STATUS.md` oraz ADR `docs/adr/<numer-od-lidera>-kafel-{rid}.md`.
- Poza Gitem: dostarcz `Data/raw/derived/{rid}/`, a po opcjonalnym imporcie `game/Assets/_Generated/World/{rid}/`. Dowody w `artifacts/{rid}/` obejmują sumy SHA, polecenia, czasy i rozmiary, logi testów i raporty szwów. Wspólne katalogi, build_regions, route_links i tile_graph integruje lider.
- Odbiór offline: zgodne bbox i SHA, raster 8192², pełna heightmapa 2049², 64 chunki na tier, skuteczny eksport trasy, brak kolizji na trasie, cztery testy budżetowe zielone, wyniki GIS i szwów z listą wyjątków bazowych. Wynik kontekstowy wymaga zatwierdzenia przez lidera. Odbiór po imporcie: dowód Win64 i przejazd na dostępnych szwach, zgodnie z receptą.
"""


def main():
    coverage = read_json(OUT / "pokrycie.json")
    inventory = {tuple(c["ij"]): c for c in read_json(OUT / "osm-inwentaryzacja.json")["cells"]}
    with (OUT / "plan.csv").open(encoding="utf-8-sig", newline="") as stream:
        plan = list(csv.DictReader(stream))
    names = {}
    registered = set()
    with (OUT / "bounds.csv").open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            registered.add(row["region"])
            if row["grid"]:
                i, j = row["grid"].strip("()").split(",")
                names.setdefault((int(i), int(j)), row["region"])
    for row in plan:
        key = (int(row["i"]), int(row["j"]))
        assert key not in names and row["region"] not in registered
        names[key] = row["region"]
    assert set(EXISTING_JOBS) == set(coverage["definition_only_city"])
    for cell in coverage["cells"]:
        if tuple(cell["ij"]) in inventory and cell["existing"]:
            rid = cell["existing"][0]
            x, y = cell["ij"]
            plan.append(dict(i=x, j=y, region=rid, etap="DW676", cel=EXISTING_JOBS[rid]))
    keys = {(int(row["i"]), int(row["j"])) for row in plan}
    assert keys == set(inventory)
    assert len({row["region"] for row in plan}) == len(keys) == len(plan)
    dest = OUT / "zadania"
    dest.mkdir(exist_ok=True)
    for rank, row in enumerate(plan, 1):
        (dest / f'{row["region"]}.md').write_text(task(row, rank, inventory, names), encoding="utf-8")


if __name__ == "__main__":
    main()
