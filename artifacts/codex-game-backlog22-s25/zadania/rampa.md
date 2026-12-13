# g15-rampa-s25 · B-303 · Obrys pod rampą

Fala 15 · M (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — wiedzieć, kiedy cała naczepa mieści się na stanowisku.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Vehicle/Physics/Definitions/TrailerDefinition.cs` (tylko odczyt).
Przelicz narożniki do lokalnego układu rampy. Wymiary i tolerancję podaje test.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DockEnvelope.cs`
- `game/Assets/_Project/Gameplay/DockEnvelope.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15DockEnvelopeTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15DockEnvelopeTests.cs.meta`

## Odbiór
Na obróconym prostokącie sprawdź cztery narożniki rzutu i kierunek tyłu. Przyjmij obrys na granicy, odrzuć wystający narożnik oraz wjazd przodem. Przesunięcie obu figur zachowuje wynik.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-rampa-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-rampa-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-303 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-rampa-s25/WYNIKI.md. Bez push i scalania.
