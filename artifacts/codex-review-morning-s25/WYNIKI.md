# Wyniki codex-review-morning-s25

Gałąź `codex-review-morning-s25`, migawka kodu `ee4fb1023`. Cztery scalenia z pierwszego rodzica main od 00:00. **2 × P1, 2 × P2, 0 × P0/P3**.

- **P1 reimport** • Po błędzie checkouty zostają do wznowienia. Przy 50 GiB wolnego w fixture bramka żąda 66 GiB. Po uwzględnieniu dwóch istniejących checkoutów wystarcza 46 GiB. [Dowód](repro-reimport.txt)
- **P1 wiadukt Bieżeństwa** • Zgodność hasha na rodzicu fali 18 → rozbieżność od `7dcba2cd9`. Specyfikacja w jednej stacji zmieniła się o 1 mm. [Dowód](repro-viaduct.txt)
- **P2 DDR** • Na syntetycznym odcinku stopa lica 0,660 m / grunt 0,200 m, szczelina 0,460 m. Rzeczywiste kafle `UNVERIFIED`. [Dowód](repro-ddr.txt)
- **P2 reimport** • W fixture bramka przepuszcza publikację przy 41 GiB, po zapisie 2 GiB zostaje 39 GiB. Szczyt pełnego reimportu `UNVERIFIED`. [Dowód](repro-reimport.txt)
- **Testy** • Cztery obowiązkowe pliki 61 PASS / 1 FAIL. Cały wybrany zestaw 105 PASS / 2 FAIL. Drugi FAIL dotyczy zapisanego QA kafla C sprzed limitu DDR. Wersjonowany raport fali zwiększył liczbę punktów z 2 do 191, a maks. z 0,313 do 2,161 m. [Weryfikacja](pytest-gis.txt)

Zmieniono `REVIEW.md`, `STATUS.md` i artefakty tego zadania. Szczegóły z liniami i poleceniami reprodukcji są w [REVIEW.md](REVIEW.md).

Zakres statyczny. Unity, build #11, rzeczywisty reimport, regeneracja i nowe PNG High clear/overcast pozostają poza wykonaną weryfikacją. Kod produkcyjny i generowane dane pozostawiono bez zmian.

**Następny krok lidera** • `git log --oneline ee4fb1023..codex-review-morning-s25`. Przywrócić zgodność modelu wiaduktu ze specyfikacją i powtórzyć bramkę. Użyć fixture reimportu i DDR jako przypadków regresyjnych. Po kolejnej autoryzowanej regeneracji sprawdzić raport ścian i kadry High clear/overcast.
