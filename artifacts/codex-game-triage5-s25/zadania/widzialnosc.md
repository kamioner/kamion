# B-089 · Kontrast drogi na letnim horyzoncie

S · Po reprodukcji · codex-g5-widzialnosc-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-089 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Porównaj w High kontrast terenu z modelem widzialności po zmianie 392369b26. Przy rozbieżności popraw przeliczenie ekstynkcji w modelu. Pozostaw sezon, azymut i barwę nieba bez zmian.

## Pliki do zmiany

- `game/Assets/_Project/Rendering/Runtime/Sky/SkyModel.cs`
- `game/Assets/_Project/Tests/EditMode/SkyModelTests.cs`

## Kryterium odbioru

Zapisz profil kontrastu dla znanych dystansów w Clear i Overcast oraz wynik testu progu 2% według B-089. Oddziel zasłonięcie przez teren i odcięcie kamery od mgły. Nie ekstrapoluj pomiaru z PNG poza zasięg sceny.

Jeśli próba przechodzi na bazie, utrwal ją jako regresję i dołącz ślad. Nie zmieniaj zachowania bez wykazanego błędu.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-widzialnosc-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-widzialnosc-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
