# g18-wiata-s25 · B-409 · Boczny załadunek w Grajewie

Fala 18 · M (WORKING_VALUE). Cel gracza — Podstawić naczepę bokiem pod wiatę w Grajewie.
Zależności S23 — Grajewo, Wiórowa. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Gameplay/DockEnvelope.cs`.
Przeczytaj research/podlasie/grajewo/WYNIKI.md, Wiórowa. Sprawdź również obrócony układ lokalny wiaty. Nie kopiuj rzeczywistych marek. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. Firma fikcyjna. Geometria i dostęp HGV pozostają UNVERIFIED.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/SideBay.cs`
- `game/Assets/_Project/Gameplay/SideBay.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18SideBayTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18SideBayTests.cs.meta`

## Odbiór
Na prostokącie wiaty sprawdź dostęp do oznaczonego boku naczepy. Obrót o pół obrotu zachowuje obrys, ale blokuje dostęp. Odsłonięcie właściwego boku przywraca odbiór płyt.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-wiata-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-wiata-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-409 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-wiata-s25/WYNIKI.md. Bez push i scalania.
