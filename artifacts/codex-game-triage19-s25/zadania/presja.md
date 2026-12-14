# g19-presja-s25 · B-443 · Priorytet podłoża

Fala 19 · L (WORKING_VALUE). Cel gracza — Utrzymać płynność podczas jazdy przez gęste miasteczka.
Zależności S23 — B-402, B-415. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/StreamingPolicy.cs`. Poza listą zapisu tylko odczyt.
Zasil StreamingPolicy tym samym śladem żądań w obu wariantach. Użyj AxleResidency i PortalReserve. Raportuj szczyt kosztu, opóźnione dekoracje i brakujące kolizje pod osiami. Według ADR 0266 wynik syntetyczny nie zamyka bramki wydajności Windows Player.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19SceneryPressureTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19SceneryPressureTests.cs.meta`

## Odbiór
Przy syntetycznym przekroczeniu budżetu odłóż odległe dekoracje przed podłożem pod osiami. Po ustaniu presji przywróć je bez powielania żądań. Porównaj maksymalną sumę kosztów przed i po.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-presja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-presja-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-443 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-presja-s25/WYNIKI.md. Bez push i scalania.
