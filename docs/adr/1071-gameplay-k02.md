# ADR 1071 — Zatrzymanie fal gry i archiwizacja K-02

Decyzja właściciela z 20.12.2026. Fale gry pozostają zatrzymane.

Do gry należą punkty wejścia Unity, skrypty wskazane przez GUID, kod używany poza Gameplay i ich zależności. Chronimy też testy mieszane wraz z potrzebnym kodem. Samo użycie wartości enum CargoFit jako danych testu nie oznacza testowania CargoFit.Check.

Odłączone funkcje z ich testami i metadanymi trafiają do [archiwum](../../archive/gameplay-s25/INDEX.md). Przywrócenie wymaga karty z miejscem wywołania w pętli ciężarówki, efektem dla gracza oraz testem tej ścieżki. Zakres obejmuje zlecenia, jazdę, ekonomię, UI D105 i świat. Kompilację offline uzupełnia zbiorczy odbiór Unity zgodnie z D107.

Po integracji zaległych kart ponawiamy kontrolę zależności i GUID. Weryfikacja na 1f5707047a wykryła trzy dodatkowe klasy Brass z testami. [Raport i lista rdzenia](../../artifacts/codex-audyt-k02-sprzatanie-s25/WYNIKI.md).
