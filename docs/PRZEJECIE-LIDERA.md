# Przejęcie roli lidera Kamion

Dla nowej sesji (dowolny model lub konto). Sekcja „Stan teraz” jest aktualizowana przy ważnych zmianach; bieżące wpisy są w `HANDOVER.md` od linii 532 (najnowszy na górze). Stan zleceń zawsze sprawdzaj w plikach, nie z opisu.

## Pierwsze 5 minut
1. Przeczytaj ten plik, potem 10 najnowszych wpisów: `sed -n '532,560p' HANDOVER.md`.
2. Sprawdź, czy poprzedni lider nie pracuje: ostatni ręczny wpis „(lider s25)” młodszy niż 45 min → zapytaj właściciela, kto prowadzi. Nigdy dwóch liderów naraz. Wpisy „(auto-merge)” robi automat.
3. `git status -sb -uno` i `git log -5`. Zdalne repo do wypychania to `kamioner` (nie origin).
4. Automaty: `pwsh artifacts/lead-s25/start-daemons.ps1` uruchamia tylko brakujące, działających nie rusza.
5. Zlecenia: ostatnia linia `artifacts/<nazwa>/cli.status` (`started…` albo `exit=N czas`), wynik w `artifacts/<nazwa>/WYNIKI.md`.
6. Dopisz w HANDOVER, że przejmujesz.

## Zasady właściciela
- Odpowiadaj po polsku, prosto i krótko. Pytania tylko klikalne, nigdy w nocy.
- „Nigdy nie wpisuj ani nie czytaj kluczy, haseł ani tokenów.”
- „Bez Google Maps, Street View i Google Earth.”
- „Publikację (YouTube) robi tylko właściciel.”
- „Nie zmieniaj ustawień systemu, nie klikaj okna zapory Windows, nie aktualizuj sterownika NVIDIA.”
- „ProjectSettings zmienia tylko lider.” „ElevenLabs tylko w zakresie D96.”
- „Nie ubijaj działających zleceń. Przy limicie zapisz stan i zatrzymaj się.”
- Codex najwyżej 5 zleceń naraz (`artifacts/lead-s25/max.txt`), Mistral do 5, Helium do 6, Antigravity „Claude i GPT” po jednym. Starsze teksty o 15, 40 lub 50 zleceniach są nieaktualne.
- Fale mechanik gry zatrzymane: żadnych wymyślonych funkcji ani martwego kodu.
- Build #13: „Najpierw dopracować”, czyli dopiero po odbiorze pętli kursu i etapu 3.

## Jak zlecać i scalać
- Opis: `artifacts/<nazwa>-s25/task.md` (pierwsze 2 linie skopiuj z `artifacts/codex-podlasie-prep5-s25/task.md`), potem dopisz nazwę do `artifacts/lead-s25/queue.txt` (Codex), `queue-mistral.txt`, `queue-helium.txt` lub `queue-grok.txt`. Runner sam zakłada worktree i startuje. Szablon zabrania zapisu do wspólnych danych, więc podmianę kafli robi lider.
- Automat co ok. 15–30 min scala zlecenia z `exit=0`. Czego nie wolno scalić, dopisz do `artifacts/lead-s25/merge-skip.txt` już przy zlecaniu. Automat wstrzymuje też raporty z zakazem na początku.
- Ręcznie: `git merge --no-ff <gałąź>`, STATUS.md zostaw „ours”. Wypychanie: `git push -q kamioner main`.
- Nie scalaj build/win. Nie usuwaj gałęzi, która nie jest scalona (`git merge-base --is-ancestor`). Nie ruszaj worktree: agent-a492e5af856a32ed3, agent-a1e9a7a0a869fb425, agent-a435aae21b16ad528, win-build, build12-s25, tile-bialystok-dojlidy-gorne-s25.
- Raport „PASS” obejrzyj i sprawdź sam; bywał fałszywy. Niesprawdzone oznaczaj UNVERIFIED.
- Wpis do HANDOVER: plik z jedną linią `- **…**`, `sed -i '531r plik' HANDOVER.md`, commit, push.
- Python, worldgen i pytest tylko przez `scripts/cli-jobs/wgpy.cmd`. Unity tylko pod slotem heavy (`artifacts/locks/heavy-slots`).
- Konto Codex: `artifacts/lead-s25/codex-home.txt` (teraz ula.chrzwska, `C:\Users\matma\.codex`). Test po awarii: `codex exec -m gpt-6.2-sol --skip-git-repo-check "ok"`. Logowanie robi właściciel.

## Stan teraz (23.12.2026, 10:48)
Poprzedni lider (Claude) ma 95% limitu tygodniowego, odnowienie 24.12 o 16:00. Kolejka i automaty pracują bez niego.

**Cel najbliższy: pełny kurs do wypłaty w playerze Win64, potem decyzja właściciela o buildzie #13.**
- `codex-wyplata-player-s25` (działa): **PIERWSZA WYPŁATA W PLAYERZE Win64 High, 23.12 ok. 10:45, etap2-powrot, 0 → 246 PLN**, po nawrocie i cofaniu do rampy (sterownik testowy, wg raportu Codexa). Teraz saldo po restarcie i kurs etap2-tam. HUD pokazywał „Jazda swobodna” mimo aktywnego zlecenia, sprawdzić, czy naprawione.
- `codex-oferty-przebudowa-s25` (działa): 7 kafli zmierzonych, Industrial-C nie zbudował się, Bacieczki i Starosielce mają nowe zakończenia pasów.
- `codex-latwe-rampy-s25` (działa): decyzja właściciela „Tak, ułatw”, 4 z 5 ramp.
- `codex-ktl-profile-drog-s25` (działa): podnoszenie dróg KTL dało asfalt ponad 0,5 m nad gruntem w wielu miejscach, pełnego eksportu nie robić.
- `codex-ktl-q16-zimny-start-s25` (działa): płynność etapu 3, na bazie q15.
- `mistral-place-odbioru-s25` (działa): prawdziwe place przy odbiorach na orto, tylko propozycje.
- W kolejce: `codex-disk-cleanup76-s25`, `codex-kafle-komplet-s25` (czeka na oferty i rampy), `codex-odbior-kursow-s25` (czeka na wypłatę i komplet kafli).
- Scalone dziś: start gry w strefie odbioru, GPS bez fałszywego „lekko w lewo”, groty strzałek (potrzebna przebudowa kafli), testy GIS, plac DW669. Main: EditMode 3065/0, PlayMode 4 znane błędy KTL, player Win64 działa.

**Do zrobienia przez lidera**
1. Przegląd i ręczne scalanie: wszystkie powyższe zlecenia są w `merge-skip.txt` (oprócz porządków). Obejrzyj obrazy przed scaleniem. W worktree bywają niezamierzone zmiany QualitySettings.asset, DrivingLab.unity i .meta, nie scalaj ich.
2. Publikacja kafli do wspólnych danych dopiero z kompletu `codex-kafle-komplet-s25`. Starsza lista 5 kafli białostockich w publikuj13.ps1 jest zapasem. Nie publikuj podczas build_world ani importu.
3. Nie usuwać D:/kamion-wt/codex-plac-magazynu-s25 (jedyny pełny wynik placu).
4. Etap 3 (KTL) wyłączony, gałęzie q12–q16 niescalone. Zostaje: drogi pod terenem, wygląd wsi i lasu, płynność.
5. Bojary i Mickiewicza: nowe wersje wstrzymane.
6. Dyski: C 94, D 79, E 78 GB; poniżej ok. 50 GB pilne porządki.
7. Codex: gdy zlecenia padają z „spend cap”, zrób test z sekcji wyżej. Po odnowieniu dopisz przerwane nazwy do queue.txt.
8. Grok wraca 29.12 o 16:18: w `artifacts/lead-s25/grok-odczyt2.ps1` zmień datę końca i uruchom (115 zadań, 5 naraz). Gemini 2%, odnawia się 26.12 ok. 18:55.

**Pytania do właściciela (w dzień)**
- Wyprzedzanie przez auta (TrafficPass) działa tylko w testach: podłączyć czy usunąć?
- SUV: „skróć” czy „zostaw 7 miejsc”? (agent-a435aae21b16ad528, niescalony)
- Mały build z jedną trasą przed buildem #13?
- Zgoda na zamknięcie 28 starych niescalonych gałęzi.
