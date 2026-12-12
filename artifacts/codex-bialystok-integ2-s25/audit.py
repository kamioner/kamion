"""Uruchom przez wgpy.cmd, podając katalog zawierający seams.json."""
import csv
import json
import sys
from pathlib import Path

out = Path(sys.argv[1])
here = Path(__file__).parent
root = here.parents[1]
read = lambda p: json.loads(p.read_text(encoding="utf-8"))
city = read(root / "Data/build_regions.bialystok-full.json")
report = read(out / "seams.json")["main"]
pairs = {frozenset((s["a"], s["b"])): s for s in report["seams"]}
with (root / "Data/Streaming/route_links.bialystok-candidates.csv").open(encoding="utf-8") as f:
    planned = {frozenset((r["tile"], r["neighbor"])) for r in csv.DictReader(f)}
adr = dict(zip("industrial-c maczka kleeberga knyszynska dojlidy porosly krywlany wygoda bojary mickiewicza".split(),
               "0146 0203 0206 0208 0166 0292 0314 0290 0290 0290".split()))
external = dict(zip("skorupy sienkiewicza bema bagnowka pieczurki-grabowka".split(), "0361 0364 0365 0368 0373".split()))
external.update({"bacieczki-polnoc": "0374", "dojlidy-izabelin": "0377", "dojlidy-stoczni": "0371"})
issues = {
    "bacieczki-polnoc": "Sprawdź zapory i brak trafienia GLB dla w707108023 przy Kleeberga.",
    "dojlidy-izabelin": "Sprawdź wysokość i pobocze w977514050 od strony Dojlid.",
    "dojlidy-stoczni": "Porównaj GLB obu stron południowego szwu z Zabłudowską.",
    "bojary": "Uzgodnij krawężniki i szerokość asfaltu z Pieczurkami.",
    "wygoda": "Uzgodnij prawą krawędź asfaltu i pobocze z DW676-01.",
    "porosly": "Zweryfikuj filtr drogi serwisowej przy Starosielcach Zachód.",
    "bagnowka": "Sprawdź wlot Brzechwy i oba przecięcia ronda na południu.",
    "sienkiewicza": "Wstrzymaj import do rozwiązania ostatniej pary zapór.",
    "bema": "Zweryfikuj HGV i wybierz legalny plac. Odrzuć w210298223 (access=no).",
    "skorupy": "Powtórz kontrolę punktów granicznych po dołączeniu sąsiadów.",
    "pieczurki-grabowka": "Sprawdź zgodność z Pieczurkami po dołączeniu obu grafów.",
    "krywlany-olmonty": "Wyjaśnij kolizję dachu z jezdnią i powtórz obie trasy.",
    "zawady-zachod": "Wyjaśnij próbkę trasy bez podłoża po korekcie zapór.",
    "dojlidy-zabludowska": "Sprawdź dwa zachodnie wyjścia oddalone o 0,453 m.",
    "dojlidy-kolonia": "Sprawdź połączenia i zapory po dołączeniu brakujących sąsiadów.",
    "bacieczki-lence": "Porównaj pięć południowych przecięć z Bacieczkami Północ.",
    "bagnowka-sowlany": "Sprawdź oba kierunki na osiach 81710303 i 305071598.",
    "starosielce-zachod": "Uzgodnij filtr Porosłów i różnicę NMT z DW669 zgodnie z ADR 0369.",
    "pieczurki": "Uzgodnij przekrój z Bojarami po obu stronach pasa dzielącego.",
}
rows = []
cards = here / "zadania"
cards.mkdir(exist_ok=True)
for path in sorted((root / "Data/Regions").glob("bialystok-*")):
    rid = path.name
    name = rid.removeprefix("bialystok-")
    doc = next((root / "docs/adr").glob(f"????-kafel-{rid}.md"), None)
    ref = doc.name[:4] if doc else adr.get(name, external.get(name, "brak"))
    if name in external and not doc:
        ref += " (raport)"
    active = rid in city["regions"]
    assert active or rid in city["candidates"]
    graph = (path / "roads.graph.json").exists()
    manifest = (path / "generated/world_manifest.json").exists()
    route = path / "route_start.json"
    length = "—"
    if route.exists():
        r = read(route)
        assert r["region"] == rid and r["length_m"] > 0 and len(r["points_en"]) > 1
        length = f'{r["length_m"]:.2f}'
    data = "graf + manifest" if manifest else "graf" if graph else "pin"
    missing = sorted(next(iter(p - {rid})) for p in planned - pairs.keys() if rid in p)
    checked = [s for p,s in pairs.items() if rid in p]
    fails = sum(s["fail"] for s in checked)
    status = ("brak szwów" if fails else "gotowy") if active else (
        "niedostępny" if not manifest else "brak szwów" if missing or fails or not checked else "brak Win64")
    sources = [k for k in (rid, f"tile-{rid}-s25") if any(
        (base / k / "WYNIKI.md").exists() for base in (out.parent, here.parent))]
    note = issues.get(name, "Brak produktów w bazie." if not graph else "—")
    if not active and not manifest:
        note = ("Odzyskaj manifest i sprawdź SHA produktów. " if graph else
                "Dołącz produkty ekipy. " if sources else "Uzupełnij dane, graf, trasę i manifest. ") + note
    rows.append(f'|{rid}|{data}|{length}|{ref}|{"tak" if active else "nie"}|{len(checked)}/{fails}/{len(missing)}|{status}|{note} {", ".join(sources)}|')
    if active and not fails:
        continue
    details = [f"# {rid} — {status}", f"Stan w 9acf8fff9 — {data}, trasa [m] {length}, ADR {ref}. {note}"]
    details.extend(f"Przeczytaj artifacts/{k}/WYNIKI.md." for k in sources)
    neighbors = set(missing)
    for s in checked:
        other = s["b"] if rid == s["a"] else s["a"]
        neighbors.add(other)
        for road in s["roads"]:
            errors = [r["param"] for r in road["rows"] if r["status"] == "FAIL"]
            if errors:
                details.append(f'- {other}, w{road["osm_way"]} — ' + ", ".join(errors))
    if missing:
        details.append("Do pomiaru po pozyskaniu grafów — " + ", ".join(missing))
    details.append("Pracuj we własnym worktree. Uzgodnij poprawki z sąsiadem, zapisz wyjątki jako authored_overrides. Pliki wspólne zostaw integratorowi.")
    details.append(r"Po uzupełnieniu grafów uruchom pod slotem heavy" + "\n\n```powershell\n" +
        r"cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles " +
        ",".join([rid,*sorted(neighbors)]) + " --md szwy.md\n```")
    details.append("Odbiór wymaga wyjaśnienia każdego FAIL i N/D na trasie, kontroli pasów, zapór i podłoża w obu kierunkach, zielonych budżetów GIS, obu scen, przejazdu Win64 i porównania PNG High clear/overcast przed i po. Zapisz logi, SHA produktów i WYNIKI.md.")
    (cards / f"{rid}.md").write_text("\n\n".join(details)+"\n", encoding="utf-8")
(here / "tabela.md").write_text("|Kafel|Dane|Trasa m|ADR|Aktywny|Pary / FAIL / bez pomiaru|Stan|Braki i źródła WYNIKI|\n|---|---|---:|---|---|---|---|---|\n"+"\n".join(rows)+"\n", encoding="utf-8")
print(len(rows), len(planned), len(planned - pairs.keys()), len(list(cards.glob("*.md"))))
