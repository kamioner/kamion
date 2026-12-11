# B-154 · stan prac

- Baza robocza gałęzi przydzielonej w fali gry: `fc8c85a75`. Triage: `1fae0ade2`. Kod kwalifikacji jest identyczny w obu SHA. `398f11edd` (#12) znajduje się w historii gałęzi. W zleceniu brak osobnego SHA do przełączenia.
- Ustalenie z kodu: `CanStartJob` wymaga globalnej sceny `_Tile` również dla startu. `WorldStreamer.Init` oznacza start jako Ready, a pozostałe regiony sprawdza za pośrednictwem źródła sesji.
- Następna komenda pod slotem heavy po przygotowaniu fixture: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.NavTripTests.CargoMapUsesTheStartTileAndRechecksPickupOnSelection`.

- Dodano syntetyczną próbę PlayMode na bazowej regule. Fixture używa mapy Tykocina, sztucznego odbioru o promieniu 5 m, odcinka grafu drogowego i naczepy Empty.
- Następna komenda pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.NavTripTests.CargoMapUsesTheStartTileAndRechecksPickupOnSelection`.

- Cztery bramki GIS przez `wgpy.cmd`: 77 PASS. Katalog bazowy: 13 definicji, 0 odebranych placów. Zaimportowane sceny Tykocina: 0. Visual QA podejścia wymaga sceny i kamery od lidera.
- Następna komenda: `Get-Content artifacts/codex-game-triage-s25/s25-oferta-kafel-startowy/unity-przed.log -Tail 30`.

- PlayMode przed zmianą odtworzył B-154. Tykocin: start Ready, globalna scena kafla niedostępna, widoczne oferty syntetyczne 0 zamiast 1. Wejścia i asercja w `regresja-przed.log`.
- Następna komenda po poprawce pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter Game.Tests.CargoOfferAvailabilityTests`.

- Wspólny warunek kwalifikacji opiera się na `Graph.IndexOf` i bieżącej fladze `Policy.IsUnavailable`. Cztery przypadki EditMode obejmują start, odległy kafel, region spoza grafu i źródło sesji wraz z utratą dostępności.
- Następne komendy pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter Game.Tests.CargoOfferAvailabilityTests`, potem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.NavTripTests`.

- EditMode Win64: 4/4 PASS. Policy odrzuca utracony kafel także wtedy, gdy źródło sesji wcześniej zgłosiło jego dostępność.
- Następna komenda po trwającym PlayMode: `Get-Content artifacts/codex-game-triage-s25/s25-oferta-kafel-startowy/unity-po-play.log -Tail 30`.

- PlayMode Win64: 27/27 PASS. Syntetyczne oferty 0 → 1, legalna trasa 97 m. Dwie odmowy po zmianie warunków, preferencja zwykłej trasy `wasilkow` zachowana. Slot heavy zwolniony.
- Integracja UNVERIFIED z powodu braku zaimportowanej sceny High. Następna komenda lidera na obu fazach pod slotem heavy: `pwsh scripts/visual-qa.ps1 -Scene World_tykocin_High -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras limit_b16_bridge_n_025m -Width 1920 -Height 1080 -OutputDir <katalog-fazy>/clear`. Powtórzyć dla `overcast`.
