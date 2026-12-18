# Produkty Podlasia 22, 18.12.2026

20 worktree i gałęzi usuniętych po exit=0, merge-base względem main, próbie rmwt, kontroli źródeł i odczycie F. Pozostało 0 z obu list. 17 nowych paczek i 3 zastane. Łącznie 16315 plików, 33431175588 B z wejściami i dowodami, w tym uzupełnienie 082-059 o 162615296 B. SHA-256, rozmiary, glTF 2 z długością oraz nagłówki KRTG zgodne dla dostępnych plików. Manifesty pod junctionami i kopie JSON w katalogu raportu.

Suma zmian wolnego miejsca w trakcie rmwt wyniosła 202.512 GB. To pomiary całych woluminów przy równoległej pracy innych zadań. GB = 10⁹ B. Bilans całej rundy poniżej.

|Kafel|Dysk|Bajty produktów|Zwolnione GB podczas rmwt|SHA|GLB świata|
|---|---|---:|---:|---|---:|
|podlaskie-067-121|C|1173261147|7.822|OK|130|
|podlaskie-073-076|C|1769782818|7.907|OK|130|
|podlaskie-074-077|C|3184794878|9.237|OK|130|
|podlaskie-074-079|C|1907852925|8.047|OK|130|
|podlaskie-095-160|C|2048781765|8.178|OK|130|
|podlaskie-106-153|C|1752717191|7.886|OK|128|
|podlaskie-070-124|D|1890127845|8.016|OK|130|
|podlaskie-074-078|D|3192935219|9.258|OK|130|
|podlaskie-065-098|C|2030365207|12.237|OK|130|
|podlaskie-082-059|C|1292127350|13.460|OK|130|
|podlaskie-084-058|C|1368209109|11.118|OK|130|
|podlaskie-084-059|C|1101582450|10.014|OK|130|
|podlaskie-093-157|C|10570|9.986|OK|0|
|podlaskie-102-153|C|5567|9.737|OK|0|
|podlaskie-103-153|C|3811|11.552|OK|0|
|podlaskie-094-160|D|1799282522|6.933|OK|128|
|podlaskie-058-111|E|1465673769|11.463|OK|130|
|podlaskie-092-151|E|4337986464|13.979|OK|130|
|podlaskie-116-080|E|1654412490|13.575|OK|130|
|podlaskie-118-077|E|1461262491|12.109|OK|130|

|Dysk|Wolne przed B|Wolne po B|Po GB|
|---|---:|---:|---:|
|C|93949493248|127946035200|127.946|
|D|97455181824|62886866944|62.887|
|E|85113425920|122116575232|122.117|
|F|3914730246144|3883753967616|3883.754|

15 zestawów po 130 GLB świata. Lider powinien sprawdzić zgodność z world_manifest i ograniczenia autorów według docs/produkty-podlasie-s25.md. Wstrzymać 094-160 i 106-153 bez pełnego far_field oraz 093-157, 102-153 i 103-153 bez świata. Bez importu, Unity i visual-qa, brak zmian wizualnych.

96 zakończonych worktree na SSD sprawdzonych, brak katalogów Library i Temp do usunięcia. Pominięto zadania bez exit=0 i chronione. Globalne prune wskazało obcy wpis codex-g66-b4208-s25, pozostawiony poza zakresem. Testy budżetowe 77/77. Dowody w list.csv, second.csv, verified.txt, second.txt, removed.txt, generated.txt, cache.txt i tests.txt. Zmieniono STATUS.md, instrukcję magazynu i pliki raportu.
