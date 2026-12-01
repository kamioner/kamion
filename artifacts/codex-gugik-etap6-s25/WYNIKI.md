# GUGiK · etap 6 · DW670

Gałąź `codex-gugik-etap6-s25`, commit danych `382820180`.
NMT i ORTO wzrosły z 4/44 do 44/44 lokalnych godeł każde. Pokrycie rdzeni obwiedniami obu produktów wzrosło z 0/21 do 21/21.
Cache przypina 88 plików. NMT 1 m obejmuje 40 godeł z 2025 i 4 z 2024. ORTO RGB 0,25 m obejmuje 17 godeł z 2025 i 27 z 2024.
Audyt NMT wykazał 21/21 PASS i zero brakujących węzłów przed naprawą w rdzeniach z marginesem 32 m (audit.csv).
Lokalne wiersze paczek wzrosły z 57/117 do 117/117. SHA-256 i CRC zweryfikowano dla 12 ZIP, łącznie 2949 wpisów.
NMPT wzrosło z 0 do 19/21 pełnych rdzeni w PL-EVRF2007-NH. Na dw670-01 EVRF pokrywa 0%, na dw670-02 81,60%. WCS zwrócił w lukach zera bez znacznika NoData.
Dla obu kafli pobrano oddzielny NMPT PL-KRON86-NH. Ma 100% ważnych komórek w każdym rdzeniu z marginesem. Przed użyciem z NMT EVRF pozostaje uzgodnienie układu pionowego.
224 zweryfikowane pliki zajmują 5 456 168 033 B, w tym zasoby zastane. Odbiór obejmuje 88 arkuszy NMT/ORTO, 12 ZIP, 40 arkuszy NMPT i 84 bloki WCS.
Pobieranie z oficjalnych WFS/WCS i opendata.geoportal.gov.pl, do trzech połączeń, transfer arkuszy i ZIP ze wznowieniem. Wolne miejsce C: 198 653 874 176 B na wejściu, 188 977 074 176 B przed zapisem raportu.
Zmieniono arkusze.csv, pokrycie.csv, paczki-powiatowe.csv, cache.csv i PLAN.md w Data/Plans/d67-etap6. Dodano 13 manifestów w Data/SourceManifests z URL, datą, SHA-256, licencją oraz atrybucją. Przebieg zapisano w STATUS.md.
Dowody w katalogu raportu obejmują weryfikacja.csv, audit.csv, nmpt-pokrycie.csv, plany transferu, skrypty i logi. Kopia dla lidera zawiera także XML skorowidzów. Cztery zestawy budżetowe i testy etapu 6 zakończone wynikiem 66 passed (testy-koncowe.txt).
Unity, build_world i visual-qa pominięto zgodnie z zakresem. Brak renderów High clear/overcast. Gałąź lokalna, bez scalenia i push.
Następny krok lidera po przeglądzie i integracji, z katalogu repozytorium:
```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/wave_inputs.py Data/Plans/d67-etap6 --write
```
