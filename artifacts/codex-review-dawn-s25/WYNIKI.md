# Wyniki przeglądu codex-review-dawn-s25

Przed wydaniem publicznym poprawić sprawdzanie widocznej informacji o ofercie ODbL. Przegląd rewizji d0a635753 wykazał jedną usterkę P1 i dwie P2. REVIEW.md podaje pliki, linie i polecenie reprodukcji.

| Próba | Wynik |
|---|---|
| ODbL, nazwa tylko w komentarzu | Release exit 0, ZIP dołączony, zero wzmianek o nim w notices |
| Via na prawidłowej jezdni | Węzeł przeciwnej jezdni oddalony o 6 m powoduje odrzucenie przejazdu |
| Obcy pusty PBF | Sześć istniejących plików syntetycznych zastąpionych pustymi listami |
| IDW | Luka spójna 20 próbek odrzucona; 256 izolowanych braków → 0 |
| Trzy przebudowy fali 19 | 15/15 zgodnych skrótów plików śledzonych |
| Cztery wymagane zestawy budżetowe | 63 passed, 0 pominiętych |

W przebiegu zbiorczym 269 testów przeszło, a cztery testy pakowania zatrzymały się na limicie długości ścieżki Windows w danych tymczasowych. Po skróceniu ścieżki cały zestaw pakowania przeszedł 29/29. Osobny przebieg czterech prób przeglądu przeszedł 4/4.

Zmienione pliki: STATUS.md oraz REVIEW.md, WYNIKI.md, test_review.py, tests.log, package.log, repro.log, budgets.log, whatif.log i manifests.log w katalogu zadania. Nie uruchamiano Unity, build_world na rzeczywistych danych ani ingestu. Brak renderów, porównania PNG i kontroli nieśledzonych GLB. Przejazd w playerze pozostaje UNVERIFIED.

Kolejność poprawek dla lidera: walidacja widocznej sekcji OpenStreetMap, przypisanie via do osiągalnej krawędzi i weryfikacja SHA PBF przed zapisem.
