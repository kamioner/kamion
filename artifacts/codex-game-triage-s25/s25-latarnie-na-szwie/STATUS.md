# B-174 · Status

- Punkt startu dostarczonej gałęzi: `fc8c85a757771d099a3506e8f98b567c0b68f4c3`. Baza triage’u `1fae0ade2` ma identyczny kod gry. Praca na dostarczonym SHA według uruchomienia fali gry z 11.12. Brak osobnego SHA w zleceniu.
- Analiza bazowa: każda publikacja zastępuje globalne pozycje i osie; OnDisable zwalnia materiały, ale zostawia głowice. W lokalnym projekcie są tylko sceny Boot i DrivingLab, bez zaimportowanych scen sąsiadów.
- Następny krok: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StreetLampOpticsTests` pod slotem heavy, po dodaniu próby regresji.
- Próba bazowa: dwa aktywne komponenty z po 2 oprawami, publikacja A→B i B→A. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StreetLampOpticsTests` pod slotem heavy.
- Pierwszy start Unity przerwany na LMDB error 112 (D: 0 B wolnego). Odtworzono pustą pamięć podręczną Library przez junction na C:. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StreetLampOpticsTests` pod heavy.
- Baza EditMode dała 10 PASS i 2 oczekiwane FAIL. Przy A→B i B→A druga publikacja zostawia 2 głowice zamiast 4. Dowód w baseline.log. Następna komenda: `git diff --check` po wprowadzeniu rejestru źródeł.
- Wdrożono rejestr głowic per WorldInstances, wspólny wybór opraw oraz aktualizację po przesunięciu korzeni. Dodano test cyklu życia i nocy na PC High/Low. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StreetLampOpticsTests` pod heavy.
- Win64 EditMode 13/13 PASS. Dwa źródła dają 4 głowice w obu kolejnościach. PC High wybiera 16 pul i 6 spotów z 20 głowic, Low 8 pul i 0 spotów. Następna komenda: `& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` pod heavy.
