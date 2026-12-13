# B-225 · Właściwa jakość obrazu po powrocie do menu

S (WORKING_VALUE) · codex-g7-jakosc-s25 · [Wiersz backlogu](../../../docs/owner/BACKLOG-S21.md) B-225

## Zakres zapisu

- `game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs`
- `game/Assets/_Project/Tests/EditMode/PcAutoTierTests.cs`

## Zadanie

Zweryfikuj w playerze macierz offline z B-225. Sprawdź zgodność aktywnego profilu z ustawieniem po ponownym wejściu do jazdy. W razie rozjazdu popraw kolejność stosowania profilu sesyjnego i zapisanego.

## Odbiór

Na izolowanym profilu udokumentuj auto, zapis Low, start z -tier High, powrót i restart bez flagi. High obowiązuje do końca sesji, wraca Low. Załącz odczyt aktywnego tieru i ekran ustawień.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła wiersza. Stosuj [zasady fali](../WYNIKI.md#wykonanie). Pracuj wyłącznie w osobnym worktree na pierwszym planie. Przy braku reprodukcji pokaż kontrolę i nie zmieniaj zachowania na ślepo. Raport przed i po oraz dowody zapisz w artifacts/codex-g7-jakosc-s25/. Po każdym kroku dopisz STATUS.md z kolejną komendą i zrób commit WIP.
