# B-067 · Kolor lamp przy zapadającym zmroku

M · Po reprodukcji · codex-g5-klosze-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-067 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Użyj macierzy B-067 i pomiaru obszarów kloszy z ADR 0181. Wyizoluj bielenie kierunkowskazów lub zanik pozycyjnych po włączeniu halo. Koryguj wyłącznie potwierdzony problem sterowania emisją lub halo. Nie zmieniaj oświetlenia asfaltu.

## Pliki do zmiany

- `game/Assets/_Project/Vehicle/Runtime/TruckLights.cs`
- `game/Assets/_Project/Rendering/Shaders/TruckLampHalo.shader`
- `game/Assets/_Project/Tests/EditMode/TruckLampLensTests.cs`

## Kryterium odbioru

Porównaj wyłączone, pozycyjne, awaryjne i przeciwmgłowe w Dusk Low/High przy stałej ekspozycji. Załącz pomiary barwy i jasności według raportu oraz test soczewki. Odróżnij próbę wycinkową od pełnej macierzy.

Jeśli próba przechodzi na bazie, utrwal ją jako regresję i dołącz ślad. Nie zmieniaj zachowania bez wykazanego błędu.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-klosze-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-klosze-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
