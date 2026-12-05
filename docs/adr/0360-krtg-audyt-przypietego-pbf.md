# ADR 0360 — Ścisły audyt KRTG z przypiętym PBF

Status: proponowany, 2026-12-05. Bloker buildu #12. Uzupełnia ADR 0150 i 0358 oraz §5 procedury BUILD-12.

## Decyzja

Publikacyjny audyt uruchamia `--strict-restrictions --pbf <przypięty ekstrakt>`. Generator odczytuje PBF raz na uruchomienie. SHA-256 musi zgadzać się z `source_sha256` kafla. Nowe rozstrzygnięcia wymagają zgodności całego znormalizowanego wpisu z relacją o tym samym ID w ekstrakcie i prawidłowych typów członów. Audyt czyta istniejący JSON i grafy. Bez parametru `--pbf` oraz bez odświeżenia obowiązują dotychczasowe metadane `parking_aisle_ways` i klasyfikacja strict.

- **Odfiltrowana alejka parkingowa.** Obowiązuje reguła ADR 0150 dla prostej relacji z węzłem `via`. PBF musi oznaczać drogę jako `highway=service` i `service=parking_aisle`. Alejka musi być nieobecna w grafie źródłowym i efektywnym. Druga droga musi dochodzić do węzła `via` w grafie źródłowym. Dla `only_*` reguła dotyczy wyłącznie alejki w roli `from`. Audyt wypisuje ID i zachowuje filtrowanie alejek.
- **Wyłącznie warunkowy zakaz lub nakaz.** Prosta relacja z węzłem `via`, dwiema drogami obecnymi w PBF i połączonymi w tym węźle w grafie źródłowym otrzymuje `UNVERIFIED`, jeśli ma `restriction:conditional` z zapisem `no_* @ …` lub `only_* @ …` i brak reguły bezwarunkowej. Audyt wypisuje ID i wartość tagu. Planer nie ma obsługi warunku i nie koduje go jako zakazu całodobowego. Brak mapowania reguły bezwarunkowej nadal podlega zwykłej bramce strict, także przy obecności tagu warunkowego.
- **Niepełna relacja w ekstrakcie.** Prosta relacja z węzłem `via` otrzymuje `UNVERIFIED`, gdy PBF pomija dokładnie jedną rolę `from`/`to` albo wskazuje w niej drogę nieobecną w PBF i w obu grafach, a drugi człon występuje w PBF i dochodzi do `via` w grafie źródłowym. Dotyczy `no_*` oraz brakującego `from` w `only_*`. Przy brakującym `to` w `only_*` zachowane jest lokalne FAIL, ponieważ nakaz może wykluczać inne wyjazdy. Raport podaje ID, rolę i ID brakującej drogi, jeśli PBF je niesie. Niepełność ekstraktu pozostaje odrębna od przycięcia na granicy kafla.

Zwykły brak lokalnego dopasowania nadal daje kod 1 przed zapisem zasobu danego kafla. Na przykład droga obecna w PBF, ale pominięta przez generator i bez potwierdzonych tagów alejki, wciąż wymaga wyjaśnienia. Przegląd przypadków `UNVERIFIED` odbywa się po ID w raporcie. KRTG zachowuje format v2/v3 oraz dotychczasową obsługę granicy, via-way, zamknięć i dostępu HGV.
