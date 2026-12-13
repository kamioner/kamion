# B-244 · Hamowanie z kołami po jednej stronie na mokrym

M (WORKING_VALUE) · codex-g7-hamowanie-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-244

## Zakres zapisu

- `game/Assets/_Project/Vehicle/Runtime/UnityGroundQuery.cs`
- `game/Assets/_Project/Tests/PlayMode/VehicleLabTests.cs`

## Zadanie

§6j PHYSICS_VALIDATION zawiera już wynik runnera. Dodaj próbę PlayMode na dwóch przylegających podłożach tworzonych w teście. Odwróć strony i zarejestruj materiał każdego koła przy przekroczeniu granicy. Popraw błędne utrzymanie materiału w pamięci podręcznej tylko po reprodukcji.

## Odbiór

Dla pustego i załadowanego zestawu zestaw z runnerem drogę, znoszenie, ABS i kąt przegubu. Zamiana stron odwraca kierunek znoszenia. Jednolita nawierzchnia pozostaje bez regresji. Udokumentuj tolerancję z powtórzeń.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-hamowanie-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
