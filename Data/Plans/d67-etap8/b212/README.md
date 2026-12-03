# B-212 · odbiór offline narożnika 16/17/18

Próba czyta kopię `przejazd.csv` z kilometrażem obu jezdni i buduje syntetyczną oś z punktów start/via/koniec. Obwiednie 15–19 pochodzą z `region.yaml`, okresy pomostów z `hgv.csv`. Rzeczywiste klasy `StreamingPolicy`, `TileGraph` i `EdgeClosureRules` pracują pod .NET. Na podejściu kafel startowy jest Ready i przypięty. Próba symuluje sceny i kolizje czasami opisanymi w ADR 0235, a wyładowanie kończy na następnym takcie.

Przy 90 km/h promień wynosi 400 m, look-ahead 10 s z marginesem 150 m, okres decyzji 0,25 s. Kafle 16 i 18 są sąsiadami narożnymi, więc żądanie trzeciego pojawia się jeszcze z kafla podejścia. Jeden slot pozostaje zajęty przez `Loading` i `Activating`. Próba przyjmuje 8 s ładowania (`UNVERIFIED`) oraz 2 s na aktywację i kolizje według modelu ADR. Opóźnienie obejmuje dodatkowe 12 s stanu `Activating` kafla wyjazdowego (`WORKING_VALUE`). Konserwatywne wartości mapy sumują się do 1 867,2 MB przy trzech kaflach High wobec limitu PC 2 000 MB (`WORKING_VALUE`). Pełny korytarz i faktyczne użycie pamięci pozostają do pomiaru.

| Wynik | Jeżewo → Zambrów | Zambrów → Jeżewo |
|---|---:|---:|
| Wizyta w 17 | 71,643 m / 2,866 s | 32,875 m / 1,315 s |
| Start ładowania 17, potem trzeciego | 85,75 s → 95,75 s | 85,00 s → 95,00 s |
| Od żądania trzeciego do wjazdu w 17 | 261,246 m / 10,450 s | 335,622 m / 13,425 s |
| Od żądania trzeciego do granicy bezpiecznego przejazdu | 181,807 m / 7,272 s | 275,622 m / 11,025 s |
| Okno trzech Ready przy nominalnych czasach | [105,75; 150,75) s | [105,00; 145,75) s |
| Margines Ready do granicy przy nominalnych czasach | −68,193 m | +25,622 m |
| Okno trzech Ready przy opóźnieniu, przejazd bez zatrzymania | [117,75; 150,75) s | [117,00; 145,75) s |
| Margines Ready do granicy przy opóźnieniu, jazda bez zatrzymania | −368,193 m | −274,378 m |
| Okno trzech Ready przy opóźnieniu, z zatrzymaniem | [117,75; 165,75) s | [117,00; 157,25) s |
| Zapas po zatrzymaniu i czas postoju | 8,890 m / 10,75 s | 8,955 m / 7,00 s |

Czas liczony od początku wizyty w 16 lub 18. Dla każdego okna początek to pierwszy takt z trzema `Ready`, a koniec to pierwszy takt wyładowania jednego z nich. Trzy `Ready` w stronę Zambrowa przy nominalnych czasach pojawiają się 11,246 m przed wjazdem do 17, już na pomoście.

## Warunek przejazdu

Przyjmij granicę `L = min(początek pomostu, pierwsza zapora, druga zapora)`. Offline pozycje zapór to kilometraż szwu minus 60 m zgodnie z wartością domyślną ADR 0169. Granica wypada na 26 916,660 m do Zambrowa (początek pomostu) oraz 9 052,105 m do Jeżewa (pierwsza modelowa zapora). W grze wyznacz ją ponownie z rzeczywistych zapór, bo importer skraca odsunięcie na krótkich odcinkach i może przesuwać zaporę spod innego pomostu.

Sprawdź gotowość najpóźniej w odległości `v × (τ + Δt) + v²/(2a) + m` przed `L`, licząc od przodu zestawu. Użyte w próbie `τ = 1 s`, `a = 3 m/s²`, `m = 5 m` są `WORKING_VALUE`. Razem z taktem 0,25 s daje to 140,417 m przy 90 km/h. Gdy któregoś z trzech `Ready` brakuje, rozpocznij hamowanie z uwzględnieniem reakcji i utrzymaj postój przed granicą. Wznów po trzech `Ready` i otwarciu obu szwów. Utrzymaj trzy kafle co najmniej do zjazdu całego zestawu z pomostu. Próba reprezentuje przód pojazdu jako punkt na osi i sprawdza gotowość do końca przedziału pomostu. Odbiór Unity ma doliczyć naczepę i zweryfikować drogę hamowania na nawierzchni w obu kierunkach. Silnik otwiera szwy parami. W śladzie opóźnionej próby pierwszy szew jest otwarty już w trakcie aktywacji trzeciego kafla.

## Przekroje skrajni do odtworzenia

| Pomost | Tor | E / N w EPSG:2180 | Kafel punktu |
|---|---|---|---|
| 372723840 → Zambrów | 672037204 | 725754,937 / 580895,702 | 17 |
| 372723841 → Jeżewo | 672037204 | 725771,280 / 580884,385 | 16 |

Punkty są przecięciami osi OSM z przypiętego PBF. Przecięcie powrotne wypada 0,280 m na wschód od szwu 16/17, więc przekrój wymaga obu stron. Zmierz w przekrojach prostopadłych do wygenerowanego toru na obu osiach oraz przy obu krawędziach spodów pomostów wzdłuż toru. Zapisz najwyższą główkę szyny, najniższą przeszkodę nad obrysem oraz najmniejszy prześwit boczny do podpór lub przyczółków. Potwierdź ciągłość toru przez 16/17 i 17/18. Wysokości i faktyczna rezerwa pozostają `UNVERIFIED`. Parametry obrysu zapisane w `rail.json` wg ADR 0217 służą do QA projektu.

## Odtworzenie

    $wgpy = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
    $proof = 'artifacts/codex-b212-s25'
    & $wgpy Data/Plans/d67-etap8/b212/evidence.py prepare $proof
    dotnet run --project Data/Plans/d67-etap8/b212/Rehearsal.csproj --artifacts-path "$proof/dotnet" -- "$proof/input.json" > "$proof/trace.csv"
    & $wgpy Data/Plans/d67-etap8/b212/evidence.py analyze $proof
    & $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_d67_etap8.py

Źródła projektu [PLAN](../PLAN.md), [przejazd](../przejazd.csv), [hgv](../hgv.csv), [szwy](../szwy.csv), [ADR 0235](../../../../docs/adr/0235-streaming-kafli-addytywny.md), [ADR 0273](../../../../docs/adr/0273-swiat-streaming-kafli-paczki-jako-dystrybucja.md), [ADR 0217](../../../../docs/adr/0217-torowisko-i-przejazdy-kolejowe.md). Dane OSM © OpenStreetMap contributors, ODbL 1.0.
