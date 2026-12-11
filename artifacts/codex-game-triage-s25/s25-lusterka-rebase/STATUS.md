# B-177 · Status

- Start na `fc8c85a757771d099a3506e8f98b567c0b68f4c3`, HEAD czystej gałęzi przygotowanej i uruchomionej dla B-177. Triage `1fae0ade2`. ADR 0003 i 0235 potwierdzają `pNowe = pStare + offset`.
- W tym worktree są sceny `Boot` i `DrivingLab`. W `_Generated` są Truck i Trailer, brak scen regionów Win64 potrzebnych na szew. VQA szwu `UNVERIFIED`.
- Następna komenda po przygotowaniu testu regresji: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod slotem heavy.

- Przygotowano deterministyczny ślad 144 klatek i pomiar GC. Kod bazowy dostaje jawne dt i numer klatki z LateUpdate, z zachowaniem rachunku próbki.
- Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod heavy.

- Pierwszy import dla próby bazowej przerwany po powtarzającym się Windows error 112 i stanie 0 B wolnego na D:. Cache Unity przenoszony do katalogu tymczasowego na C:. Skorygowano kontrolną klatkę postoju przed skrętem na 79, po pełnych 32 krokach bez ruchu.
- Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod heavy po przeniesieniu cache.
