# B-184 — zegar długiej jazdy i stałe kadry QA

Odbiór offline obejmuje kontrakt i próbę numeryczną. Wdrożenie cyklu dobowego oraz sprawdzenie go w grze są osobnymi krokami integracji.

## Obecne źródła czasu

`CabScreens.Sample` na pojeździe z modelem przekazuje `vehicle.SimTime` do `CabDisplaySource.Sample`. Kabina zakotwicza `GameClock` w `SolarClock.LocalMinutes` obliczonym z kierunku słońca. Przy stałym słońcu zegar kabiny biegnie, a `EnvironmentLighting.Apply` wyznacza godzinę biur z `ClockHourOf(preset)`. `NightWindows.Reapply` powtarza ostatnie wejścia po zmianie profilu jakości. Przestawienie presetu zmienia słońce i może przestawić kabinę. Zachowanie progu ponownego zakotwiczenia o 1–2 min i jego wpływ na ETA należy do B-168.

`NightWindows.OfficeShareAtHour` według ADR 0199 daje 40% w godzinach pracy do 17:00, 25% o 18:00, 10% o 19:00 i 5% od 19:30 przez północ do 07:00. Do 08:00 udział rośnie do 40%. Są to udziały bazowe `WORKING_VALUE`. Udział efektywny biur zależy dodatkowo od wysokości słońca poprzez `SwitchOn` od 4° do −2°, a wyłączenie efektu przez profil jakości daje zero. Udziały mieszkań i hal pozostają funkcją wysokości słońca, a klatki zachowują stały udział bazowy. Krzywe są źródłowo w `NightWindows`.

## Kontrakt długiej jazdy

| Zdarzenie | Oczekiwane zachowanie |
| --- | --- |
| Start nowej jazdy | Sesja inicjuje wspólny czas lokalny raz. Źródłem godziny startowej jest jawna wartość trybu jazdy lub `ClockHourOf` presetu startowego, z regionalną godziną zmierzchu według ADR 0216. |
| Jazda i postój bez pauzy | Czas rośnie z czasem symulacji sesji. Tempo 1:1 pochodzi z bieżącego `GameClock.TimeScale` i jest `WORKING_VALUE` dla długiej jazdy. Słońce korzysta z czasu sesji i jednego profilu astronomicznego, kabina wyświetla całe minuty, a okna biur dostają ten sam czas z ułamkiem godziny. |
| Pauza i wznowienie | Godzina, pozycja słońca i wynik krzywych okien stoją przy zerowym kroku symulacji. Po wznowieniu kolejny krok dodaje tylko upływ symulacji od wznowienia. |
| Zmiana presetu po starcie | Z presetu sesja przejmuje parametry pogody. Czas i pozycja słońca wynikają z tej samej osi także w klatce zmiany. Przykład offline używa przełączenia `LP_Clear` → `LP_Dusk`. |
| Północ i granica kafla | Zegar prezentuje `23:59` → `00:00` → `00:01`, a oś symulacji zachowuje kolejność dni. Krzywa biur daje 5% po obu stronach północy. Zmiana kafla, rebasing i ponowne utworzenie wyświetlacza korzystają z zegara sesji i zachowują jego wartość. |

Przy integracji należy przekazywać aktualny czas sesji także po ponownym `Apply` i zmianie tieru. Okna wykorzystują ustaloną wysokość słońca i istniejące progi emisji. Harmonogram aktualizacji oświetlenia i docelowa astronomia pozostają `UNVERIFIED`. W próbie wysokość słońca jest jawnym wejściem syntetycznym interpolowanym pomiędzy zaprogramowanymi punktami. Jej wartości i tempo przebiegu są `WORKING_VALUE`.

## Rozstrzygnięcie dla stałych presetów QA

Stałe kadry zachowują autorskie słońce, ekspozycję i godzinę biur z `ClockHourOf`. Przy pomiarze z widoczną godziną QA przypina wyświetlacz do nominalnej kotwicy `SolarClock` danego kadru. W QA oba wejścia mogą się celowo różnić. Letnie `LP_Dusk` z Knyszyna ma 21:00 dla biur i nominalne 20:20 w kabinie przy −6° i azymucie 300° zgodnie z D65/D68 i ADR 0216. Kolejność wykonywania kadrów i czas oczekiwania na ujęcie nie wpływają na przypięte wartości. Tabela `qa.csv` sprawdza deterministyczne wejścia i arytmetykę. Przypięcie wyświetlacza przez harness przy każdym renderze QA czeka na odbiór integracyjny.

## Odtworzenie i źródła

```powershell
dotnet run --project tools/clock-runner -- artifacts/codex-b184-s25
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/clock-runner/plot.py artifacts/codex-b184-s25
```

Runner linkuje produkcyjne `GameClock`, `SolarClock` i obliczenia `NightWindows`. Odczytuje dane `LP_*.asset` oraz `Data/Regions/lighting_profiles.json`. Przypisanie wejść rekonstruuje z `CabDisplaySource.Sample` i `EnvironmentLighting.ClockHourOf/Apply`, ze stałą geometrią presetu w przebiegu bieżącym. Minimalne typy zastępcze umożliwiają kompilację na .NET, a wywołania GPU zgłosiłyby błąd. Asercje sprawdzają oś czasu od godzin pracy przez przełączenie i pauzę do północy oraz oczekiwane udziały w pięciu kombinacjach QA. Wykresy korzystają z `timeline.csv`. `qa.csv` zawiera macierz stałych presetów. Dowody i liczby są w `artifacts/codex-b184-s25/WYNIKI.md`.

Źródła decyzji i kalibracji obejmują zmianę krzywych nocnych oraz wybór godzin i geometrii letniego zmierzchu. [ADR 0199](../adr/0199-kalibracja-zmierzchu-i-nocy.md) · [ADR 0216](../adr/0216-lato-i-biale-led-dk65-knyszyn.md) · [D65 i D68](../11_DECYZJE_WLASCICIELA.md)
