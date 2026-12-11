# B-231 — STATUS

- Sprawdzono reguły, ADR 0302 i bieżący SHA `fc8c85a757771d099a3506e8f98b567c0b68f4c3`. HANDOVER nadal odnotowuje oczekiwanie na odbiór #12. Oczekuję na potwierdzenie zwolnienia zamrożenia i wskazanie bazy.
- Analiza statyczna potwierdza, że postęp jazdy może zmienić dane `Guidance` bez zmiany klucza pełnej mapy. Baza wykonawcza, odtworzenie w Unity i odbiór mają status `UNVERIFIED`.
- Po potwierdzeniu bazy najpierw sprawdzić `git rev-parse HEAD`. Po sprawdzeniu `PHONE_RUN` wykonać `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-eta-na-mapie` i zacząć od próby bazowej przed zmianą kodu.
