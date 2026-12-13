# Białystok • plan 2 • baza 8fd142d30
**Nie zlecać nowych ID.** Plan 1 pokrywa całą gminę 2061011. W tej gałęzi brakuje pięciu YAML spośród 25 zleceń. Każde z pięciu ma już sources.authored.json.
Spośród 213 definicji 36 przecina PRG powierzchniowo. Unia bbox w EPSG:2180 pokrywa 89,995993 z 102,178559 km². Luka 12,182566 km² po uwzględnieniu rezerwacji spada do 0 m² (41 pól). To prognoza geometryczna. Stan produktów i przejezdność pozostają UNVERIFIED.
[Mapa na drogach OSM](mapa-pokrycia.png) • [bbox](pola.csv) • [karty kontynuacji](zadania/) • [osiedla](osiedla.csv) • [ulice](ulice.csv)
## Kolejność odbioru według wspólnych boków
1. [Antoniuk](zadania/bialystok-antoniuk.md) i 2. [Piaski](zadania/bialystok-piaski.md) mają po czterech sąsiadów z YAML, po 4,194304 km² luki i odpowiednio 80 i 98 nazw. Zacząć od szwów z Bemą i Sienkiewicza.
3. [Dojlidy Górne](zadania/bialystok-dojlidy-gorne.md) mają trzy gotowe definicje sąsiednie, 3,305619 km² i 69 nazw. Następnie 4. [Dojlidy–Solniczki](zadania/bialystok-dojlidy-solniczki.md) przez ich południowy bok, 0,483804 km² i 4 nazwy.
5. [Starosielce–Klepacze](zadania/bialystok-starosielce-klepacze.md) można odebrać niezależnie od północy i wschodu. W PRG tylko 4535 m² i jedna nazwa. Wszystkie 14 par route_links to kandydaci UNVERIFIED.
## Co obejmuje luka
Części 16 z 29 osiedli OSM, w tym 1,302409 z 1,303305 km² Piasków. Granice osiedli nie przypisują 561,23 m² luki przy granicy PRG. Zachowano obrys GUGiK. Osmium pominęło wadliwą geometrię 26730615 w regionalnym PBF.
Z 1249 nazw dróg OSM w mieście 153 wypadają w całości w luce, kolejne 92 częściowo. Najwięcej metrów osi brakuje na Zwierzynieckiej, Antoniuku Fabrycznym i Alei Solidarności. Sumujemy nazwane linie highway klas z plan.py, w tym oddzielne jezdnie, drogi serwisowe i piesze. Nazwa może wystąpić w kilku polach.
Źródło danych granicznych GUGiK, Państwowy Rejestr Granic. Drogi i osiedla © OpenStreetMap contributors, ODbL 1.0, Geofabrik podlaskie-261108. [Pochodzenie i licencje](../codex-bialystok-plan-s25/WYNIKI.md) • [SHA i pomiar](pomiar.txt).
## Weryfikacja i integracja
Odtworzenie z katalogu repo przez cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-bialystok-plan2-s25/plan.py na bazie audytu. Asercje sprawdzają bbox, domknięcie i sąsiadów. Obejrzano PNG 960 × 800. Bez budowy kafli, Unity i VQA High clear/overcast. Te kontrole pozostają na etap odbioru scen.
**[GIS](pytest-budzety.log) — 76 passed, 1 failed.** test_typology_0238.py:524 mierzy 1,37 m dla 57 969 budynków wobec BASE_M 1,50 m, różnica 0,13 m przekracza próg 0,10 m. Brak zmian Data, tools i tests względem bazy. Nie korygowano kalibracji ani progu.
Lider powinien sprawdzić aktualne YAML pięciu ID przed przydziałem, odebrać brakujące wyniki i osobno zweryfikować kalibrację typologii. Przegląd zmian przez git diff 8fd142d30..codex-bialystok-plan2-s25 -- artifacts/codex-bialystok-plan2-s25
