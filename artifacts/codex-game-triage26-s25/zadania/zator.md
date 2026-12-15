# g26-zator-s25 · B-708 · Odtworzyć zator przed zatoką z niedostępnym wyjazdem

Fala 26 · M (WORKING_VALUE). Cel gracza — Poczekaj w kolejce, gdy pojazd nie może opuścić zatoki.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D103 · Tylko makieta testowa, bez importu świata, pieszych i zaparkowanych aut.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/Traffic/BayQueue.cs`, `game/Assets/_Project/Gameplay/Traffic/FollowingController.cs`, `game/Assets/_Project/Tests/PlayMode/Wave16BayQueueTests.cs`.
W teście zbuduj zajętą zatokę i kolumnę z żądaniami wjazdu. Zewnętrzną blokadę wyjazdu modeluj jako warunek wstrzymujący Release. Wywołuj Resolve dla całej grupy na krok, rejestruj ID zajmującego, odstępy i krok zwolnienia.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave26B708Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave26B708Tests.cs.meta`

## Odbiór
Zestaw próbę bez blokady z zamknięciem i ponownym otwarciem. Nie ma podwójnego przydziału ani nakładania pojazdów. Obcy agent nie zwalnia miejsca. Po odblokowaniu pierwszy uprawniony według reguły Resolve zajmuje zatokę. Odwróć kolejność żądań i porównaj ślady.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-zator-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-zator-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-708 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-zator-s25/WYNIKI.md. Bez push i scalania.
