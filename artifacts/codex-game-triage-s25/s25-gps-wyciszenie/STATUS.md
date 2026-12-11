# Status B-232

- Krok 1. Przeczytano reguły i ADR 0328/0329. Przydzielona czysta gałąź startuje z `fc8c85a757771d099a3506e8f98b567c0b68f4c3`, po bazie triage’u `1fae0ade2`. HANDOVER odnotowuje publikację 81/81 kafli #12. Kod odtwarzacza nadal pochodzi z `6c50cf2a5`, a audyt `206cb43fa` wskazuje identyczne tłumienie przy UI 0 i 50%.
- Następna komenda po dopisaniu regresji i zajęciu slotu heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests`.

- Krok 2. Dopisano regresje EditMode z próbkami `VoiceDuck01` i `DuckGain` dla UI 0, UI 50%, głośności komponentu, Muted, mastera i wyłącznika GPS. Kod odtwarzacza nadal bazowy.
- Następna komenda pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests`.
