# Odbiór lidera po publikacji #12

## Stemple i fale

W runnerze fal 20–27 odcisk `world` i `tile` obejmuje całe `tools/worldgen/**/*.py`. Recenzja wykazała utratę obu stempli nawet przy samej zmianie testu B-186 lub B-201. Z dziewięciu sprawdzonych gałęzi obejmuje to także B-194, B-195, B-196, B-197, B-198, B-199 i B-206. Względem partii 2 zmieniło się 27 ścieżek Python z drzewa `tools/worldgen`, które obejmuje odcisk. Istniejące fale dokończyć na przypiętej rewizji. Przejście na nową rewizję może ponowić `chain` dla całej listy `$worlds` z planu, wraz z kotwicami i sąsiadami. `build_region` dla `$Selected` jest wcześniej niż sprawdzenie stempla, a `reimport` z niezgodnym `world` odmawia. `prepare`, `pilot` i `anchor` zachowały stemple w 15/15 prób przy niezmienionych danych. Po regeneracji `anchor` zależy od faktycznych bajtów grafów, trasy i manifestu. [Recenzja i pomiary](../codex-review-held4-s25/WYNIKI.md)

Przed przełączeniem rozpoczętej fali na inną rewizję wraz z runnerem zaplanować wersjonowany kontrakt stempli i próbę na kopii stanu fali. Zmiana samego testu ma zachować produkty, a zmiana generatora, wejścia lub wyjścia ma odrzucać odpowiedni stempel. Przy zmianie bramki powtórzyć jej odbiór przed publikacją. Do czasu migracji liczyć nowe stemple przez wspierany `chain`. Przyjąć zakres z planu konkretnej fali.

## Kafle do odświeżenia i kontroli

B-234, B-239, B-240 i B-241 wskazują łącznie 10 różnych kafli do odświeżenia świata lub grafu. Tykocin występuje w dwóch wierszach.

| Przyczyna | Kafle lub dane | Kontrola |
| --- | --- | --- |
| B-234, B-239 | `bialystok-industrial-c` (B-234 chunk 3_5), `bialystok-dojlidy` (B-239) | Pięć nowych instancji `override:tysiaclecia-46-sports-ground-trees:points`, bez odrzuconych kotwic. Na obu kaflach lico B-20/A-7, powiązanie P-12/P-13 i właściwy wlot. Spis 35 kafli STOP/give_way służy do rozszerzenia audytu w kolejnej fali. |
| B-240 | `bialystok-mickiewicza` (0,1), `dw669-wiadukt` (3,0)/(1,1), `dw671-tykocin-09` (2,5)/(2,6), `dw678-04` (3,3)/(3,4), `tykocin` (6,4)/(5,3) | Po obu stronach wjazdu sprawdzić odległość, lico, pominięte słupki i ostrzeżenie GPS na moście. |
| B-241 | `bialystok-knyszynska`, `dw671-jezewo-02`, `s8-01`, `tykocin` | Odświeżyć graf drogowy ze źródła i KRTG dla czterech. Dla pierwszych trzech odświeżyć warstwę świata B-33, w Tykocinie porównać instancje znaków i połączyć odbiór z B-240. Przejazd w obu kierunkach, limit GPS i orientacja lica. |
| B-243 | 0 kandydatów w przypiętych grafach | Przy nowych danych zweryfikować syntetycznie potwierdzony przypadek jednokierunkowy i porównać P-8 z GPS. |
| B-195fix, B-206 | Po różnicy ZIP lub PBF użytych w #12 | Porównać GPKG z przypiętą paczką. Audyt autora dał 24/24 zgodnych warstw. Przy różnicach brać rdzeń i pierścień PRG według TERYT z raportu autora. Dla OSM zacząć od C i objąć zmienione marginesy sąsiadów. Produkcyjny zakres `UNVERIFIED`. |
| B-196, B-210 | `dw670-07/08/09` po zaakceptowaniu poprawionego bbox | Porównać SHA i NoData ORTO, szwy 07→08 i 08→09, sąsiedztwo `dw670-06/10/11`. Zmiana samej wersji cache ORTO odświeża referencję przy kolejnym użyciu. |
| B-207, B-208, B-209 | `dk65-grajewo-07/08/09`, `dw676-suprasl-01/02`, `bialystok-wygoda`, `dk8-korycin-03/10` | W planowej fali aktywacja torów 07/08, 09 przy B-153. DW676 po zmianie przypięcia ORTO, Wygoda przy zmianie jej manifestu. Na DK8 sprawdzić dwie bramy i cofanie z ładunkiem. |
| B-211, B-212, B-213 | Fala 25 `s19-krynice-01/02`, `dk65-05/06` i szwy z `dk65-04/07`. Fala 26 `s8-zambrow-16/17/18`. Fala 27 `dk8-wasilkow-03` / `dk19-sokolka-01` | W planowej budowie i imporcie wymusić opóźnienie Ready, sprawdzić zderzacze, zapory, przejazd naczepy i powrót zapór przed wyładowaniem. Porównać dwa wyloty pilota fali 27. |

[Lista B-239](../codex-b239-s25/kafle-z-kontrola.json) · [B-240](../codex-b240-s25/wjazdy.csv) · [B-241](../codex-b241-s25/proba-kafli.json) · [B-195](../codex-b195fix-s25/audyt-paczek.json)

Sprawdzić również zakres odziedziczony z partii 2, jeśli lider odbiera całą historię integracyjną. [Odbiór partii 2](../codex-post12-integ2-s25/ODBIOR.md)

## Unity, Win64 i obrazy

1. W katalogu integracyjnym lidera sprawdzić `artifacts/locks/PHONE_RUN`. Zająć `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner post12-integ3-lead`. Wykonać `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i analogiczny PlayMode.
2. Przed zmianą importów zapisać bazowe kamery #12. Dla wybranych kafli uruchomić przez `wgpy.cmd` potrzebne etapy `build_region.py`, `roads/build_world.py` lub `navgraph/build_route_graph.py`, potem `pwsh scripts/import-region.ps1 -Region <id> -BuildTarget Win64`. Powtórzyć identyczne kadry w obu pogodach i obejrzeć PNG. Wzór `pwsh scripts/visual-qa.ps1 -Scene <scena> -Tier High -Pc -BuildTarget Win64 -Lighting <clear|overcast> -OutputDir <faza>/<kafel>/<pogoda>`. Uwzględnić szwy, B-234 `b234_dojazd_46`, Tykocin `limit_b16_bridge_n_025m` i `limit_b16_bridge_n_060m`. Dla B-234 przekaż plik kamer przez `-Gate3`. [Kamera B-234](../codex-b234-s25/control-b234.json)
3. Na istniejącym imporcie sprawdzić B-156/B-158/B-217/B-221/B-231: ruch przy granicy odbioru, ofertę z brakującą sceną, niedostępny start, konfigurację ładunków i aktualizację ETA podczas otwartej mapy. Przy B-158 powtórzyć build Win64 z błędnym presetem i duplikatem ID w kopii testowej. B-186 przejechać w obie strony `dk65-03/04` i sprawdzić stan z brakującym sąsiadem. B-193 obejrzeć nazwy na mapie, minimapie i w kabinie w Kleeberga, Starosielcach i Krywlanach.
4. B-189/B-191/B-192 odebrać klawiaturę, kontroler i fizyczną kierownicę: prompty Start/Backspace, wyłączenie urządzenia podczas nasłuchu, przełączenie widoku, właściwy profil po odczycie zapisu i sprzężone pedały. B-165 zmienić częstotliwość urządzenia podczas nagrania i porównać kolejność finalizacji, WAV, JSON. B-180 wykonać `Game.Editor.Setup.TruckAssetBuilder.BuildBatch` i sprawdzić mapy kabiny. B-218/B-230 obejrzeć pierwszą jazdę i HUD na monitorze w wybranych skalach.
5. Win64 player: zweryfikować skrót B-215, źródło identyfikacji B-227 i warianty załączników B-229 w paczce. Powtórzyć próby B-224/B-249/B-250/B-252 przez `scripts/pc-metrics.ps1` z profilem High i potwierdzić ciągłość okna, zgodność CSV/JSON, synchronizację próbek i atrybucję przycięć. B-246/B-247 sprawdzić HSA przy 40 t i pomiar rzeczywistego okna hamowania na placu.
6. Zwolnić slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner post12-integ3-lead`. Po odbiorze uzupełnić statusy w BACKLOG-S21 i ODBIOR-12 z raportów źródłowych.
