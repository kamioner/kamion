# Czytelność przypisań kierownicy, 29.11.2026

**PASS.** Obejrzano zrzuty przed i po zmianie z Boot → Ustawienia → Sterowanie → Przypisania. Sprawdzono Klawiaturę i Pad przy 1920×1080, 1280×720 oraz 2560×1080, na profilu High w edytorze Win64.

| Rozdzielczość | Klawiatura, minimum przed → po | Pad przed → po | Pozostałe widoczne przyciski po |
| --- | ---: | ---: | ---: |
| 1920×1080 | 13 → 18 | 18 → 18 | 18 |
| 1280×720 | 12 → 16 | 16 → 16 | 16 |
| 2560×1080 | 13 → 18 | 18 → 18 | 18 |

Wartości pochodzą z `fontSizeUsedForBestFit` generatora tekstu uGUI. Szerokość klawiaturowej etykiety wzrosła z 230 do 476 jednostek Canvas. Wszystkie cztery etykiety przypisań są kompletne, wyrównane z „Gazem” i „Hamulcem” oraz rozdzielone według kierunku. Jeden dodatkowy wiersz przesuwa dalsze przypisania na przewijanej liście. Na karcie Pad pojedyncza etykieta „lewa gałka (poziomo)” ma 968 jednostek szerokości.

Kontrolne rendery DrivingLab High, clear i overcast, obejrzano osobno. W obu warunkach kamera `lab-overview` raportuje przed i po po 285 obiektów, 295 szacowanych draw calls i 14 699 trójkątów. Boot korzysta ze statycznego tła menu.

Niezależny przegląd visual-critic potwierdził PASS dla obu kart i obu par DrivingLab. Czytelność panelu 9/10, spójność układu 9/10, kompletność etykiet 10/10. Brak uwag P0–P2 w zakresie poprawki.

Zrzuty w pełnej rozdzielczości, pomiary TSV i porównania w `artifacts/codex-bindings-steer-row-s25/`. Na planszach porównawczych lewa strona pokazuje stan przed zmianą.
