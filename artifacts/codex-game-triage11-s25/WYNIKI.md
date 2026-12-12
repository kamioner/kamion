# Fala 11 · codex-game-triage11-s25

Na bazie ee6fe09be z 253 ID w BACKLOG-S21 odjęto 150 różnych ID z numerowanych tabel WYNIKI.md fal 1–10. Z pozostałych 103 wybrano 15 zakresów do wykonania offline. Liczba kart wzrosła z 0 do 15. Rozmiary 10 S i 5 M to WORKING_VALUE. W 105 parach nie ma wspólnych plików wdrożenia ani testów. Spośród 30 ścieżek 9 istnieje, 6 to nowe narzędzia i 15 to nowe testy. STATUS.md każdy aktualizuje na własnej gałęzi.

**Brak nowych bezpośrednich zmian jazdy, kabiny, audio i HUD w tej puli.** Przykładowo B-071, B-096 i B-098 mają wdrożenia, a B-075, B-084 i B-097 wymagają odbioru. Pominięto decyzje właściciela, tile-* i odroczony ruch AI. Priorytet mają pomiary jazdy i paczka gracza. B-250 i B-198 dostarczają osobne narzędzia, B-199 mierzy koszt przed optymalizacją. B-208 i B-210 obejmują algorytmy na danych syntetycznych. Nie zamykają odbioru rzeczywistych masek.

| Nr | ID | Karta z listą zapisu i testem | Rozmiar |
|---:|---|---|:---:|
| 1 | B-249 | [Kiedy pomiar klatek może zaliczyć bramkę](zadania/zgodnosc.md) | S |
| 2 | B-253 | [Porównanie płynności na tej samej trasie](zadania/porownanie.md) | M |
| 3 | B-250 | [Szczyt pamięci przy starcie i w jeździe](zadania/pamiec.md) | S |
| 4 | B-172 | [Polskie nazwy w sumach kontrolnych ZIP](zadania/polskie-nazwy.md) | S |
| 5 | B-170 | [Powtarzalny README paczki Windows](zadania/readme.md) | S |
| 6 | B-116 | [Wybór kilku manewrów z PowerShell](zadania/lista-prob.md) | S |
| 7 | B-194 | [Ta sama suma grafu na Windows i Linux](zadania/graf.md) | S |
| 8 | B-195 | [Odświeżanie warstwy po zmianie ZIP](zadania/archiwum.md) | M |
| 9 | B-197 | [Wykrywanie literówek w wyborze regionów](zadania/kolejka.md) | S |
| 10 | B-198 | [Konflikty pochodzenia arkuszy](zadania/metryki-zrodel.md) | S |
| 11 | B-199 | [Pomiar powtórnego odczytu paczek](zadania/haszowanie.md) | S |
| 12 | B-200 | [Czas własny etapów generatora](zadania/profil.md) | M |
| 13 | B-201 | [Regresje deterministyczności w CI](zadania/testy-ci.md) | S |
| 14 | B-208 | [Granice roczników ortofotomapy na osi](zadania/roczniki.md) | M |
| 15 | B-210 | [Porównanie masek i powiatów po przesunięciu granicy](zadania/szew.md) | M |

## Czekają na reimport
Według zgłoszenia lidera z fali 10 osobno pozostają B-010, B-011, B-013, B-014, B-026, B-043, B-044, B-052 i B-055. Nie wliczono ich do przydziałów. Stan importu pozostaje UNVERIFIED.

## Dowody i przekazanie
Zmieniono STATUS.md, zadania/*.md, WYNIKI.md i [budzety.txt](budzety.txt). Testy GIS dały 76/77, tak samo jak w fali 10. W test_typology_0238.py:524 mediana 57 969 wartości wyniosła 1,37 m przy BASE_M 1,50 m. Różnica 0,13 m przekracza tolerancję 0,10 m. Bez zmian kodu, danych i progów. Nie uruchamiano Unity ani VQA, brak PNG. Efekt w grze UNVERIFIED.

Liderze, sprawdź `git diff --stat ee6fe09be codex-game-triage11-s25` i przydziel najpierw 1–5. Przy integracji 4–5 sprawdź razem SHA i powtarzalność ZIP. Osobno odtwórz błąd przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py::test_base_m_is_the_measured_median`.
