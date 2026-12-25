# Porządki 25.12.2026 • codex-disk-cleanup122-s25

Wolne przed pracą w bajtach — C 44839247872, D 51623776256, E 48725192704.
Sprawdzono instrukcje lidera, kolejki, statusy i rejestr Git. Pierwszy odczyt wykazał tylko dwa zakończone scalone worktree, oba chronione przez rmwt.ps1 (codex-odbior-13-s25 i codex-luk-wiadukt-s25). Bez usuwania worktree i gałęzi.

Poza rejestrem pozostają tile-bialystok-dojlidy-gorne-s25 (ochrona) i codex-game-triage126-s25 (exit=0, merge-base --is-ancestor zwróciło 1, zachowano do odbioru). Oba katalogi grok z odłączonym HEAD są zarejestrowane i zablokowane. Próba git worktree prune --dry-run -v nie wskazała nic do usunięcia.
