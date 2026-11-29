# codex-bindings-steer-row-s25

**PASS dla układu.** W Boot → Ustawienia → Sterowanie → Przypisania karta Klawiatura pokazuje „Kierownica w lewo” (A, Strzałka w lewo) i „Kierownica w prawo” (D, Strzałka w prawo). Karta Pad pokazuje pojedynczy wiersz z osią lewej gałki.

| Rozdzielczość | Minimum Klawiatura przed → po | Pad przed → po | Pozostałe widoczne przyciski po |
| --- | ---: | ---: | ---: |
| 1920×1080 | 13 → 18 | 18 → 18 | 18 |
| 1280×720 | 12 → 16 | 16 → 16 | 16 |
| 2560×1080 | 13 → 18 | 18 → 18 | 18 |

- Rozmiar raportowany przez generator uGUI. Szerokość etykiety klawiaturowej 230 → 476 jednostek Canvas. Dodatkowy wiersz przesuwa dalsze przypisania na przewijanej liście.
- Win64 PlayMode Boot 6/6 przed i po. EditMode `PadKeyboardInputTests` 65/65. Cztery zestawy budżetowe GIS 62/62 w 73,03 s.
- Obejrzano 12 zrzutów przypisań oraz 4 rendery DrivingLab High clear/overcast. Niezależny visual-critic dał PASS dla obu kart i obu warunków. Kamera `lab-overview` przed i po pokazuje po 285 obiektów, 295 szacowanych draw calls i 14 699 trójkątów.
- Dowody w `before/`, `after/` i `preview/`. [Klawiatura 1920×1080](preview/1920x1080-klawiatura-przed-po.png) · [Pad 1920×1080](preview/1920x1080-pad-przed-po.png).
- W `game/Assets/_Project/` zmieniono `UI/InputBindingsPanel.cs` i `Tests/PlayMode/BootSceneTests.cs`. Dokumentacja obejmuje ADR 0264, `docs/reports/visual/2026-11-29-bindings-steer-row.md`, `STATUS.md` i ten raport.
- Sprawdzenie w edytorze Win64. Próba fizycznego pada, Android i osobny build playera poza wykonaną walidacją.
- Lider może przejrzeć `git diff main...codex-bindings-steer-row-s25` i po integracji sprawdzić obie karty w następnym buildzie Win64.
