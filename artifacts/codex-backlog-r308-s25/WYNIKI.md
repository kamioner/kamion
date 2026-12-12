# Backlog S25 · codex-backlog-r308-s25

## Propozycja wiersza do BACKLOG-S21

| ID | Zadanie | Plik | Priorytet i rozmiar (WORKING_VALUE) | Stan |
|---|---|---|---|---|
| B-996 | Ustabilizować wybór zdjęcia przy równym wyniku różnych ID. Kolejność manifestu zmienia zdjęcie i autora w porównaniach QA. | `scripts/map-audit-sheets.py` | P2 · S | Odtworzone offline |

## TOP-20 do zlecenia (runda 307)

1. **B-996**. Lider może zlecić rozstrzyganie dokładnego remisu po tekstowym ID rosnąco. Zachować pierwszeństwo niższego wyniku bez zaokrąglania. Dla obu kolejności manifestu i kamer wymagać tego samego ID, podpisu i bajtów JPEG na kamerę, kodu 0 i pustego stderr. Sprawdzić również przypadek, w którym większe ID wygrywa lepszym wynikiem.

Na bazie `7f8b4bf88` przeszukano HANDOVER, BACKLOG i raporty WYNIKI, w tym 298 rund 10–307. Poprzedni raport już nosi numer 307. Zachowano nagłówek ze zlecenia. B-995 zaimplementowano w `4b0303a59`. B-972 wyklucza sprzeczne wpisy jednego ID. Tutaj trzy ID są różne, sumy SHA-256 zgodne, is_pano ma typ bool. Nie potwierdzono kolejnych niezależnych luk. Częstość remisów w #12 pozostaje UNVERIFIED.

## Dowód przed i po odwróceniu manifestu

W `scripts/map-audit-sheets.py:548–562` minimum zależy tylko od odległości i odchylenia kierunku. Przy 0 m oraz kierunkach 10° i 350° względem północy oba zdjęcia mają odchylenie 10° i wynik 4. Wygrywa pierwszy wpis. W obu pogodach kolejność 1, 2, 3 dała fixture-1 / Fixture 1, a 3, 2, 1 dała fixture-3 / Fixture 3. Zmienił się 1 z 2 JPEG na pogodę. Kamera 2 zachowała identyczny plik. Odwrócenie samych kamer zmieniło 0 z 2 JPEG. Wszystkie 6 prób zwróciło 0 bez diagnostyki.

Obejrzano oba PNG. U góry kontrola, u dołu odwrócony manifest. Zielona plansza po lewej zmienia się na niebieską. Kadry gry pochodzą z archiwum vegetation-r3, ortofoto i plansze są syntetyczne.

![High clear](pomiar/High-clear/montaz/przed-po.png)
![High overcast](pomiar/High-overcast/montaz/przed-po.png)

[Sonda na podstawie r307](proba.py) · [Pomiary](pomiar/pomiary.json) · [262 testy zaliczone w 113,33 s](pytest.log)

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-backlog-r308-s25/proba.py artifacts/codex-backlog-r308-s25/replay
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Sonda odtwarza stan przed poprawką w nowym katalogu. Po poprawce zmienić asercję różnicy JPEG pierwszej kamery na równość. Zmienione pliki to STATUS.md oraz w katalogu raportu WYNIKI.md, proba.py, pytest.log, pomiar/pomiary.json i dwa PNG powyżej. Bez implementacji, zmian backlogu i odbioru. Bez Unity i nowych renderów. Kontrola Unity zbędna, lista kafli do odświeżenia pusta.
