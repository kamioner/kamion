# Białystok 1:1 — plan pokrycia całego miasta

**Do dostarczenia jest 25 kafli.** 22 wymagają nowych ID `bialystok-*`, a trzy DW676 mają w repo same definicje i dostaną produkty w etapie 4. Po realizacji planu 41 kafli pokryje geometrię całego miasta. Stan bazowy to `8166da8af`, gałąź zadania `codex-bialystok-plan-s25`.

## Pomiar przed i po

| Stan | Pola przecinające PRG | Powierzchnia pokryta | Luka |
|---|---:|---:|---:|
| Produkty dostępne w odczytanym cache | 16 | 52,337354 km² (51,22%) | 49,841205 km² |
| Wszystkie definicje w bazie, wraz z trzema DW676 | 19 | 55,277029 km² (54,10%) | 46,901530 km² |
| Po wykonaniu i włączeniu 22 nowych pól oraz trzech DW676 | 41 | 102,178559 km² (100%) | 0 km² |

Odczytano 196 definicji Git. Wszystkie 81 par z `ortho.json` ma zgodny bbox, a 115 definicji nie ma jeszcze takiego pliku. Z 19 pól przecinających miasto 16 ma ortho, trasę i komplet 64 GLB na tier w dostępnym cache. Trzy definicje DW676 dają dodatkowe 2,939675 km². Pokrycie liczone jest jako powierzchnia przecięcia geometrii PRG z unią prostokątów. To pomiar planu i lokalnych produktów. Włączenie do konkretnego playera i przejezdność wymagają osobnego odbioru.

Siatka ADR 0203 ma początek w SW regionu C `(776971, 595199)`, krok 2048 m i środek kafla jako kotwicę. Przecięcie 22 nowych prostokątów ze wszystkimi 196 istniejącymi wynosi 0 m², a po dodaniu 22 pól geometryczna luka w granicy miasta wynosi 0 m². Uwzględniono także małe wąsy PRG, np. Klepacze **4535 m²** i Leńce **9646 m²**. Na mniejszych polach zachowujemy ciągłość terenu, a trasę ciężarówki wyznaczamy na legalnym, skomunikowanym odcinku tam, gdzie jest dostępny. Nazwy nowych regionów i kolejność są propozycją redakcyjną opartą na lokalizacji oraz drogach, w tym dla pól przecinających obszary podmiejskie.

## Źródła i dowody

- Granica gminy miejskiej **TERYT 2061011**, PRG GUGiK, `GranicaGminy`, wersja obiektu `20261103T151618`. GeoJSON WGS84 lon/lat przeliczono do EPSG:2180. Pomiar 102,178559 km² z geometrii i atrybut PRG 10 213 ha to różne wartości odczytane z tego samego obiektu. GUGiK udostępnia dane PRG bezpłatnie do dowolnego wykorzystania. Atrybucja: **Źródło danych: GUGiK, Państwowy Rejestr Granic**. SHA-256 `daffc6b1b782e38fddfc1d2f02c3ce9315e7b4d146f69a3333ef625a957a3a2b`. [Obiekt PRG Białystok](https://ogcapi.geoportal.gov.pl/res/ims/maps/PRG/apiFeatures/collections/GranicaGminy/items/ID-9c3ad9fb-2505-4de5-8f01-d68f671e3732?f=html), [warunki udostępnienia PRG](https://www.geoportal.gov.pl/pl/dane/panstwowy-rejestr-granic-prg/).
- Inwentaryzacja dróg i działek z przypiętego wycinka Geofabrik `podlaskie-261108.osm.pbf`, SHA-256 `0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d`. **© OpenStreetMap contributors, ODbL 1.0**. Punkty przecięć osi i lokalizacje zakładów w [inwentaryzacji](osm-inwentaryzacja.json) służą do przygotowania QA. Przejazdy, aktualność ograniczeń i przydatność placów pozostają UNVERIFIED. [OpenStreetMap — prawa autorskie](https://www.openstreetmap.org/copyright).
- [Mapa PNG](mapa-pokrycia.png) obejrzana w rozdzielczości 960 × 960. [Bounds 196 regionów](bounds.csv), [pola i powierzchnie](pokrycie.json), [stan produktów 19 pól](stan-produktow.csv), [skolejkowane nowe pola](plan.csv), [przepis i komendy](PRZEPIS.md) oraz [25 plików zadań](zadania/).
- Cztery wymagane pliki GIS **77 passed w 76,53 s**, bez zmian w kodzie gry. `--check-route` potwierdził obecny graf Krywlany (14 węzłów) i Kleeberga (17). Pętla Unity High clear/overcast przed i po pozostaje bramką realizacji, wraz z testami szwów w playerze Win64. W zadaniu planistycznym nie wygenerowano świata, nie uruchomiono Unity i nie wysłano zadań produkcyjnych. [Log pytest](pytest-budzety.log).

## Kolejność dla gry

1. **Fala 1, dziewięć pól** — Skorupy i Dojlidy-Kolonia dla ciągu Ciołkowskiego → Kuronia → Zabłudowska i placów przemysłowych, Antoniuk–Sienkiewicza–Bema–Piaski dla przejazdów między istniejącymi ciągami, następnie Pieczurki, Bagnówka i Starosielce Zachód. Najpierw odbierz wjazdy do baz, prześwity i tranzyt ciężarówek.
2. **Fala 2, dziewięć pól** — rozprowadzenie ruchu na dojazdach południowo-wschodnich, przy lotnisku i na północy oraz krótkie wschodnie pola. W fazie 2 do weryfikacji są zwłaszcza końce DW676 i dojazdy z Dojlid.
3. **Fala 3, cztery pola** — skraje Dobrzyniewo, Solniczki, Klepacze i Leńce. Kontrola PRG na pełnych polach, zamknięcia tylko na rzeczywistej krawędzi świata i ciągłość widocznego terenu.
4. **Równolegle w osobnej kolejce etapu 4** — `dw676-suprasl-01`, `-02`, `-03`. Użyć istniejących ID i stagingu etapu 4. Jeden właściciel eksportu danego ID, również gdy reszta korytarza jest realizowana w osobnym zadaniu.

## Ryzyka i integracja lidera

- **Dysk.** Ostatni pomiar w sesji C: **240,51 GiB**, D: **35,28 GiB**, E: **198,67 GiB** wolne. Plan wejścia + derived dla 25 pól to **26–52 GB (WORKING_VALUE)** przed Unity i kopiami. Surowe dane na junction domyślnie obciążają C:. Staging na D: może wypchnąć inne prace po zaalokowaniu kopii i Library. Mierzyć faktyczne woluminy dla wejść, wyjść i tymczasowych kopii Unity przed startem i przed publikacją. Rezerwować dysk również dla #12.
- **GUGiK.** Ilościowy limit bieżącej usługi UNVERIFIED. ADR 0314 odnotował timeouty i retry WFS. Pacer repo i wspólny harmonogram ingest pozwalają rozłożyć pobieranie oraz korzystać z raz pobranych arkuszy z potwierdzonymi SHA. Ruszyć z cache, zachować rekordy WFS i nie podmieniać rocznika NMT w pojedynczym regionie bez sprawdzenia szwów.
- **Pliki wspólne.** Przed startem lider zatwierdza wpisy `tools/worldgen/regions.py`, właścicieli ID i numery ADR. Po odebraniu produktów przejmuje manifesty danego kafla i autorskie wyjątki. Dopiero wtedy uzupełnia `Data/Plans/region_menu.authored.csv`, `region_catalog.json` i buduje wariant `Data/build_regions*.json` dla miasta. Koordynuje `Data/Streaming/route_links.yaml`, odtwarza `tools/worldgen/streaming/route_links.py` i `tile_graph.py`, uzgadnia KRTG/KNAV, pamięć kafli i atrybucję w `docs/LICENSES.md`. Nie zmieniać zakresu Windows #12 z etapu 1/2 bez decyzji lidera.
- **Kolejka Unity i QA.** Skrypt domyślnie daje 5 slotów heavy i 2 w puli Unity, ale konfiguracja środowiska może je zmienić. Przydział zadania nie jest pozwoleniem na uruchomienie tylu instancji Unity. Sprawdzić `-Status -Pool heavy`, PHONE_RUN i bieżące buildy przed każdym startem. Planować render i import w osobnym oknie ciężkich prac, jeden proces na katalog. Dla gęstych pól sprawdzić VRAM, czasy streamingu i HLOD w playerze, zgodnie z BUILD-12.
- **Pierwszy ruch lidera.** Wygenerować wpisy rejestru z 22 kart zadań w bazie wykonawczej. Otworzyć dwa niezależne pilotaże, [Skorupy](zadania/bialystok-skorupy.md) i [Antoniuk](zadania/bialystok-antoniuk.md), z przypiętym stagingiem i różnymi katalogami. Porównać zmierzone czasy i dysk i uruchomić pozostałe karty fali 1. Po przygotowaniu własnego worktree wykonawcy przykładowe polecenie foreground z jego katalogu to `Get-Content artifacts/codex-bialystok-plan-s25/zadania/bialystok-skorupy.md -Raw | codex exec -m gpt-6.2-sol -C (Get-Location).Path -`. Obecny `start-job.ps1` uruchamia proces w tle. Dla tego zlecenia użyć polecenia bezpośrednio w terminalu.
