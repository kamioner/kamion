# B-994 — PASS offline, codex-b994-s25

Proponowany wiersz dla lidera

| B-994 | P2 | Gotowe offline | Montaż sprawdza SHA-256 dopasowanej referencji Mapillary. Podmiana, brak lub zły format skrótu dają kod 1 i dwa panele z adnotacją. Druga kamera bez zmian. 260 testów zaliczonych. |

Zmiany w scripts/map-audit-sheets.py, tests/scripts/test_map_audit_sheets.py i STATUS.md. Commit implementacji 3d99e85c5. Odczyt jednokrotny, dekoder i SHA-256 używają tych samych bajtów. Przy rozbieżności [stderr](po/High-clear/montaz/podmiana/stderr.txt) zawiera kamerę, ID zdjęcia, ścieżkę i oba skróty.

Źródła — [runda 306](../codex-backlog-r306-s25/WYNIKI.md), ADR 0103, tools/refs/mapillary_fetch.py. Sonda z rundy 306 ograniczona do montażu, archiwalne PNG vegetation-r3/before i syntetyczne ortofoto oraz JPEG. [Przed](przed/pomiary.json) i [po](po/pomiary.json).

W obu pogodach kontrola 2/2 zgodnych zdjęć daje kod 0 i dwa montaże po trzy panele. Po podmianie 1/2 zgodnych, w obu kolejnościach kod 0 → 1, podpisane referencje 2 → 1. JPEG g3b-eye-s1482 identyczny według SHA-256 we wszystkich sześciu porównaniach. Obejrzano g3a-eye-s0262 po podmianie, u góry przed poprawką, u dołu po niej. Szare pole to wyrównanie szerokości plansz.

![High clear](clear.png)
![High overcast](overcast.png)

[183 testy montażu](test.log), w tym brak i błędny format SHA-256, konflikty, brak dopasowania, ujęcia z góry, odczyt i kolizje. [77 testów GIS](gis.log) z test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge. Uruchomiono przez wgpy.cmd.

Po publikacji #12 lider może scalić gałąź poleceniem git merge codex-b994-s25. Unity i generowania świata nie uruchamiano. Kafle do odświeżenia — brak. Przy odbiorze sprawdzić PHONE_RUN, zająć slot heavy, uruchomić pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier High -Lighting clear oraz overcast w osobnych katalogach na istniejącym imporcie, obejrzeć PNG obu kamer i zwolnić slot. Powtórzyć montaż na kopii danych z dopasowaniem przed i po podmianie JPEG, porównać podpisy i skrót niezależnego montażu.
