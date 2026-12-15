# Fala 22 · 15.12.2026

Baza 7caa98b69. Po falach 20 i 21 pozostało 20 z 45 pozycji S24. Żadna nie spełnia wszystkich warunków startu. Szkice w zadania/wstrzymane nie są kolejką wykonawczą.

| Szkic | Zależności S24 | Co sprawdzić przed startem |
|---|---|---|
| [B-519 szew](zadania/wstrzymane/szew.md) | B-515–516 | Decyzja o podziale pakietów i odbiór KTL-18 |
| [B-521 alias](zadania/wstrzymane/alias.md) | B-505 | Zgoda na łączenie historii |
| [B-522 wynik](zadania/wstrzymane/wynik.md) | B-506, B-322, B-424 | Brak FuelLedger z B-322 |
| [B-523 palety](zadania/wstrzymane/palety.md) | B-318–319, B-510 | Decyzja o częściowych wydaniach |
| [B-524 tara](zadania/wstrzymane/tara.md) | B-510, Mońki A | Zatwierdzenie ważenia, zabudowy i placu Mońki A |
| [B-525 chlodnia](zadania/wstrzymane/chlodnia.md) | B-510, Łapy | Zatwierdzenie chłodni i danych Łap |
| [B-526 limit](zadania/wstrzymane/limit.md) | B-333, B-506 | Potwierdzenie B-333 oraz decyzja o kroku i zaokrągleniu |
| [B-528 luk](zadania/wstrzymane/luk.md) | AI-05–09, B-183 | Brak TrafficBay i TrafficBus |
| [B-529 kolejka](zadania/wstrzymane/kolejka.md) | AI-10–12, 21–22, B-516 | Brak TrafficPortal i TrafficRetire |
| [B-530 pas](zadania/wstrzymane/pas.md) | AI-10–12, 15–16 | Brak TrafficPlayer i TrafficPass |
| [B-531 rondo](zadania/wstrzymane/rondo.md) | AI-13, 20 | Brak TrafficCircle i TrafficPool |
| [B-532 awaria](zadania/wstrzymane/awaria.md) | AI-14–15, 23–24 | Decyzja o awariach oraz brak TrafficSnapshot i TrafficScenario |
| [B-533 glos](zadania/wstrzymane/glos.md) | AI-16, 20, 25, B-439 | Brak TrafficPass, TrafficPool i TrafficMetrics |
| [B-537 wiata](zadania/wstrzymane/wiata.md) | B-311, B-330 | Brak potwierdzenia B-330 po B-320 |
| [B-538 slonce](zadania/wstrzymane/slonce.md) | B-312, B-329 | Brak potwierdzenia B-329 po B-320 |
| [B-540 mikser](zadania/wstrzymane/mikser.md) | B-533, ustawienia PC | Najpierw odbiór B-533 |
| [B-541 powrot](zadania/wstrzymane/powrot.md) | UI-02, 06, 16 | Potwierdź odpowiedniki starego planu UI w D105 i odbierz finanse M05 |
| [B-542 monitor](zadania/wstrzymane/monitor.md) | UI-01–02, 08–10 | Potwierdź odpowiedniki UI i odbierz GPS z M08 |
| [B-543 zasieg](zadania/wstrzymane/zasieg.md) | B-511, UI-08–09 | Brak M08 i M09 oraz akceptacji treści HUD |
| [B-544 zapis](zadania/wstrzymane/zapis.md) | B-514, B-320 | Brak DeliveryRecovery z B-320 |

## Kolejność dla lidera

1. Nie uruchamiać rekurencyjnie zadania/. Najpierw przywrócić kolejkę B-320 i B-322 z fali 16. Po odbiorze B-320 sprawdzić B-544 oraz ścieżki B-329 → B-538 i B-330 → B-537. Po B-322 sprawdzić B-522. D102 nie określa zasad z B-521 i B-523–526.
2. Po zgodzie na podział pakietów i odbiorze KTL-18 wrócić do B-519 na makiecie. D104 nie zatwierdza migracji. Dla ruchu po AI-09 sprawdzić B-528, dalej według tabeli. B-540 dopiero po B-533. D103 ogranicza próby do scen testowych.
3. D105 rozstrzyga wygląd. Numeracja starego UI nie odpowiada wprost modułom skórek. Sprawdzić funkcje M05, M08 i M09 przed B-541–543. Przy integracji szeregować B-523 i B-525 w DeliveryFlow, B-528 i B-530 w TrafficProfiles oraz B-529, B-531 i B-532 w TrafficTick.
4. Przy progu poniżej 10 gotowych pozycji proponuję [30 tytułów S25](../../docs/owner/BACKLOG-S25.md). Zacząć przegląd od B-602, B-609, B-617 i B-625, po jednym z każdego kierunku. Numeracja robocza, bez zgody na wdrożenie.

## Kontrola i dowody

Na gałęzi codex-game-triage22-s25 przybyło 20 szkiców (commit 12d417443), 0 aktywnych kart, 30 tytułów, raport i wpisy STATUS.md. W 80 ścieżkach modułów, testów i meta wykryto 0 powtórzeń, 0 istniejących plików i 0 trafień nazw plików w 17 kartach codex-ui-skorki-s25, 25 codex-ruch-ai-plan-s25 i 20 codex-swiat-runtime-s25. Wspólne pliki tylko do odczytu. STATUS.md scala lider. Przed startem ponowić kontrolę na nowej bazie.

Testy na pierwszym planie — 77 passed in 217.32s. Polecenie z worktree

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Tylko Markdown. Bez implementacji, Unity, importu i visual-qa. Obraz gry bez zmian.
