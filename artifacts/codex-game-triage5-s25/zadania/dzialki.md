# B-176 · Poprawny licznik widocznych działek podczas jazdy

S · Wdrożenie · codex-g5-dzialki-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-176 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

HiddenFor używa pojedynczego s_Active. Uwzględnij wszystkie aktywne instancje przy wyliczeniu SceneStats dla konkretnej kamery. Wyrejestruj wyłączane instancje. Nie zmieniaj progów ani faktycznego rysowania.

## Pliki do zmiany

- `game/Assets/_Project/World/Runtime/PlotViewCull.cs`
- `game/Assets/_Project/Tests/PlayMode/WorldStreamingPlayModeTests.cs`

## Kryterium odbioru

W PlayMode załaduj dwie grupy w obu kolejnościach. Zestaw licznik z decyzjami OnBegin dla kabiny i lusterka. Po unloadzie znika tylko wkład usuniętej grupy. Pokaż zgodność obrazu i brak nowych alokacji w ustalonej jeździe.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-dzialki-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-dzialki-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
