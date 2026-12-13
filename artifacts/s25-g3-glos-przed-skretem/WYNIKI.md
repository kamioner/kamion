# B-102 · Gęstość zapowiedzi GPS

**Win64 UNVERIFIED. Logika odtwarzacza offline FAIL.** W worktree brak Kamion.exe, NavVoiceBank.asset i Tractor4x2_TRAKT.prefab. Bez uruchomienia Unity, odsłuchu, WAV ani zmian obrazu (VQA UNVERIFIED). Faktycznie słyszalny tekst, przerwy i uciążliwość powtórek pozostają niezmierzone we wszystkich próbach.

Gałąź codex-g3-glos-przed-skretem-s25. Baza przeglądu 6da433c56. Porównano #12 c4ba86cd503d56714b0a32bb89a932fdbe97298d z przydzielonym 092d75bec63f9fb220541c5949dbab42acc19908. NavVoice.cs identyczny. Zmiana NavVoicePlayer.cs nie zmienia kolejności klipów. Bez poprawki w ramach odbioru.

## Dowód offline

Uruchom z katalogu worktree poleceniem `pwsh -NoProfile -File artifacts/s25-g3-glos-przed-skretem/probe.ps1`. W probe.log pierwszy zestaw przypadków 0–3 dotyczy #12, drugi przydzielonego SHA. Add-Type kompiluje rzeczywiste NavVoice.cs i NavVoicePlayer.cs z atrapami grafu, banku i Unity. GPS włączony. Czasy w sekundach pochodzą z syntetycznych wejść (WORKING_VALUE), NAVVOICE oznacza zlecenie. Play rejestruje wywołanie na atrapie. Bez symulacji fizyki i RouteTracker.

| Próba | Czas zlecenia, klucze i manewr na obu SHA | #12 → przydzielony SHA |
|---|---|---|
| 0. Prawy | 10,0 B05#1 · 50,0 B02#1 · 56,9 B01#1 | 3 → 3 zapowiedzi |
| 1. Prawy, po 50 m lewy | 10,0 B05#1+B08#2 · 50,0 B02#1+B08#2 · 56,9 B01#1+B08#2 · 60,0 B02#2 lewy · 61,9 B01#2 lewy | 5 → 5 zapowiedzi, 8 → 8 klipów |
| 2. Nowa wersja trasy | 0,0 B02#1 prawy · 1,4 B01#1 prawy · 1,6 B01#2 lewy | 1 → 1 stary start po zmianie |
| 3. Zmiana indeksu manewru | 0,0 B02#1 prawy · 3,0 B01#1 prawy · 3,2 B01#2 lewy | 1 → 1 stary start po zmianie |

Próby 0–1 podają dystans od 600 m co metr przy 10 m/s. Limit trzech zapowiedzi na manewr z ADR 0168 zachowany w tej próbie. W parze skrętów B08#2 powtarza się trzy razy, następnie w odstępie 1,9 s zlecono dwa komunikaty lewego skrętu. To priorytet odsłuchu. ADR 0150 opisuje prowadzenie i kolejny manewr.

## Reprodukcja FAIL i miejsce poprawki

1. Po pierwszym Play prawego skrętu zakończ odtwarzanie na atrapie. Zleć B01#1 i wykonaj Step(0.1f). Pending zawiera B01#1 w trakcie przerwy AnnouncementGapS (0,6 s w kodzie).
2. Zwiększ Version i zmień kierunek na lewy albo przestaw Next z 0 na 1. W obu próbach podano Then = -1, aby wyizolować oczekiwanie. Zleć B01#2 przed końcem przerwy.
3. Wykonaj Step(0.2f) i Step(0.31f). Startuje B01#1. Po zwolnieniu źródła i Step(0.61f) startuje B01#2. Oczekiwano wyłącznie B01#2 po zmianie.

W Core/Navigation/NavVoicePlayer.cs metoda Step pobiera klip przed końcem przerwy. TryNext już oznacza zapowiedź jako rozpoczętą. Begin nie usuwa m_Pending. W NavVoice.cs metoda NavVoiceDriver.Update resetuje stan progów bez unieważnienia klipu odtwarzacza. Zalecenie dla lidera — powiązać oczekujące klipy z wersją trasy i indeksem manewru, unieważniać je również przy braku nowego zlecenia. Sprawdzić przed Play.

## Dalszy odbiór

Na pełnym Win64 z bankiem uruchomić `Kamion.exe -nav_log 0.1 -logFile gps.log` (interwał WORKING_VALUE). Potwierdzić player ready, włączyć głos, nagrać miks kabiny do WAV i obraz HUD dla prób 0–2. Zaznaczyć minięcie skrętu i zmianę trasy. Dopasować początki i końce słyszalnych słów do NAVVOICE, spisać tekst i ocenić powtórki B08#2. Powtórzyć po poprawce. Sam log nie rozstrzyga odbioru.

Budżety GIS PASS — 77 testów w 83,60 s przez wgpy.cmd, zestawy budget_0221, typology_0238, world_v31 i hero_bridge. Dowody prywatne obok raportu — probe.ps1, probe.log, gis.log. W Git tylko STATUS.md i niniejszy raport.
