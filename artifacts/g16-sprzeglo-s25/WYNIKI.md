# B-328 — trening sprzęgła

Przed zmianą brak ćwiczenia. Po zmianie przycisk Trening sprzęgła na DrivingLab otwiera próbę. Dwa ciągłe okna po 3 s (WORKING_VALUE), całość obejmuje też przejście. Ponów pobiera bieżącą energię i temperaturę jako początek. AMT bez zmian.

Zmiany pod game/Assets/_Project obejmują Gameplay/ClutchExercise.cs oraz Tests/PlayMode/Wave16ClutchExerciseTests.cs z oboma .meta. Poza nimi STATUS.md i dowody.

## Pomiary WORKING_VALUE

WORKING_VALUE.csv zawiera stan początkowy i 350 kroków UpdateClutchThermal. Moc poślizgu, prędkość i pedały zadane kodem. To test modelu cieplnego i statystyki, bez przejazdu całym pojazdem.

| Odcinek | Energia przed i po [J] | Przyrost [J] | Maks. [°C] |
|---|---|---:|---:|
| Pełzanie | 5000 → 25000 | 20000 | 25,996037 |
| Postój | 26000 → 26000 | 0 | 26,029353 |
| Całość | 5000 → 26000 | 21000 | 26,029353 |

Na początku postoju sprzęgło było już gorące. Temperatura spadła do 26,019111 °C i pozostała taka przy ponowieniu. Energia próby po ponowieniu 0 J.

## Weryfikacja

- playmode-20261214-133248.xml — 4/4 nowe przypadki przeszły. Sprawdzono też przerwanie okna (0, -2, 6 km/h), duplikat czasu, wymianę AMT, szczyt przed końcem i ponowienie. Pełny Win64 397 przypadków, 322 zaliczone, 34 błędy, 3 nierozstrzygnięte, 38 pominiętych. Brak bazowego XML do porównania. W logu m.in. NullReferenceException w VehicleBody.Initialize:92 z DrivingLabBootstrap.Awake:124.
- budgets.log — 77/77 zaliczone w czterech wskazanych plikach.
- visual.txt — DrivingLab High clear i overcast przed i po, 4/4 przerwane w DrivingLabSceneBuilder.PlaceVehiclesForPreview:300 przy data.CreateModel(). Brak PNG do obejrzenia. Wygląd i obsługa w scenie niezweryfikowane.
- Unity wygenerowało nieśledzony UI/Resources/CabDisplay/Nav/bialystok-antoniuk_route.bytes.meta. Pozostawiono bez commitu zgodnie z zakazem usuwania .meta.

Lider powinien sprawdzić przypisanie VehicleDataAsset na placu, ponowić PlayMode i oba rendery pod slotem oraz sprawdzić interfejs w uruchomionej scenie. Bez zmian wspólnych zasobów, ustawień i świata.
