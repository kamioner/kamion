# Wyniki codex-review-night-s25

- **Zakres** — 11 scaleń `main` od 29.11 19:30 CET, migawka `1cee5dfd5`. Gałąź `codex-review-night-s25`.
- **Wynik** — 0 P0/P1, 1 odziedziczony P2 przy cofaniu wersji ustawień i 3 P3: cień pod podporami odpiętej naczepy, rzut bez trafienia w grunt i nieaktualne etykiety odbioru. Lokalizacje, scenariusze i testy są w [REVIEW.md](REVIEW.md).
- **Testy** — 111/111 PASS w 77,83 s. Cztery wymagane bramki GIS 62/62, nawierzchnie 37/37, zgodność wymiarów 12/12. [Log pytest](pytest.txt)
- **DDR** — jeden → dwóch sąsiadów: ograniczenie wspólnej stacji 0,020 → 0,020 m, nakładanie betonu 0 → 0 m². [Skrypt](repro-ddr.py) · [Wynik](repro-ddr.txt)
- **Fizyka i cień** — promień przedniej obwiedni sprzęgu z JSON 2,029001 → 2,024834 m. Nominalny płat kończy się 2,057 m przed stopami podporowymi. Według pomiaru autora cień naczepy kosztuje 0 → 21 raycastów i 0 → 39 wierzchołków. W 500 rozgrzanych odświeżeniach autor odnotował 0 próbek GC.Alloc.
- **High clear i overcast** — przejrzano siedem archiwalnych zestawień. [Lusterka clear](mirror-clear.png) · [overcast](mirror-overcast.png) · [noc](mirror-night.png) · [Naczepa clear](trailer-clear.png) · [overcast](trailer-overcast.png) · [DrivingLab clear](lab-clear.png) · [overcast](lab-overcast.png)
- **Zmienione pliki** — `REVIEW.md`, `STATUS.md` oraz pliki dowodowe w `artifacts/codex-review-night-s25/`. Przegląd nie zawiera poprawek produktu.
- **UNVERIFIED** — nowe rendery, ruch naczepy podczas sprzęgania i odpinania, pełna klatka GC, xUnit, Unity i build Windows. Unity nie uruchamiano zgodnie z zakresem zadania. Kadry pochodzą z oddzielnych przebiegów autorów przed integracją.
- **Dla lidera** — odczytaj pełny przegląd poleceniem `git show codex-review-night-s25:REVIEW.md`. W najbliższym odbiorze Win64 uruchom `Kamion-okno.cmd -scene DrivingLab -tier High -lighting overcast` i sprawdź podpory po odpięciu oraz oba przejścia sprzęgu. Scenariusz utraty pól przyszłego schematu sprawdź na pliku tymczasowym.
