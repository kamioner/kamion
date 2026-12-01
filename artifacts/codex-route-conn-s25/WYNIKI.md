# Fala 19 — spójność trasy DW669

Gałąź `codex-route-conn-s25`. Prywatny build_region Bacieczek dał 732 węzły i 833 krawędzie. Pozostałe 13 kafli sprawdzono na przypiętym OSM, z przycięciem, filtrami, korektami grafu i kierunkami zgodnymi z generatorem.
Przed poprawką przechodziło 12/14 tras i 22/26 odcinków. Po poprawce przechodzi 14/14 tras i 25/25 odcinków.
Bacieczki: via[2] n6760751183 i via[3] n6760759902 leżą na bocznych drogach w różnych słabo spójnych składowych. Via zastąpiono węzłami n2284375323 i n3245094122 na południowej trasie DW669.
Paderewskiego: via[2] trafiał na n5937684364 poza DW669. Usunięto go, ponieważ sąsiednie via są końcami jednej krawędzi DW669 (OSM way 228641549).
Zmienione pliki: dwa route_endpoints.json, tools/worldgen/roads/build_world.py, chain.ps1 fal 19–22, STATUS.md, audit.py i WYNIKI.md.
Bramka i generator używają tej samej funkcji. Próba na pierwotnych punktach: exit 1 i komunikat z parą via oraz ID. Po korekcie: exit 0, 10 węzłów.
Prywatny build_world --context dla Bacieczek: exit 0, 1755 s, 64 GLB, High 701 MiB, Low 246 MiB. Brak pliku turn_restrictions.json, więc zakazy skrętów pozostają UNVERIFIED.
Testy etapów 1–6, cztery wymagane zestawy budżetowe, testy tras i wejść offline: 148 passed, 61,06 s.
Dowody: before.log, after.log, gate-before.log, gate-after.log, region.log, world.log, tests.log. Produkty generatora zachowano prywatnie.
Zgodnie z zakazem uruchamiania Unity pominięto import i visual QA High clear/overcast. Nie sprawdzono przejazdu zestawem w grze.
Lider: po integracji zmian w katalogu wykonawczym fali 19 wznowienie przez `pwsh artifacts/regen-wave-19-s25/chain.ps1`. Łańcuch pomija kafle z istniejącym znacznikiem done.
