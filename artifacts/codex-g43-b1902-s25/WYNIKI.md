# B-1902 — audyt zwrotu pustych skrzynek

Baza e2bbd0c2d4 bez BACKLOG-S38. Zakres według przekazanej karty. Dane prób to WORKING_VALUE.

## Odtworzenie
`dotnet run --project artifacts/codex-g43-b1902-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje CargoFit.cs i CrateScanAudit.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Asercje w proba/Program.cs. Log po.txt, 14/14 PASS.

## Porównanie
Model kontrolny z a8d5bbc5d liczył każdy skan obecny w manifeście po zgodzie CargoFit. To model próby, nie pomiar poprzedniej gry. Wejścia i wyniki w przed.txt oraz pierwszych pięciu wierszach po.txt.

- Pallets, manifest C,A,B i skany Z,B,a,Z,B,Z — 2 trafienia → 1 zgodna sztuka. Brak A,C. Obce Z,a. Powtórzone B,Z. Każda lista zawiera unikalne ID w kolejności Ordinal.
- Bez skanów 0 → 0, brak A,B,C. Manifest B,B dawał 2 trafienia, teraz InvalidManifest bez liczby.
- Deklaracje null i None zachowały odpowiednio Unknown i Incompatible bez obliczeń.

Przyjęto niepusty manifest. Brak tablicy, pusty ID lub same białe znaki oznaczają błąd. Liczba zgodnych jest sprawdzaną różnicą długości manifestu i liczby braków, zawsze w zakresie od zera do długości manifestu. Brak stałych limitów scenariusza. Audyt operuje tylko na numerach, bez kwot, zegara, księgowania i zmian widoków.

## Pliki i odbiór
- game/Assets/_Project/Gameplay/CrateScanAudit.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1902Tests.cs i .meta
- W katalogu zadania STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.txt, po.txt i gis.txt.

Przez wgpy.cmd uruchomiono pytest dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py. Log gis.txt, 77 passed w 86,30 s.
Unity i NUnit EditMode UNVERIFIED według D107. Lider uruchamia B1902Tests przy odbiorze fali. Bez builda i visual-qa.
