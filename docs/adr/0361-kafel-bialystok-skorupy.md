# 0361 — Kafel Białystok Skorupy

Status proponowany do odbioru offline, bez aktywacji zlecenia.

Budujemy cały kwadrat EPSG:2180 [781067,591103,783115,593151] z powiatów 2061 i 2002. NMT 2025 z planu ingest daje 0 pustych próbek i kotwicę [782091,592127,146.7] w PL-EVRF2007-NH. Nie przycinamy dróg do PRG.

Trasa kontrolna prowadzi od w279872872 przez Baranowicką i Szosę Baranowicką do w263787044. Łączy kierunki wjazdu W i wyjazdu N, obejmuje oba ronda i omija zakazane skręty opisane w turn_restrictions.json. Brak potwierdzenia pełnych ograniczeń HGV. Nie dodajemy bramy ani łącznika do punktów wewnątrz terenów przemysłowych na podstawie samego landuse. Overrides pozostają puste.

Przed włączeniem do katalogu lider sprawdzi nawierzchnię na rondzie i koniec trasy z Pieczurkami, zweryfikuje ograniczenia wjazdu i przejazd zestawu w Win64. Wyniki i źródła w [raporcie](../../artifacts/bialystok-skorupy/WYNIKI.md).
