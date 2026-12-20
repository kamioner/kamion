# Fala 122 · codex-game-triage122-s25

S115 (B-9601–9615) był ostatnim backlogiem na gałęzi. S116 i B-9701–9715 zajął triage121. Zaproponowałem S117 dla fikcyjnego turnieju siatkówki na Podlasiu. Przed pisaniem kart zarezerwowałem B-9801–9815 w lead-s25/backlog-reserved.txt. Rezerwacje 15/15, wpisy w queue.txt 15/15, każda nazwa raz. Sprawdziłem po zapisie 15/15 task.md w artifacts/codex-g122-b9801-s25 do codex-g122-b9815-s25 względem env.md, nagłówka z nazwą i karty.

Kolejność rosnąca. B-9801–9807 obejmują kompletację sprzętu, B-9808–9811 rampę, otwarcie kortu, dostęp do palet i objazd po piłki, B-9812–9815 pieczę, naprawy, kaucje i raport doby. Wszystkie mogą ruszyć równolegle. Każda karta czyta wyłącznie game/Assets/_Project/Gameplay/CargoFit.cs i zapisuje własny model, test oraz dwa pliki .meta. Wykaz sciezki.txt zawiera 60 różnych przyszłych plików. Zero zajętych w worktree, zero trafień nazw klas Volleyball* w Gameplay, zero trafień w kartach UI, ruchu AI i pozostałych zadaniach.

Zmiany na gałęzi: STATUS.md, docs/owner/BACKLOG-S117.md oraz artifacts/codex-game-triage122-s25/{zadania/*.md,sciezki.txt,gis.log,WYNIKI.md}. Commit kart 8138c2cbc0. Kopie w katalogu wspólnym zadania. GIS przez wgpy.cmd -m pytest -q dla tests/gis/test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py: 77/77 w 80,96 s.

Tylko dokumenty i zlecenia. Bez zmian wizualnych, PNG, Unity i build_world. Zgodnie z instrukcją równoległą nie zlecałem odbioru g51–53 ani kolejnego planisty. Realizacja i EditMode UNVERIFIED. Lider po scaleniu S116 i S117 powinien sprawdzić cztery pliki każdej karty na badanym SHA i zlecić zbiorczy odbiór D107. Potwierdzać tylko klasy z kompletem przypadków Passed w XML zgodnym z raportami i cli.status.

Następny wolny numer po tej fali: B-9901, o ile kolejny planista nie zarezerwuje go wcześniej. Propozycja kolejnego backlogu: S118.

## Wznowienie 20.12.2026

Na fb5a21600b oba commity planisty (8138c2cbc0, 43ee7fe4f8) są już w historii. Stan po realizacji zastępuje wcześniejszą prognozę wolnych numerów. S118 jest już zajęty. Rezerwacje 15/15, cli.status exit=0 dla 15/15, raporty wykonawców 15/15. Kolejka nie zawiera już tych nazw. Bez powtórnego zlecania. Odtworzyłem brakujący task.md B-9811 z nagłówka tej fali i zachowanej karty (14 → 15 plików).

Na gałęzi obecne 60/60 śledzonych plików ze sciezki.txt (przed realizacją 0). Statycznie 104 atrybuty Test i 3 TestCase. Liczby dla kolejnych klas B9801Tests–B9815Tests wynoszą 8, 7, 8, 8, 6, 6, 6, 8, 8, 9, 7, 6, 8, 6, 6. Lider przy odbiorze D107 powinien zestawić te 107 przypadków z XML na badanym SHA. Wynik Unity UNVERIFIED. GIS według zachowanego gis.log, bez ponownego uruchomienia przy aktualizacji dokumentacji.\n