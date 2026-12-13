# Backlog S25 · runda 307

## Propozycja wiersza do BACKLOG-S21

| ID | Zadanie | Plik | Priorytet i rozmiar (WORKING_VALUE) | Stan |
|---|---|---|---|---|
| B-995 | Wykryć błędny typ `is_pano` w manifeście montażu. Tekst `"false"` po cichu usuwa panel zdjęcia, a raport sugeruje brak dopasowania. | `scripts/map-audit-sheets.py` | P2 · S | Odtworzone offline |

## TOP-20 do zlecenia (runda 307)

1. **B-995** po integracji B-994 w tym samym pliku. Przed klasyfikacją panoramy sprawdzić, czy obecne pole jest wartością logiczną JSON. Dla tekstu, liczby i null wymagać kodu 1 oraz diagnostyki z numerem wiersza, ID i nazwą pola. Pominąć wadliwe zdjęcie, zachować grę i ortofoto oraz identyczny JPEG drugiej kamery w obu kolejnościach. Sprawdzić też poprawne true (pominięcie panoramy), false (dopasowanie) oraz starsze wpisy bez pola (dotychczasowe zachowanie).

Na bazie `6de225885` sprawdzono HANDOVER, backlog, raporty WYNIKI (w tym 297 rund 10–306) i testy montażu. Jedna potwierdzona nowa propozycja. B-972 dotyczy konfliktów ID, B-994 podmiany bajtów. Tu ID są różne, a SHA-256 zdjęcia zgadza się z manifestem. Producent zapisuje bool (`tools/refs/mapillary_fetch.py:310`), odbiorca stosuje negację dowolnej wartości (`scripts/map-audit-sheets.py:490,531`). Niepusty tekst powoduje pominięcie rekordu. Występowanie w danych #12 pozostaje UNVERIFIED.

## Dowody przed i po zmianie typu w pierwszym rekordzie

Archiwalne kadry vegetation-r3, syntetyczne ortofoto i plansze zdjęć. W obu pogodach liczba podpisanych referencji spadła z 2 do 1. Nadal powstały 2 montaże, kod 0 i pusty stderr. Odwrócenie kamer dało identyczne pliki. Obejrzano oba PNG. Górny rząd pokazuje kontrolę, dolny błąd. W lewej kolumnie znika zielona plansza, prawa pozostaje bez zmian.

![High clear](dowody/High-clear/montaz/przed-po.png)
![High overcast](dowody/High-overcast/montaz/przed-po.png)

[Sonda na podstawie r306](proba.py) · [Pomiary i skróty](dowody/pomiary.json) · [254 testy zaliczone w 158,63 s](pytest.log)

Odtworzenie z katalogu worktree w PowerShell, z nowym katalogiem wyjścia

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-backlog-r307-s25/proba.py artifacts/codex-backlog-r307-s25/replay
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Zmieniono STATUS.md oraz w katalogu raportu WYNIKI.md, proba.py, pytest.log, dowody/pomiary.json i dwa PNG powyżej. Bez implementacji, zmian backlogu, gry i generatorów. Unity i nowe rendery pominięto zgodnie ze zleceniem. Kafle do odświeżenia — brak. Lider może przyjąć wiersz po B-994 i powtórzyć montaż offline. Kontrola w Unity nie jest potrzebna.
