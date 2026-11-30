# Wyniki poprawki fal 19 i 20

## Wynik

Nowe kafle obu fal korzystają z lokalnego wykazu cache.csv. Kolejka odtwarza regionalne manifesty NMT i ORTO oraz indeks dostępności, po czym Assert-Inputs sprawdza ich treść, rozmiary i SHA-256 źródeł, w tym plików paczek powiatowych. Build_region dostaje --offline-index. Akceptacja dotyczy całej kolejki przed pierwszym buildem.

Etap 1 ma 60 przypiętych pozycji produktu i godła. 44 pozycje rastrowe pochodzą z weryfikacja.csv pobrania etapu 1. Dla 16 wcześniejszych pozycji użyto śledzonych manifestów lokalnego cache i lat z arkusze.csv. Przy dwóch dostępnych latach przyjęto nowszy rok wymieniony w tym planie. Każdy wybór ścieżki i SHA jest zapisany w Data/Plans/d67-etap1/cache.csv. Paczki powiatowe są sprawdzane względem ich własnych manifestów.

| Kontrola | Przed | Po |
|---|---|---|
| Indeksy etapu 1 | Według REVIEW kontrola przechodziła przy 0/14 | Na fixture 0/14 zatrzymuje kontrolę, 14/14 przechodzi. Uszkodzenie indeksu lub SHA zatrzymuje wykonanie |
| NoData | Pojedyncza luka mogła zostać zapisana jako 0 w R16 | Jedna luka w rdzeniu albo w marginesie blokuje zapis R16. Kolejka sprawdza też missing_samples przed build_world |
| Szwy | Fala 19 przyjmowała kod wyjścia audytu 0 | Obie fale wymagają main.summary.fail_rows równego 0 |
| Szerokość trasy na Krywlanach | Szerokość z punktów końcowych 0 m | Skrajne X eksportu 778580,4–779018,6 m, szerokość 438,2 m |
| Import | Brak parametru CityBudget w PowerShell | Parametr A/B, domyślnie B. Pomiar wszystkich ControlCamera sceny po dodaniu ciężarówki i kamer krawędzi |

Margines NMT wynosi 32 m zgodnie z oboma planami (WORKING_VALUE). Po pomiarze pełnego prostokąta do R16 trafia tylko rdzeń. W etapie 2 wykaz odbioru cache.csv musi dostarczyć odbiorca danych w formacie etapu 1. W tej rewizji arkusze.csv ma 98 wierszy DO_POZYSKANIA.

## Weryfikacja

- budzety.txt — 63 testy zaliczone w czterech wskazanych zestawach.
- fixture.txt — 36 testów zaliczonych (regresje offline i oba plany). Pełny plan etapu 1 sprawdzony na tymczasowym cache z syntetyczną zawartością. Test etapu 2 obejmuje zatrzymanie przed zapisem przy braku odbioru.
- 19-*.txt i 20-*.txt — osiem podglądów prepare, chain, reimport i final z -WhatIf, każdy z kodem 0. Podgląd nie sprawdza bajtów produkcyjnych.
- derive.txt i city-budget.txt — rzeczywisty wynik polecenia diagnostycznego i wartości parametru PowerShell.
- Produkcyjne pokrycie pikseli, rzeczywiste SHA w worktree wykonawczym, import Unity, pomiary kamer i PNG High clear/overcast pozostają UNVERIFIED. Bez uruchamiania ingestu, build_world i Unity.

## Wznowienie przez lidera

1. Po zintegrowaniu poprawki w gałęzi wykonawczej sprawdzić, czy poprzedni proces C już się zakończył, oraz zachować istniejące prepare.done i run/tiles/*.done. Polecenie podglądu z katalogu worktree wykonawczego: `pwsh artifacts/regen-wave-19-s25/chain.ps1 -WhatIf`.
2. Uruchomić na pierwszym planie `pwsh artifacts/regen-wave-19-s25/chain.ps1`. Skrypt zweryfikuje pełną kolejkę. Przy istniejących znacznikach Porosł i Knyszyńskiej ominie oba kafle. Dla C bez znacznika wykona redo od build_world przez fidelity i import. Dopiero po udanym imporcie zapisze znacznik C i przejdzie do nowych kafli. C z ukończonym znacznikiem zostanie pominięty. Nie dopisywać znacznika ręcznie po przerwanym fidelity.
3. Błąd SHA, brak arkusza lub NoData rozwiązać w danych wejściowych i powtórzyć chain. Po zakończeniu kafli i aktualizacji połączeń wykonać `pwsh artifacts/regen-wave-19-s25/final.ps1`, następnie obejrzeć PNG z obu oświetleń.

## Pliki

Data/Plans/d67-etap1/cache.csv, tools/worldgen/{wave_inputs,build_region,terrain,ingest,regions}.py, tests/gis/test_wave_offline.py, scripts/import-region.ps1, game/Assets/_Project/World/Import/WorldSceneBuilder.cs, STATUS.md. W artifacts/regen-wave-19-s25 zmieniono common.ps1, prepare.ps1, chain.ps1, final.ps1 i README.md. W artifacts/regen-wave-20-s25 zmieniono prepare.ps1, chain.ps1 i README.md. Dowody i niniejszy raport są w artifacts/codex-wave19-fix-s25.
