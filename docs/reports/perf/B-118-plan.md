# B-118 — pomiary kosztu świata na A16 Low

Bramka mobilna jest odroczona zgodnie z [ADR 0260](../../adr/0260-windows-platforma-glowna.md). Poniższe kroki są dla lidera po publikacji buildu #12. Sesja offline przygotowała katalog i parametry pomiaru.

## Stan pomiarów

- APK `77cfd94bf8` na A16 Low, limit 30 FPS, G3-A / G3-B. GPU p50 32,1 / 31,3 ms, p99 całej klatki 33,57 / 33,62 ms i PSS 917,5 / 877,8 MB. To zbiorczy wynik dla dwóch odcinków. [HANDOVER, s20](../../../HANDOVER.md#L61)
- APK diagnostyczny `24ab345392`, G3-B, bez limitu, A − B. Płoty działek `plotkit` +0,38 ms GPU p50, budynki −0,34 ms i lakier aut −0,12 ms. Wartości budynków i lakieru opisano jako szum. W starszej rundzie G3-A zmiana zasięgu 300 → 150 m dała +0,35 ms GPU i +2,41 ms CPU, a mnożnik progów LOD ×0,5 +0,22 ms GPU i +0,66 ms CPU. Diagnoza obejmowała przebiegi w portrecie, więc wartości służą tylko jako dane historyczne o czułości. [ADR 0136](../../adr/0136-a16-gpu-regression-impostor-trim.md)
- W bieżących danych profilu Low zasięg pojazdów wynosi 150 m przy skali odległości 1, wspólne maksimum polityki to 300 m, a podłoga LOD0 wynosi 16 m. Historyczne 45–300 m z ADR 0041 opisuje starszą konfigurację. [QualityProfile.asset](../../../game/Assets/_Project/Rendering/Resources/QualityProfile.asset), [WorldInstances.cs](../../../game/Assets/_Project/World/Runtime/WorldInstances.cs)

## Sesja lidera

1. Po #12 wskaż czysty, aktualny APK z kaflem `bialystok-industrial-c`. Zapisz SHA256 APK i rewizję danych. Do buildu i visual QA użyj slotu heavy z własnym `-Owner`. Uruchom Unity po zwolnieniu `artifacts/locks/PHONE_RUN`, a przed pomiarem telefonu zakończ Unity i zwolnij slot. Runner sam zajmuje `PHONE_RUN`. A16 odblokowany i w pozycji landscape, ten sam rozmiar obrazu, ustawienia i warunki zasilania w całej sesji.
2. Przejazd z limitem 30 FPS na obu odcinkach mierzy budżet. Kamery bez limitu służą do porównania kosztów przy mniejszym wpływie governora Mali. Zacznij od planów `-DryRun`, następnie powtórz każdą sesję w drugim presecie. Kadr dla danej hipotezy musi pokazywać badany materiał lub geometrię. Zmień listę kamer, jeśli obiekt nie jest widoczny w kadrach przykładowych.

```powershell
# $apk wskazuje konkretny czysty APK, $out zapisuje katalog artefaktów B-118.
$cat = 'tools/perf/gpu-ab-b118.json'
foreach ($light in 'clear','overcast') {
    & ./scripts/gpu-ab-a16.ps1 -Catalog $cat -Apk $apk -Segments A,B -Lighting $light -OutDir "$out/drive-$light" -DryRun
    & ./scripts/gpu-ab-a16.ps1 -Catalog $cat -Apk $apk -Mode Camera -Cameras g3a_eye_s0212,g3b_eye_s1282 `
        -Lighting $light -Uncapped -OutDir "$out/camera-$light" -DryRun
}
# Przeplatane warianty przy nieruchomej kamerze blisko zaparkowanych samochodów.
& ./scripts/gpu-ab-a16.ps1 -Catalog $cat -Apk $apk -Mode Camera -Cameras g3a_ext34_s0040 `
    -Variants parked-glass-off,parked-carpaint-off,parked-cars-off,vehicle-lod-half `
    -Lighting overcast -Uncapped -OutDir "$out/cars-overcast" -DryRun
# plot-kit-off uruchomić osobno na kamerze z widoczną działką.
```

3. W `REPORT.md` różnica między przebiegami to wariant − baza z tego samego bloku. Dla `rq_ab` czytaj sekcję okien B − A. Porównaj p50/p95 GPU i CPU, p50/p95/p99 klatki, klatki >40 ms, PSS i termikę. GPU p90 dla ADR 0064 policz z surowego `frametimes.csv` po odrzuceniu okresu rozgrzewki. Odrzuć przebieg bez próbek GPU, ze zmianą orientacji lub skali, błędami renderowania albo niedostarczonym przełącznikiem. Wynik poniżej rozrzutu powtórzeń raportuj jako nierozdzielony od szumu.
4. `[GPUAB]` potwierdza etykietę wariantu. Dla okien wymagaj `[PASSAB]` z właściwym kluczem i samych okien w CSV. Dla ablacji materiałów sprawdź nazwy i liczbę trafień w logu `[PASSAB] generic`, a wyłączenie przebiegu lub inny wariant shadera potwierdź w Unity. Jeśli build wyciął wariant bez `_CARPAINT`, potrzebny jest diagnostyczny APK z zachowanym wariantem na tej samej zawartości. Sprawdź obrazy A i B i statystyki. Końcowy `screen.png` sesji przeplatanej ma fazę zależną od chwili zrzutu, więc pobierz oddzielnie kadry z potwierdzoną fazą.

## Co przypisać do wyniku

| ADR | Próba i interpretacja |
|---|---|
| 0041, 0078, 0089 | `parked-glass-off` obejmuje przezroczyste szyby LOD0 wraz z pyłem na szkle. `parked-carpaint-off` mierzy całą gałąź lakieru, która obecnie zawiera film na osobówkach (0089). Rozdzielenie filmu od reszty tej gałęzi wymaga kontrolowanej zmiany w diagnostycznym shaderze. Historyczne nakładki `car_dirt_*` sprawdź tylko w obiektach, w których nadal są emitowane, np. `car_dirt_3` w `life_props.py`. |
| 0041, 0136 | `vehicle-range-45` obejmuje pojazdy i plamy kontaktowe powyżej granicy 45 m przy skali 1, w bieżącym Low domyślnie do 150 m. `vehicle-lod-half` przesuwa progi kilku LOD, a `parked-cars-off` mierzy łączny efekt usunięcia osobówek i vanów bez ich plam kontaktowych. Dla kosztu samego LOD2 potrzebna jest para z jednakowymi progami i zasięgiem, w której znika wyłącznie LOD2. |
| 0064, 0080 | `worldgi-off` wyłącza próbkowanie mapy wraz z jej udziałem w dalekich cieniach przy załadowanej mapie. PSS obejmuje mapę również w B, bo tekstura zostaje przypięta. `clouds-flat`, `haze-off` i `toe-off` mierzą osobne przełączniki, których efekt trzeba potwierdzić w danym presecie. Wynik `toe-off` opisuje wariant look 0 i może obejmować zmianę ekspozycji. Koszt samego dzielenia w toe lub `sqrt` w kabinie wymaga izolowanego porównania shadera. |
| 0081, 0094, 0097, 0107, 0114, 0124, 0163, 0170, 0171, 0180, 0190 | Zabudowa, działki, zieleń przy domach, fasady i detale dominant. `plot-kit-off` dotyczy przebiegów materiału i pozostawia siatki w świecie. Do pomiaru zmian geometrii porównaj dwa warianty tej samej sceny, zachowując pozycję budynków, ruch, pogodę i trasę. Użyj kadrów posesji z 0107/0114 oraz wieżowca `g3a_eye_s0012` i `g3a_eye_s0062`. |
| 0110, 0117, 0123, 0144, 0183, 0126 | Węzły, bariery, słupki i frontage. Kontroluj `g3a_rondo_bie_approach`, `g3b_rondo_putry_approach` oraz odcinek salonów G3-B. Porównaj tylko zmienione przebiegi lub warianty zasobów z tym samym terenem, drogą i kolizją. Sam przejazd zbiorczy daje wynik całej sceny. |

Jeśli dla grupy geometrii potrzebna jest para APK, wygeneruj ją w kopiach integracyjnych z zamrożonymi wejściami. Jedyną zmienną ma być jawny wariant porównywanych zasobów. Zapisz hash obu APK i manifestów, uruchom A–B–A oraz powtórz przy porównywalnej temperaturze. W obu wersjach użyj tej samej sondy pomiarowej i sprawdź liczbę widocznych draw/tris oraz przebiegów. Stary APK z inną zawartością nadaje się wyłącznie do porównania historycznego.

## Kontrola Unity po #12

Na tym samym imporcie High zrób pary PNG w `clear` i `overcast`. Poniższe komendy pokazują parę dla mapy GI. Ponów z osobnymi katalogami dla pozostałych istotnych ablacji. Toe sprawdź również na Low, gdzie może działać bez LUT. Przygotuj osobne APK A i B dla wariantu geometrii i obejrzyj te same kadry na telefonie po zakończeniu Unity.

```powershell
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b118-leader
if ($LASTEXITCODE) { throw 'Nie udało się zająć slotu heavy.' }
try {
    $gate = 'Data/Regions/bialystok-industrial-c/gate3_cameras.json'
    foreach ($light in 'clear','overcast') {
        & ./scripts/visual-qa.ps1 -BuildTarget Win64 -Scene WorldC_High -Tier High -Gate3 $gate `
            -Lighting $light -OutputDir "$out/visual-qa/$light/before"
        if ($LASTEXITCODE) { throw "Visual QA bazy zakończone błędem ($light)." }
        & ./scripts/visual-qa.ps1 -BuildTarget Win64 -Scene WorldC_High -Tier High -Gate3 $gate `
            -Lighting $light -Rq 'rq_worldgi=0' -OutputDir "$out/visual-qa/$light/after-worldgi-off"
        if ($LASTEXITCODE) { throw "Visual QA wariantu zakończone błędem ($light)." }
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner b118-leader
}
```

Kafel do obejrzenia i ewentualnego odświeżenia wyłącznie na potrzeby diagnostycznej pary geometrii to `bialystok-industrial-c` (G3-A i G3-B). Sam katalog A/B nie wymaga regeneracji ani importu. Do zamknięcia B-118 zapisz w jednym raporcie mierzalne różnice i nierozstrzygnięte pozycje oraz dowody dla obydwu presetów.
