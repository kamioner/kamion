# B-137 · STATUS

- Próba bazowa na SHA `fc8c85a757771d099a3506e8f98b567c0b68f4c3` z przekazanego worktree. Triage `1fae0ade2` ma tę samą wersję `pavements.py` i `built_up.py`. W HANDOVER wydanie #12 czekało na odbiór. Odrębny SHA po zwolnieniu zamrożenia jest `UNVERIFIED`.
- Skan tylko do odczytu wykazał rozbieżność na rzeczywistym łańcuchu `c:w1426780851:13115765885-13115765892` w Knyszynie. Strefa zaczyna się na `s=112,5 m`, podczas gdy w oknie ±30 m stary generator nie emituje żadnego chodnika. Log zawiera wejściowe identyfikatory i sumy dla trzech regionów.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_pavements_0237.py -k implied` po dopisaniu prób regresji na granicy.

- Regresja na starym generatorze `4 failed, 1 passed`. Przy znaku D‑42 z kierunkiem wschodnim i granicą między stacjami brakło 278 aktywnych stacji po lewej dla każdej orientacji łańcucha. Zapisano również profil z NMT oraz geometrię P-10 na obu kaflach.
- Następny krok po podłączeniu `Zone.at` `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_pavements_0237.py tests/gis/test_knyszyn_sidewalks_d38.py`.

- Reguła domyślna używa `Zone.at` po filtrze większościowym i interpolacji. Zachowano priorytet tagów OSM i zachowanie bez pliku źródłowego. Pięć nowych przypadków zielonych (`pytest-po-regresja.log`).
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_pavements_0237.py tests/gis/test_knyszyn_sidewalks_d38.py tests/gis/test_signs_a7_0279.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Pełny zestaw `178 passed in 492.61s`. Przeszły `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py` i `test_hero_bridge.py`, a także próby chodników, zebr i znaków. Po braku miejsca na D: log pełnego przebiegu zapisano na C: i skopiowano do worktree po zwolnieniu miejsca.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -` z sondą porównującą profile 3 kafli i NMT oraz P-10 w `knyszyn-w`.

- Pomiar A/B na danych OSM/BDOT10k oraz NMT potwierdził zmianę profili i 3 końców szwu między `knyszyn` a `knyszyn-w`. Na `knyszyn-s` brak zmian profilu w tej próbie. W `knyszyn-w` para D‑42/D‑43 wypada na s=327,5 m, a obie maski zaczynają się przy pierwszej stacji wewnątrz (s=327,722 m).
- Następny krok w przebiegu lidera po zwolnieniu #12 i zajęciu slotu heavy `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' tools/worldgen/roads/build_world.py --region knyszyn-w`. Następnie przebudować też `knyszyn`, zaimportować oba kafle i przeprowadzić odbiór A/B zgodnie z WYNIKI.md.

- Raport `WYNIKI.md` oraz logi przekazane w obu wskazanych katalogach dowodów. Odbiór Unity High pozostaje `UNVERIFIED` po stronie integracji.
- Następna komenda odbioru po imporcie `pwsh scripts/visual-qa.ps1 -Scene World_knyszyn-w_High -Pc -BuildTarget Win64 -Tier High -Lighting clear -OutputDir $out`. Powtórzyć w overcast na tych samych kadrach.
