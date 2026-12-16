# codex-game-backlog27-s25 · wynik

Na gałęzi codex-game-backlog27-s25 od d5ae0a9a7 przygotowano wyłącznie dokumenty. Rozpoznanie bbea81321, backlog 5f40e0771, karty 998dbea72.

| Zakres | Przed | Po |
|---|---:|---:|
| Nowe wpisy S27 | 0 | 46 |
| Karty do przydziału w tym zadaniu | 0 | 15 |
| Wpisy S27 wymagające decyzji właściciela | 0 | 3 |

- [BACKLOG-S27.md](../../docs/owner/BACKLOG-S27.md) zawiera B-801–846. Rozmiary WORKING_VALUE obejmują 4 S, 29 M i 13 L. B-823–825 czekają na zatwierdzenie zakresu firm i ładunków. Żadna z tych pozycji nie wchodzi do pierwszej partii.
- [Karty fali 18](zadania/) od B-801.md do B-815.md oraz STATUS.md. Numer fali zachowano ze zlecenia. Wspólna kopia w katalogu zadania zawiera też BACKLOG-S27.md obok raportu.
- Kontrola struktury w PowerShell objęła 46 wierszy po 7 pól, istnienie wskazanych plików źródłowych, 15 sekcji odbioru i 62 ścieżki zapisu bez powtórzeń. Zestawienie zakresów w końcowej części backlogu obejmuje 253 unikalne ID z S21 i 45 z S22. Nie znaleziono powtórnego zlecenia tego samego odbioru. Porównanie tematyczne jest oceną redakcyjną. UI-01–18 pozostają osobnym zakresem.
- Uruchomiono w worktree `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`. Wynik po zmianach `77 passed in 103.97s (0:01:43)`, exit 0. Bez osobnego pomiaru przed zmianą.
- Bez kodu, Unity, importu, visual-qa i PNG. Brak zmian wizualnych. Liczby P1 pochodzą z wcześniejszego raportu Maczki, brak nowego pomiaru playera. Przejezdność pętli #12/#13 i wpływ propozycji na wydajność pozostają UNVERIFIED.

**Lider** — zacząć od [B-802](zadania/B-802.md), B-803 i B-815, następnie włączyć B-801 i powtórzyć identyczny ślad. Po integracji sprawdzić w playerze oba kierunki do Maczki oraz pełny kurs z zapisem i wypłatą według końca S27.
