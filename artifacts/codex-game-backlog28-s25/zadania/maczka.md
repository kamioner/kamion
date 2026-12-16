# g18-maczka-s25 · B-901 · Zachować doładowany wspólny odcinek przy zmianie trasy na Maczce

Fala 18 · L (WORKING_VALUE). Zależności obejmują B-801, P1. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Rejestruj oddzielnie ID wizyty, kafla i uchwytu odczytu. Zmień plan przed końcem aktywacji i powtórz po Ready. W raporcie pokaż oba ślady P1 oraz liczbę wywołań źródła scen.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`
- `game/Assets/_Project/World/Runtime/Streaming/RoutePrefetch.cs`
- `game/Assets/_Project/Tests/EditMode/B901Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B901Tests.cs.meta`

## Odbiór
W czasie aktywacji Maczki zamień plan A–Maczka–S8 na A–Maczka–Tykocin. Dla obu śladów P1 policz jeden odczyt i jedną aktywację wspólnego kafla. Nowa trasa dziedziczy gotowość Maczki, zapora na odnodze pozostaje do jej własnego Ready.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Użyj śladów Maczki z BACKLOG-S28 oraz atrapy źródła scen. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-maczka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-maczka-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-901 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-maczka-s25/WYNIKI.md. Bez push i scalania.
