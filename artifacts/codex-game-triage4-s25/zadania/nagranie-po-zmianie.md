# B-165 · Poprawne tempo nagrania po zmianie urządzenia

S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

W OnConfigChanged zamknij zapis przy zmianie częstotliwości mimo tej samej liczby kanałów. Odgrodź nowe bloki przed zapisem i domknij WAV oraz plik synchronizacji poza wątkiem audio. Nie zatrzymuj odtwarzania gry.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/Gameplay/GameAudioRecorder.cs`
- `game/Assets/_Project/Tests/EditMode/AudioRecorderTests.cs`

## Odbiór

Podaj dwa bloki stereo o różnych częstotliwościach. WAV zawiera wyłącznie próbki pierwszego formatu, a liczba ramek i czas odpowiadają metadanym. Niezmieniony format nagrywa dalej. Sprawdź ponowny start i odsłuch.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-165. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-nagranie-po-zmianie-s25/WYNIKI.md.
