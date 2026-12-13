# B-230 · Kontrolki HUD

**PASS offline. Win64 UNVERIFIED.** Gałąź codex-g3-kontrolki-hud-s25, baza 092d75bec63f9fb220541c5949dbab42acc19908. Trzy wskazane źródła zgodne z 6da433c56. Commit testu c2e9b1aa8. Paczki #12 (c4ba86cd503d) nie uruchamiano.

## Pomiary

dotnet test tools/hud-runner/Tests przed zmianą 16/16 PASS, po 17/17 PASS. Filtr DesktopTelltalesB230Tests po zmianie 6/6 PASS. Nowy test w tools/hud-runner/Tests/DesktopTelltalesB230Tests.cs używa tego samego bufora. Po zmianie AirLow z true na false liczba ostrzeżeń spada z 2 do 1. POSTOJOWY zajmuje pierwsze miejsce, dwa kolejne są puste. To test wejścia HUD, bez symulacji pneumatyki.

Geometria według docs/reports/B-230-HUD.md i ADR 0270 oraz 0283, założone 96 DPI, pełne okno, oba lusterka, cztery tryby, 2 i 3 kafle. Pole jednej etykiety w px bez zmiany kodu gry

| Okno | 80% | 140% |
|---|---|---|
| 1280×720 | 98,40×31,20 | 109,33×34,67 |
| 640×360 | 54,67×17,33 | 54,67×17,33 |

Brak kolizji prostokątów offline. Przy 640×360 nominalne 5,33–6,67 px tekstu według procedury wymaga oceny na PNG. Nie potwierdzono zasłaniania, więc rozmieszczenie pozostało bez zmian. Cztery zestawy GIS 77/77 PASS w 70,74 s.

## Dowody i odbiór

C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g3-kontrolki-hud-s25\ zawiera before.log, after.log, b230.log (współrzędne) i gis.log. W worktree brak Tractor4x2_TRAKT.prefab i UnityPlayer.dll. Bez Unity, visual-qa i PNG. Obie fazy, czytelność polskich znaków i wygaszanie w playerze UNVERIFIED.

Lider po sprawdzeniu PHONE_RUN i zajęciu slotu heavy powinien wykonać kroki 1–4 z docs/reports/B-230-HUD.md na właściwym Win64 w DrivingLab, kabina, High clear i overcast, wszystkie kombinacje z tabeli. Zachować PNG 1:1 dla obu faz i kierunków, także po odzyskaniu ciśnienia z samym POSTOJOWY. Zapisać rozmiar klienta, DPI, skalę i wersję. Zwolnić slot w finally.
