# codex-podlasie-produkty16-s25 — 17–18.12.2026

25 kwalifikowanych worktree → 0, gałęzie 25 → 0. Po exit=0 i potwierdzeniu scalenia zabezpieczono 12974 plików (28160614249 B bez manifestów), w tym 21 plików KRTG. 25/25 junctionów i manifestów zgodnych. Kontrola SHA-256, rozmiarów, glTF 2 i długości GLB. 15 paczek z 1950 GLB własnych światów, 10 bez świata.

Na tej gałęzi wykonano rmwt po DryRun i usunięto 23 gałęzie. Inny proces usunął 072-100 i 084-080 po archiwizacji. Potwierdzono brak obu katalogów i gałęzi. Prune zakończony kodem 0. Dla 23 operacji suma zmian wolnego miejsca wyniosła 176.667 GB. To różnice pomiarów dysku podczas rmwt, obejmują równoległe zapisy i usuwanie przez inne procesy. GB = 10⁹ B.

| Kafel | Dysk | Bajty produktów | Zwolnione GB (zmiana netto) | SHA OK | GLB własne |
|---|---|---:|---:|---|---:|
| podlaskie-074-100 | C | 5348 | 5.855 | tak | 0 |
| podlaskie-079-085 | C | 36136 | 5.897 | tak | 0 |
| podlaskie-080-083 | C | 115377 | 5.887 | tak | 0 |
| podlaskie-083-081 | C | 1512606208 | 7.333 | tak | 130 |
| podlaskie-097-072 | C | 12842 | 5.870 | tak | 0 |
| podlaskie-087-078 | C | 6086 | 5.589 | tak | 0 |
| podlaskie-088-078 | C | 1662100959 | 6.861 | tak | 130 |
| podlaskie-089-077 | C | 1512755965 | 7.322 | tak | 130 |
| podlaskie-089-078 | C | 2948284567 | 9.482 | tak | 130 |
| podlaskie-098-143 | C | 1919433917 | 7.644 | tak | 130 |
| podlaskie-099-143 | C | 2100393977 | 8.067 | tak | 130 |
| podlaskie-100-144 | C | 1827914694 | 7.778 | tak | 130 |
| podlaskie-101-145 | C | 1679089751 | 8.667 | tak | 130 |
| podlaskie-102-145 | C | 1727222655 | 8.970 | tak | 130 |
| podlaskie-103-149 | C | 1573245546 | 7.412 | tak | 130 |
| podlaskie-103-150 | C | 1813892949 | 6.531 | tak | 130 |
| podlaskie-103-146 | D | 1537684335 | 14.779 | tak | 130 |
| podlaskie-103-147 | D | 2585 | 5.917 | tak | 0 |
| podlaskie-072-100 | E | 4146 | UNVERIFIED | tak | 0 |
| podlaskie-084-080 | E | 17786 | UNVERIFIED | tak | 0 |
| podlaskie-086-079 | E | 6264 | -5.565 | tak | 0 |
| podlaskie-097-141 | E | 1184126474 | 7.588 | tak | 0 |
| podlaskie-098-142 | E | 1679534192 | 12.405 | tak | 130 |
| podlaskie-102-146 | E | 1605924565 | 14.321 | tak | 130 |
| podlaskie-103-148 | E | 1876196925 | 12.056 | tak | 130 |

| Dysk | Przed GB | Po GB |
|---|---:|---:|
| C | 60.334 | 229.457 |
| D | 63.323 | 149.252 |
| E | 47.562 | 76.277 |
| F | 4222.485 | 4092.915 |

Dowody w katalogu raportu obejmują list.csv, kopie manifestów, plany rmwt, pomiary .space, before.csv, after.csv i tests.log. Produkty na F:\kamion-archiwum\produkty-podlasie przez artifacts/produkty-podlasie. Zmienione pliki Git to STATUS.md, docs/produkty-podlasie-s25.md i ten raport.

Cztery wskazane zestawy GIS przeszły, 77 testów. W pozostałych worktree cache Unity znaleziono tylko w lokalizacjach chronionych. Nie usuwano ich. Bez Unity, generacji, importu ani visual-qa i PNG przed/po. Brak zmian wizualnych. Nowsze scalenia obsługuje runda 17.

Lider powinien dobrać własne manifesty według docs/produkty-podlasie-s25.md, sprawdzić sumy względem world_manifest.json i ograniczenia tras przed importem oraz wykonać visual-qa po imporcie. Paczki bez świata wymagają wznowienia generacji.
