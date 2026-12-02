# Fala 25 · etap 7 S19 do Krynic

Lider integruje plan i uruchamia skrypty w osobnym worktree na gałęzi `regen-wave-25-s25`. Źródła PBF i GUGiK muszą wskazywać wspólny cache. `d67-full` dostarcza siedem kotwic. Żaden nowy kafel etapów 1–6 nie jest kotwicą tej trasy. Kolejka korzysta z `regional-waves.lock` i slotu heavy, więc fazy uruchamia się kolejno, na pierwszym planie.

```powershell
pwsh -File artifacts/regen-wave-25-s25/prepare.ps1
pwsh -File artifacts/regen-wave-25-s25/chain.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/regen-wave-25-s25/linki.py --apply
pwsh -File artifacts/regen-wave-25-s25/final.ps1
```

- `prepare` weryfikuje manifesty i GLB, kontroluje NoData kotwic, importuje materiał bazowy i wykonuje High clear/overcast.
- `chain` materializuje indeksy offline i odtwarza dane obu nowych kafli oraz obu północnych kotwic przed siatkami. Następnie sprawdza relacje względem PBF, wykonuje kontekst szwów, kontrolę trasy, Low/High, eksport trasy, KRTG i KNAV oraz import scen. Awaria aktualizacji kotwicy pozostawia znacznik wznowienia.
- `linki.py` testuje kandydaturę bez zapisu. `--apply` zapisuje ją po zaliczeniu obu kierunków i dawnych połączeń DK65. Jeśli punkty pasów po buildzie nie mieszczą się w tolerancji, poprawić jawne nadpisania w `route_links.WORKING_VALUE.yaml` i ponowić bramkę.
- `final` weryfikuje szwy i budżety GIS oraz zapisuje pary High clear/overcast z i bez sąsiadów. Obejrzeć PNG w głównym `artifacts/regen-wave-25-s25/vqa`. Odbiór obejmuje łącznicę Jeroniki, mosty na Białej i Supraśli, kolej, Dobrzyniewo, obie jezdnie i przejazd starej trasy przez Fasty. Nowe kafle mają tylko kadry po imporcie.
- Po odbiorze wizualnym i przejeździe obu kierunków uruchomić `pwsh -File artifacts/regen-wave-25-s25/final.ps1 -VisualAccepted`. Bramka sprawdzi odciski PNG i opublikuje katalog polski, linki i graf regionów.
- Do ponownego importu służy `pwsh -File artifacts/regen-wave-25-s25/reimport.ps1 -Tile <id>`. Opcja `-WhatIf` pozwala sprawdzić zakres każdej fazy.

Początek i koniec linku leżą na wybranych jezdniach. Odbiór przejazdu można wykonać ręcznie. Przed reklamowaniem startu Autopilotem z menu potwierdzić punkt startowy dla obu kierunków, ponieważ WorldStreamer wymaga zbieżnego początku trasy przy `replaces_route`.
