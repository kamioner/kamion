# Wyniki przeglądu technicznego ODbL #11
Gałąź `codex-odbl-review-prep-s25`, implementacja `748e2ce39`. Przed pracą brak szkicu dla właściciela, po pracy dwa zweryfikowane skróty i 0/3 zgód. Wydanie publiczne czeka na odbiór.
- Zmiany: `docs/owner/ODBL-PRZEGLAD.md`, `scripts/prepare-odbl-review.py`, `STATUS.md` oraz ten raport.
- Build `kamion-0.1.0-11a8220e84-regions`: 158 plików danych, 29 737 085 689 B. SHA-256 treści zgodny z zapisem: `91cfc1d66955765d19562542f7152be6199c8756644081ec67fb97012695b6f7`.
- Oferta z powiązanej migawki: 2 789 402 B, SHA-256 `f7904ab9e66dd44a3a4a5b5e71514d080f0d4e788ee53a5c39f489c3f1252a4c`. 116 pozycji, w tym 54 KNAV, 54 KRTG i 4 JSON danych. Manifest odnotowuje 32 424 pominięte samodzielne obrysy BDOT10k.
- Dowody w `odbior/`: ZIP oferty, notices, manifest, lista wszystkich wpisów i `odbl-review.draft.json`. To materiały odtworzone z buildu. Zewnętrzna paczka Windows i ekran działającego playera pozostają do porównania.
- `testy.txt`: 139 testów dystrybucji i czterech wskazanych modułów GIS przeszło. `bramka.txt`: walidator odrzucił szkic.
- Kolejny krok lidera: `Get-Content -Encoding utf8 docs/owner/ODBL-PRZEGLAD.md`. Właściciel dokumentuje zakres oferty, R-P1-1 i dostęp odbiorcy. Bez podpisanej decyzji, uruchamiania Unity, budowania świata ani publikacji.
