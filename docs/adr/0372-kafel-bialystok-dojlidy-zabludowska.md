# ADR 0372 — kafel Białystok Dojlidy / Zabłudowska

## Decyzja

Kafel nr 12 obejmuje pełne pole (3, −4) w siatce ADR 0203. EPSG:2180 bbox `[783115, 587007, 785163, 589055]` i kotwica `[784139, 588031, 157.45]`. Wysokość pochodzi z NMT 2025 w PL-EVRF2007-NH. Rdzeń i kontekst korzystają z GUGiK 2061 i 2002. Zachowano obszar poza administracyjną granicą miasta zgodnie z kontraktem siatki.

Przypięto NMT 2025 zgodny z planami Dojlid-Stoczni i Dojlid-Górnych. Na każdym z tych szwów po dwa wspólne arkusze mają identyczne SHA. ORTO RGB 2024 0,25 m służy do QA. Ingest odtwarza zaakceptowane wejścia na podstawie planu z `codex-bialystok-ingest-s25` i przypiętego PBF Geofabrik 261108.

Trasa kontrolna wykorzystuje publiczny ciąg trunk Zabłudowska–Szosa Zabłudowska. Punkty N i E są osiami grafu na krawędzi. Wybór trasy i kadry są jawne w `route_endpoints.json`, `control_cameras_place.authored.json` i `junction_checks.authored.json`. Wjazdy na działki 264843214 i 1432555870 są `UNVERIFIED` dla zestawu ciężarowego.

## Odbiór

`build_region --offline-index` wygenerował 238 węzłów, 241 krawędzi i 759 budynków. Pełne rastry NMT 2049² i ORTO 8192² mają 0 braków w polu oraz potwierdzone SHA. Szwy i dojazdy opisują [SZWY](../../artifacts/bialystok-dojlidy-zabludowska/SZWY.md) i [DOJAZDY](../../artifacts/bialystok-dojlidy-zabludowska/DOJAZDY.md).

Oba kierunki mają po 23 krawędzie i zero wykrytych kolizji. Cztery próbki E→N poza bbox wymagają odbioru granic. [Raport offline](../../artifacts/bialystok-dojlidy-zabludowska/WYNIKI.md).
