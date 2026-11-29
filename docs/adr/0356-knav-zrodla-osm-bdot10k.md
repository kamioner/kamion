# ADR 0356 — Źródła danych mapy KNAV

Status: do odbioru przez lidera, 2026-11-29. Zakres R-P1-1 dla KNAV. Powiązane ADR 0003, 0076, 0230, 0271 i 0274.

## Podstawa

Manifesty BDOT10k i rejestr licencji wskazują na art. 40a Pgik. W tekście jednolitym Dz.U. 2026 poz. 1389
art. 40a ust. 2 pkt 1 lit. h przewiduje bezpłatne udostępnianie BDOT10k, art. 40c ust. 5 wyłącza wydawanie
indywidualnej licencji, a art. 40c ust. 3 wymaga podania źródła w publikowanym opracowaniu. GUGiK opisuje
BDOT10k jako dane dostępne do dowolnego wykorzystania. Projekt zachowuje atrybucję GUGiK w grze i archiwum.
Ustalenie dotyczy BDOT10k. Warunki LoD1/LoD2 są przedmiotem osobnego punktu audytu.
[Pgik, s. 33 i 35](https://eli.gov.pl/api/acts/DU/2026/1389/text/O/D20261389.pdf) ·
[GUGiK, rozdz. 3.2.2, s. 51](https://opendata.geoportal.gov.pl/PublikacjeGUGiK/2021/GUGiK_2021_Praktyczne_Aspekty_Infrastruktury_Danych_Przestrzennych_w_Polsce_cz2_6MB.pdf)

§4.4(d) ODbL wyklucza dodanie treści, której warunki ograniczałyby prawa udzielane przez ODbL. Z potwierdzonych
warunków BDOT10k wynika obowiązek atrybucji. Na tej podstawie brak stwierdzonego nakazu rozdzielenia szerokości
BDOT10k od dróg OSM. §4.5(a) pozwala niezależnym warstwom zachować własne warunki w zbiorze baz. §4.6 wymaga
oferty całej bazy pochodnej albo pełnego zestawu zmian i dodatkowych danych. Sam znacznik źródła służy do
ustalenia zawartości. Nie zmienia zakresu §4.6.
[ODbL 1.0, §4.4–4.6](https://opendatacommons.org/licenses/odbl/1-0/)

## Decyzja

- **Drogi.** Oś, klasa, flagi i nazwa pochodzą z efektywnego grafu OSM z autorskimi poprawkami. Rekord ma
  źródło `osm`, a gdy zawiera szerokość BDOT10k, otrzymuje `mixed`. Oba rodzaje przechodzą do eksportu.
- **Trasa startowa.** Przebieg zależy od wygenerowanego układu pasów i sąsiednich odcinków (ADR 0076).
  Całą sekcję oznaczamy zachowawczo jako `mixed` i zachowujemy w eksporcie.
- **Obrysy.** Zapisywana jest wyłącznie geometria obrysu, której źródło określa `footprint_source`.
  Obrysy BDOT10k to samodzielna warstwa. Mają własne punkty i indeksy trójkątów oraz nie są potrzebne do
  odczytu dróg, nazw, trasy ani granic KNAV. Eksporter pomija rekordy `bdot` w tej warstwie.
- **Zgodność.** Gra czyta KNAV v1 (źródło nieznane) i v2. Eksporter wymaga v2. Manifest wiąże wejściowy
  SHA-256 każdego KNAV z hashem wyeksportowanego pliku i podaje liczbę rekordów według źródła.
  KRTG i JSON są kopiowane jak dotąd. Ich zależności od innych zbiorów, dane scen i użycie LoD pozostają
  poza tym rozstrzygnięciem.

## Odbiór wydania

Zgodność z konkretnym buildem pozostaje `UNVERIFIED`, a warunki udostępnienia danych mieszanych pozostają
`LEGAL_REVIEW_REQUIRED`.
Przed publikacją lider generuje v2 dla zestawu wydaniowego, sprawdza EditMode i visual QA High (clear oraz
overcast), a następnie eksportuje kopię Assets z tego samego buildu. Oferta dla odbiorców pozostaje R-P0-2.
