# g19-widok-s25 · B-442 · Zapamiętanie listy

Fala 19 · S (WORKING_VALUE). Cel gracza — Zapamiętać wybór widoku listy miejscowości na PC.
Zależności S23 — B-437, magazyn ustawień PC. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Core/Settings/PcSettingsData.cs`. Poza listą zapisu tylko odczyt.
Po scaleniu B-437 połącz stan listy z PcSettingsStore przez osobny adapter UI. Użyj izolowanego magazynu. Sprawdź oba stany po ponownym utworzeniu widoku i porównaj plan oraz pozostałe ustawienia przed i po migracji.
Stosuj ADR 0283 i docs/design/HUD-MENU-PC-0283.md. Sprawdź fokus, kontrast i czytelność na 16:9 oraz 32:9.
Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/Settings/PcSettingsData.cs`
- `game/Assets/_Project/UI/Navigation/VisitPreference.cs`
- `game/Assets/_Project/UI/Navigation/VisitPreference.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave19VisitPreferenceTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19VisitPreferenceTests.cs.meta`

## Odbiór
Zapisz zwinięcie listy B-437 i odczytaj po restarcie. Starszy JSON bez pola zachowuje dotychczasowy układ, reset przywraca domyślny widok bez wyczyszczenia planu.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-widok-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-widok-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-442 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-widok-s25/WYNIKI.md. Bez push i scalania.
