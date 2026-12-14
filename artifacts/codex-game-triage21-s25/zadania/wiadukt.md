# g21-wiadukt-s25 · B-539 · UnderpassMix

Fala 21 · M (WORKING_VALUE). Cel gracza — Słyszeć zmianę pogłosu pod wiaduktem.
Zależności — syntetyczna makieta piętrowa. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Audio/AmbientAudio.cs`. Poza listą zapisu tylko odczyt. Wygeneruj dwa przejazdy o wspólnej projekcji poziomej. Wyznacz strefę z wysokości słuchacza względem przęsła. Zachowaj ustawienia gracza.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Audio/UnderpassMix.cs`
- `game/Assets/_Project/Audio/UnderpassMix.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave21UnderpassMixTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave21UnderpassMixTests.cs.meta`
- `game/Assets/_Project/Audio/AmbientAudio.cs`

## Odbiór
Unity. Przejedź pod i po tym samym wiadukcie. Tylko pod nim zmienia się udział odbić. Nakładanie stref nie sumuje wzmocnienia. Po wyjeździe wraca miks bazowy.
Dla identycznego wejścia zapisz udział odbić i szczyt sygnału na obu poziomach, na styku stref i poza nimi. Dołącz odsłuch porównawczy.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-wiadukt-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-wiadukt-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-539 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-wiadukt-s25/WYNIKI.md. Bez push i scalania.
