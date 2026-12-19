# Fala 91 · S86 · 19.12.2026

Zlecono 15 kart B-6701–6715. S50 był już zajęty. Wybrałem wolną serię między G90 i G92. Rezerwacje w lead-s25/backlog-reserved.txt poprzedziły pisanie kart. Propozycja dostaw do kręgielni w docs/owner/BACKLOG-S86.md (20f4799aba), karty i manifesty w 854b57d546.

| Kontrola | Przed | Po |
|---|---:|---:|
| Rezerwacje tej fali | 0 | 15 |
| Karty i odpowiadające im task.md | 0 | 15 |
| Unikalne ścieżki gry | 0 | 60 |
| Wpisy G91 w queue.txt przy zapisie | 0 | 15 |

Porównano sciezki.txt z drzewem main 1d4ce4c97d, indeksem gałęzi, 52 innymi manifestami i 60 kartami z dostępnych katalogów UI, AI, KTL i kierownic. Zero wspólnych ścieżek. Każda karta ma model, test i obie .meta. Jedyna zależność gry to istniejący Game.Gameplay.CargoFit zgodny z main. Każde task.md w artifacts/codex-g91-bNNNN-s25 odczytano i porównano ze złożoną treścią env.md, nagłówka i karty. Nazwy w zlecenia.txt, treści w zadania/. Wpisy sprawdzono przy zapisie kolejki. Stan wykonania UNVERIFIED.

Kolejność zlecenia odpowiada numerom. B-6701–6706 kompletują sprzęt, B-6707–6710 planują dostęp i rozładunek, B-6711–6715 obsługują odbiór i zwroty. Wszystkie można uruchomić równolegle. Każda przyjmuje własne dane. Integracja z pętlą gry wymaga osobnego zadania.

Wyłącznie dokumentacja i zlecenia. Bez zmian gry, Unity, visual-qa, testów GIS, kolejnego planisty i powtórnego odbioru. Lider po scaleniu implementacji powinien sprawdzić cztery pliki każdej karty na badanym SHA i zbiorczo uruchomić EditMode według D107. Potwierdzić klasy i pełną liczbę przypadków Passed w XML, resztę pozostawić UNVERIFIED.
