# Przejęcie roli lidera Kamion

Dla nowej sesji (dowolny model lub konto). Sekcja „Stan teraz” jest aktualizowana przy ważnych zmianach; bieżące wpisy są w `HANDOVER.md` od linii 532 (najnowszy na górze). Stan zleceń zawsze sprawdzaj w plikach, nie z opisu.

## Pierwsze 5 minut
1. Przeczytaj ten plik, potem 10 najnowszych wpisów: `sed -n '532,560p' HANDOVER.md`.
2. Sprawdź, czy poprzedni lider nie pracuje: ostatni ręczny wpis „(lider s25)” młodszy niż 45 min → zapytaj właściciela, kto prowadzi. Nigdy dwóch liderów naraz. Wpisy „(auto-merge)” robi automat.
3. `git status -sb -uno` i `git log -5`. Zdalne repo do wypychania to `kamioner` (nie origin).
4. Automaty: `pwsh artifacts/lead-s25/start-daemons.ps1` uruchamia tylko brakujące, działających nie rusza.
5. Zlecenia: ostatnia linia `artifacts/<nazwa>/cli.status` (`started…` albo `exit=N czas`), wynik w `artifacts/<nazwa>/WYNIKI.md`.
6. Dopisz w HANDOVER, że przejmujesz.
7. Ustaw własną kontrolę co 30 minut. Wiadomości „BUDZIK” i stary tekst o 40–50 zleceniach są nieaktualne.

## Zasady właściciela
- Odpowiadaj po polsku, prosto i krótko. W każdym raporcie podawaj zużycie limitów (`uv run --no-project python artifacts/lead-s25/uzycie.py`, `agy usage`, Claude). Pytania tylko klikalne, nigdy w nocy.
- „Nigdy nie wpisuj ani nie czytaj kluczy, haseł ani tokenów.”
- „Bez Google Maps, Street View i Google Earth.”
- „Publikację (YouTube) robi tylko właściciel.”
- „Nie zmieniaj ustawień systemu, nie klikaj okna zapory Windows, nie aktualizuj sterownika NVIDIA.”
- „ProjectSettings zmienia tylko lider.” „ElevenLabs tylko w zakresie D96.”
- „Nie ubijaj działających zleceń. Przy limicie zapisz stan i zatrzymaj się.”
- Codex najwyżej 15 zleceń naraz (właściciel 23.12 22:25; `artifacts/lead-s25/max.txt`), Mistral do 5, Helium do 6, Antigravity „Claude i GPT” po jednym. Starsze teksty o 15, 40 lub 50 zleceniach są nieaktualne.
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
- Konto Codex: `artifacts/lead-s25/codex-home.txt` (od 23.12 22:12 nowe zlecenia: info@communica.be, `C:\Users\matma\.codex-3`; ula.chrzwska = `.codex`, limit się kończy; matmaxalez94 = `.codex-2`, limit). Test po awarii: `codex exec -m gpt-6.2-sol --skip-git-repo-check "ok"` z ustawionym CODEX_HOME. Logowanie robi właściciel (artifacts/lead-s25/codex3-login.ps1).

## Stan teraz (23.12.2026, 12:10, prowadzi lider s26)
**24.12 13:25:** 31 z 31 kafli gotowych i sprawdzonych sumami, codex-odbior-nowe-kafle jedzie kursy na prywatnym zestawie 27 + 4. Lider kontroluje rzadko (limit Claude 72%). Plan dalej w HANDOVER z 24.12 13:2x.
**24.12 4:00:** kafle-komplet buduje 31 kafli (od 3:31), codex-kafle-poprawki 4 kafle z najnowszymi poprawkami; publikować tylko wspólny manifest 27 + 4 po obejrzeniu. Potem codex-odbior-kursow i pomiar na wolnej maszynie, potem pytanie o #13.
**23:05:** scalone zapis-na-szwie, zaciecia-kafli, podejscie-rampa; sprawdza je codex-main-unity3. rozwidlenia-znak trzymać na gałęzi do po #13. Codex ula 98%, nowe zlecenia na .codex-3. Antigravity na maksa po resecie (właściciel).

**19:10:** kod szerszych dróg jest w main (do 549a388f2f plus poprawka linii d0b6d1ba2a), żeby kafle-komplet od razu z niego budował; dowodu z kafli jeszcze nie ma, nie publikować przed raportem codex-szersze-drogi. Resztę tej gałęzi (test, ADR) scalić po przeglądzie. Przed #13 zmierzyć zatrzymania obrazu na wolnej maszynie.
**16:40:** wypłata i 4 łatwiejsze rampy są w main; doki pasują tylko do nowych kafli, nie budować gry na starych. codex-szersze-drogi działa. Zatrzymania obrazu do 19 s bada mistral-zatrzymania-obrazu. KTL: eksport profili wstrzymany.
**15:20, PRIORYTET WŁAŚCICIELA: szersze drogi dla TIR-a.** Pomiar gotowy (artifacts/mistral-waskie-drogi-pomiar-s25, gałęzi nie scalać), poprawka codex-szersze-drogi pierwsza w kolejce; po nich przebudowa kafli tras. Komplet budowany teraz ma stare szerokości. E ok. 69 GB.
**15:00:** oba kursy etapu 2 od nowej gry na jednym profilu: 0 → 246 → 497 PLN, z zapisami i restartami (p42–p47), na starych kaflach; wyplata-player robi testy końcowe, potem przegląd i ręczne scalenie.
**14:30:** etap2-powrot ze startu w strefie odbioru do 246 PLN i restartu przy rampie przeszedł (p42–p44), etap2-tam w toku; kafle 31 z 31 zbudowane, trwają testy i szwy; E 52 GB.
**14:05:** kafle 30 z 31 (Industrial-C w toku), ale zbudowane bez poprawki _drop_collinear_tris, dw669-wiadukt trzeba zbudować z main; nowy player jedzie kurs od zera; E 53 GB.
**13:30:** etap2-powrot od nowej gry do 246 PLN i restartu przeszedł (p38–p41, logi); player buduje się ponownie ze startem przy odbiorze.
**13:00:** oba kursy etapu 2 wypłacone w playerze (246 + 251 = 497 PLN, saldo po restarcie OK, sprawdzone na zrzutach); trwa przejazd od nowej gry na jednym profilu (p38). Kafle 29 z 31, przed publikacją obejrzeć nowe ślepe pasy: bacieczki 2, starosielce 1, s8-01 1, s8-03 1. Industrial-C padł na strażniku ścieżek E: w build.py. E 57 GB.
**Sprawdzone przez s26 o 12:10:** automaty 11/11 działają. Wypłata 246 PLN (etap2-powrot) jest widoczna na zrzutach playera (`qa1.jpg` w worktree wyplata-player); saldo po restarcie znane tylko ze STATUS.md. Realnie liczą dwa zlecenia (wyplata-player: build playera; oferty-przebudowa: kafle s8-08, 09, 11), a latwe-rampy, ktl-profile-drog i kafle-komplet na nie czekają. Place odbioru od Mistrala: obejrzane 2 z 5 planów, nie wdrażać bez poprawek (wielokąt etap2-powrot wchodzi na żywopłot, ogrodzenie i pole). Q16: obejrzany jeden arkusz, bez scalenia, las nadal powtarzalny.

Niżej opis z przekazania o 11:55:
Właściciel 23.12 zdecydował: pracę lokalnie przejmuje inna sesja na innym koncie. Poprzedni lider (s25) już nie prowadzi, nie czekaj 45 minut. Kolejka i automaty pracują dalej same. Pamięć poprzedniej sesji: `C:\Users\matma\.claude\projects\C--KAMION-PRZENOSINY\memory\MEMORY.md` (ten sam komputer).

**Cel najbliższy: pełny kurs do wypłaty w playerze Win64, potem decyzja właściciela o buildzie #13.**
- `codex-wyplata-player-s25` (działa): **pierwsza wypłata w playerze Win64 High, 23.12 ok. 10:45, etap2-powrot, 0 → 246 PLN** (sterownik testowy, wg raportu Codexa, lider nie sprawdził dowodów). Teraz etap2-tam: zestaw uderzył w zaporę Closure_19_secondary na dw678-05, bo importer zapisywał tylko pierwsze z dwóch przecięć granicy przez drogę w556063115. Poprawka napisana, EditMode 3/3, trwa ponowny import i próba. Sprawdzić też: saldo po restarcie, HUD „Jazda swobodna” przy aktywnym zleceniu, uskok linii GPS przy słupku i barierze.
- `codex-oferty-przebudowa-s25` (działa od 04:57, buduje w partiach, log milczy godzinami): postęp w .claude/worktrees/codex-oferty-przebudowa-s25/artifacts/codex-oferty-przebudowa-s25/*.log. Industrial-C nie zbudował się, Bacieczki i Starosielce mają nowe zakończenia pasów.
- `codex-latwe-rampy-s25` (działa): decyzja właściciela „Tak, ułatw”, 4 z 5 ramp. dw678-06 zbudowany prywatnie, próg 13 → 1 cm; tykocin i wiadukt czekają na koniec oferty-przebudowa.
- `codex-ktl-profile-drog-s25` (działa): podnoszenie dróg KTL dało asfalt ponad 0,5 m nad gruntem w wielu miejscach, pełnego eksportu nie robić.
- `codex-ktl-q16-zimny-start-s25`: exit=0, wczytywanie lasu 26 → 1,3 ms, zostały 2 klatki powyżej 33 ms na przejazd, BEZ zgody na włączenie etapu 3. Niescalone, nieprzejrzane na obrazach.
- `mistral-place-odbioru-s25`: exit=0, przy 5 z 5 firm jest prawdziwy plac, w kaflach brakuje go 4 razy. `propozycje.yaml` i obrazy do obejrzenia, nic nie wdrożone. Właściciel jeszcze nie pytany.
- `codex-kafle-komplet-s25` (działa, czeka na oferty i rampy). W kolejce: `codex-odbior-kursow-s25` (czeka na wypłatę i komplet kafli).
- Scalone dziś: start gry w strefie odbioru, GPS bez fałszywego „lekko w lewo”, groty strzałek (potrzebna przebudowa kafli), testy GIS, plac DW669. Main: EditMode 3065/0, PlayMode 4 znane błędy KTL, player Win64 działa.

**Do zrobienia przez lidera**
1. Przegląd i ręczne scalanie: wszystkie powyższe zlecenia są w `merge-skip.txt` (oprócz porządków). Obejrzyj obrazy przed scaleniem. W worktree bywają niezamierzone zmiany QualitySettings.asset, DrivingLab.unity i .meta, nie scalaj ich.
2. Publikacja kafli do wspólnych danych dopiero z kompletu `codex-kafle-komplet-s25`. Starsza lista 5 kafli białostockich w publikuj13.ps1 jest zapasem. Nie publikuj podczas build_world ani importu.
3. Wynik placu: artifacts/codex-plac-magazynu-s25/final_s25 (6 plików, SHA zgodne), NIE usuwać; worktree już nie ma. Nowe foldery chronione dopisywać też do zadań porządków (codex-disk-cleanup*, codex-podlasie-produkty*).
4. Etap 3 (KTL) wyłączony, gałęzie q12–q16 niescalone. Zostaje: drogi pod terenem, wygląd wsi i lasu, płynność.
5. Bojary i Mickiewicza: nowe wersje wstrzymane.
6. Dyski: C 106, D 82, E 65 GB; poniżej ok. 50 GB pilne porządki.
7. Codex: gdy zlecenia padają z „spend cap”, zrób test z sekcji wyżej. Po odnowieniu dopisz przerwane nazwy do queue.txt.
8. Grok wraca 29.12 o 16:18: w `artifacts/lead-s25/grok-odczyt2.ps1` zmień datę końca i uruchom (115 zadań, 5 naraz). Gemini 2%, odnawia się 26.12 ok. 18:55.

**Pytania do właściciela (w dzień)**
- Wyprzedzanie przez auta (TrafficPass) działa tylko w testach: podłączyć czy usunąć?
- SUV: „skróć” czy „zostaw 7 miejsc”? (agent-a435aae21b16ad528, niescalony)
- Mały build z jedną trasą przed buildem #13?
- Zgoda na zamknięcie 28 starych niescalonych gałęzi.
