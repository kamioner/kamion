# B-099 · Pasy i zakazy skrętu na ekranie kabiny

M (WORKING_VALUE) · codex-g7-pasy-gps-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-099

## Zakres zapisu

- `game/Assets/_Project/UI/Resources/CabDisplay/Nav/bialystok-industrial-c_route.bytes`
- `tools/worldgen/navgraph/tests/test_route_graph.py`

## Zadanie

Plik C ma KRTG v2. Porównaj bloki pasów i zakazy przez odcinek pośredni z aktualnym grafem C. Wyeksportuj sam zasób przez navgraph/build_route_graph.py z prywatnej kopii spójnych danych. Wersję wybiera eksporter według via_way.

## Odbiór

Przejedź ten sam wlot z nakazem i dozwolony objazd. Zapisz ID krawędzi, strzałki i trasę przed i po. Test odczytu ma zachować kierunki i wykluczyć zakazany skręt. Drugi eksport musi dać ten sam SHA.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-pasy-gps-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
