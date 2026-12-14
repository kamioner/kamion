# g15-klatki-s25 · B-315 · Płynność przy dostawie

Fala 15 · M (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — wykryć przycięcia dokładnie w chwili przyjęcia i wypłaty.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Telemetry/PcMetricsMath.cs` (tylko odczyt).
Użyj indeksów klatek z jednego przebiegu. Bez zmian formatu frames.csv i progów budżetu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Telemetry/DeliveryFrameWindow.cs`
- `game/Assets/_Project/Telemetry/DeliveryFrameWindow.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15DeliveryFrameWindowTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15DeliveryFrameWindowTests.cs.meta`

## Odbiór
Przypisz syntetyczne czasy klatek do nazwanych przedziałów od początku włącznie do końca wyłącznie. Wstrzyknięty skok na granicy ma trafić tylko do kolejnego etapu. Raportuj liczbę i maksimum, pusty etap oznacz jako brak danych.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-klatki-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-klatki-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-315 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-klatki-s25/WYNIKI.md. Bez push i scalania.
