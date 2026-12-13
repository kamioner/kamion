# B-233 · Pełne polecenia głosowe GPS

M · Wdrożenie · codex-g5-glos-gps-s25

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* oraz wiersz B-233 w docs/owner/BACKLOG-S21.md wraz z odsyłaczami.

Step pomija brakujący klip. Porównaj klucze emitowane przez NavVoice z manifestem i WAV. Odrzuć niekompletny import przed zastąpieniem banku. Zabezpiecz kolejkę przed odtworzeniem urwanego manewru.

## Pliki do zmiany

- `game/Assets/_Project/Editor/Audio/GpsVoiceImporter.cs`
- `game/Assets/_Project/Core/Navigation/NavVoicePlayer.cs`
- `game/Assets/_Project/Tests/EditMode/NavVoicePlayer0328Tests.cs`

## Kryterium odbioru

Usuń z kopii środkowy klip. Import wskazuje klucz i zachowuje poprzedni bank. W próbie z uszkodzonym bankiem kolejny pełny skręt słychać raz. Dla pełnego banku Missing pozostaje zerem. Dołącz wykaz różnic i odsłuch.

## Dowody

Pracuj we własnym worktree na pierwszym planie. Po kroku commit WIP i wpis do STATUS.md. Raport z SHA, komendami, liczbami przed i po oraz ograniczeniami zapisz w artifacts/codex-g5-glos-gps-s25/WYNIKI.md. Niepewne wyniki oznacz UNVERIFIED. Python dla pytest i generatorów tylko przez wgpy.cmd. Bez zmian ustawień projektu, pakietów, asmdef, danych współdzielonych i kafli tile-*.
Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g5-glos-gps-s25. Zwolnij przez -Release z tym samym Pool i Owner. Przy zmianie obrazu wykonaj visual-qa High clear i overcast przed i po z tej samej kamery, obejrzyj PNG. Zachowaj zielone bramki GIS.
