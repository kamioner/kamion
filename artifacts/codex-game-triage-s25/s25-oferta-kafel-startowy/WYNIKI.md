# B-154 · Dostępność przewozu na kaflu startowym

**Wynik:** wyszukiwanie i przyjęcie przewozu korzystają z grafu i polityki sesji streamingu. Otwarta scena startowa zapewnia dostępność kafla. Kwalifikacja nadal wymaga potwierdzonego placu, położenia w strefie, właściwej naczepy i legalnej trasy.

Gałąź `codex-g-oferta-kafel-startowy-s25`. Baza `fc8c85a75`, czyli HEAD przydzielonego worktree, z kodem kwalifikacji identycznym jak w triage `1fae0ade2`. Poprawka `bc77d9e10`. Unity 6000.3.28f1, Win64, cache pierwszego importu w katalogu tymczasowym na C:.

| Próba | Przed | Po |
|---|---:|---:|
| Testowa oferta w mapie Tykocina, start `Ready`, globalne `_Tile` niedostępne | 0/1 | 1/1 |
| Oferty z odebranym placem w danych katalogu wydania | 0/13 | 0/13 |

Syntetyczny odbiór w lokalnym E/N `(503.16, 140.95)`, promień 5 m, cel `(509.13, 43.75)`, naczepa `Empty`. Po zmianie przycisk mapy przyjął ofertę z legalną trasą 97 m. Odpięcie naczepy i przesunięcie o 6 m oddzielnie zablokowały przyjęcie. W `PlayerPrefs` odczytano zachowany wybór `wasilkow`.

**Testy:** EditMode `CargoOfferAvailabilityTests` 4/4, PlayMode `NavTripTests` 27/27, cztery bramki budżetowe GIS 77/77. Dowody: [baza](regresja-przed.log), [EditMode](edycja-po.log), [PlayMode](regresja-po.log), [GIS](budzety-gis.log), [odczyt katalogu](dane-bazowe.log).

**Pliki:** `Gameplay/NavStreamFollower.cs`, `Tests/EditMode/CargoOfferAvailabilityTests.cs` i jego `.meta`, `Tests/PlayMode/NavTripTests.cs` oraz raporty i logi zadania.

**Integracja UNVERIFIED.** Brak zaimportowanej sceny `World_tykocin_High` w worktree blokuje PNG High clear/overcast przed i po oraz ocenę dojazdu, pola manewru, UI i dźwięku w playerze. Odbiór placów katalogu wydania należy do właściciela.

**Następny krok lidera.** W przygotowanych checkoutach obu faz, pod slotem heavy, ustawić `$phase` na `przed` lub `po` i uruchomić `foreach ($light in 'clear','overcast') { pwsh scripts/visual-qa.ps1 -Scene World_tykocin_High -Pc -BuildTarget Win64 -Tier High -Lighting $light -Cameras limit_b16_bridge_n_025m -Width 1920 -Height 1080 -OutputDir "artifacts/s25-oferta-kafel-startowy/$phase/$light" }`. Kamera ma FOV 60° w danych autorskich. Obejrzeć cztery PNG i wykonać próbę mapy w playerze z testowym przewozem.
