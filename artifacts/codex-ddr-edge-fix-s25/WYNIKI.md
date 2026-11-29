# Wyniki codex-ddr-edge-fix-s25

- **Wynik.** Dwa P2 usunięte w reprodukcjach dla trzech materiałów DDR. Zasięg betonu i skarpki zależy od prześwitu całego uproszczonego odcinka. Skrócona skarpka jest bardziej stroma i sięga gruntu.
- **Przed → po.** Szczelina 0,160 → 0,000 m. Pokrycie wąskiej nawierzchni 0,430 → 0,000 m². Przy prześwicie 0,04 m łączny rzut betonu i skarpki na sąsiada 0,690 → 0,000 m². Betonowe lico 0,045 → 0,045 m. Skarpka trawnika poza obrysem 0,000 → 0,000 m². Emisja obrzeża i skarpki w próbce 64 → 64 trójkąty.
- **Testy.** 37/37 testów nawierzchni, w tym 9 nowych reprodukcji potwierdzonych przed poprawką. Cztery bramki GIS 62/62.
- **Pliki.** `tools/worldgen/streetscape/paved.py`, `tests/gis/test_pavements_0237.py`, `STATUS.md`, `WYNIKI.md`. Gałąź `codex-ddr-edge-fix-s25`, commit poprawki `47d022eda`.
- **Dowody.** `geometria-przed-po.png` (obejrzane przekrój i rzut syntetyczny), `pomiar.py`, `pomiar.log`, `pytest-before.log`, `pytest-pavements.log`, `pytest-gates.log` we wspólnym katalogu zadania.
- **Otwarte.** Unity, generację kafli i import pominięto zgodnie z zakresem. High clear i overcast oraz efekt na rzeczywistym terenie pozostają `UNVERIFIED`.
- **Dla lidera.** Po uzgodnieniu z falą 18 zintegrować gałąź poleceniem `git merge --no-ff codex-ddr-edge-fix-s25`. W następnym przebiegu pod slotem heavy sprawdzić DDR przy równoległym placu i wąskim zjeździe na kadrach High clear i overcast przed i po.
