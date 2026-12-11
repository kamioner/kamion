# B-175 · STATUS

- Baza worktree d7658c7eb99fa26de52856312e213201273e027a. Bieżący przy sprawdzeniu main d4cd9185c8afcb26e613f6ff9dd264ded44d02ee nie zawierał nowszych zmian w trzech plikach zadania. Ostatnia zmiana WorldStreamer to 2bdb2ef41.
- Przeczytano zasady, triage i ADR 0235/0273. Worktree ma Boot i DrivingLab, bez zaimportowanych scen DK65. Wykonam próbę kolejki na Boot, a test pary DK65 będzie warunkowy.
- Następna komenda pod slotem heavy `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.WorldStreamingPlayModeTests`.
- Dodano próbę bazową rzeczywistej kolejki na scenie Boot, z wyjściem przed 90% i przy 90%. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.WorldStreamingPlayModeTests.DestroyWhileNeighbourWaits_ReleasesQueue`.
- Cztery bramki budżetowe: 77 PASS w 197,80 s (wgpy.cmd, budgets.log). Następna czynna komenda: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-streaming-powrot` z próbą bazową po przydziale.
- Próba bazowa mierzy postęp następnej operacji Unity i liczbę scen przed przejściem Single do Boot. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.WorldStreamingPlayModeTests.DestroyWhileNeighbourWaits_ReleasesQueue` (w kolejce heavy).
- Reprodukcja na db4a03cdf (kod produkcyjny d7658c7eb), Win64. Przy 70% i 90% bramka po zniszczeniu pozostała zamknięta i następna operacja nie ruszyła w oknie 5 s. Oba testy oczekiwanie czerwone. Unity rejestruje dokładnie 1 wpis Scene w momencie zlecenia ładowania.
- Następna komenda przed zmianą kodu: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras cab-driver -OutputDir artifacts/codex-game-triage-s25/s25-streaming-powrot/before-clear` oraz odpowiednik overcast.
- VQA przed zmianą: Boot, Win64/Pc High, boot-eye-level, FOV 60, 2340×1080, clear i overcast. DrivingLab przerwał przed wyborem kadru (brak danych pojazdu w PrepareDrivingLabPreview). Następna komenda po poprawce: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter Game.Tests.StreamingWorkSchedulingTests`.
