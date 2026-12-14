# g20-zabudowa-s25 · B-510 · Wybrać pojazd pasujący do ładunku przed dojazdem do firmy

Fala 20 · S (WORKING_VALUE). Cel gracza — Wybrać pojazd pasujący do ładunku przed dojazdem do firmy.
Zależności S24 — Łapy, Mońki A, Augustów A. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/ManifestLoad.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Źródła research/podlasie/monki/README.md A, miasteczka/WYNIKI-grupa2.md Łapy i augustow/WYNIKI.md A. Zwróć listę brakujących cech, bez marek. Sprawdź również zgodność syntetycznej chłodni.
Adresy, bramy i przejezdność pozostają UNVERIFIED. Firmy fikcyjne. Geometrię i ładunki testowe oznacz WORKING_VALUE.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CargoFit.cs`
- `game/Assets/_Project/Gameplay/CargoFit.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24CargoFitTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24CargoFitTests.cs.meta`

## Odbiór
Zestaw wymagane cechy przewozu z deklaracjami naczepy. Firanka przyjmuje paletowy osprzęt, odrzuca twaróg wymagający chłodzenia i luźne zrębki bez odpowiedniej zabudowy. Brak danych odróżnij od odmowy. Bez tworzenia nowych pojazdów.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-zabudowa-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-zabudowa-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-510 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-zabudowa-s25/WYNIKI.md. Bez push i scalania.
