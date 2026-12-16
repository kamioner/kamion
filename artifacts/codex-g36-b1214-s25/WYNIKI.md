# B-1214 • codex-g36-b1214-s25

Start gałęzi a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres z karty.
Wspólny wynik dla obu skórek. Wywołujący przekazuje saldo w PLN i kolejne kursy jednej zmiany jednego profilu, od najstarszego. Tylko Recovered ma numer kursu (od 1). Przy saldzie początkowym >= 0 przyjęto NoInitialLoss. Pusta lista przy stracie daje NotReached. Brak podsumowania lub Profit przed odrobieniem straty daje Uncertain.

## Dowody offline

`dotnet run --project artifacts/codex-g36-b1214-s25/proba` (SDK 10.0.404). Log bazowy przed.log z 04afc3720, wynik po zmianie po.log. PASS 7/7. Kwoty prób WORKING_VALUE.

| Start PLN | Baza TripNetSummary.Profit (bez numeru kursu) | BreakEvenSequence |
|---|---|---|
| −6 | 2, 4, 1 | Recovered, kurs 2 (−4 → 0) |
| −6 | 2, null, 5 | Uncertain, bez numeru |

Pozostałe asercje obejmują późniejszą lukę, ułamek grosza, stratę na paliwie, pustą zmianę oraz start od zera.
MSBuild kopiuje do obj rzeczywiste BreakEvenSequence, TripNetSummary, DeliveryReceipt, DeliveryLedger, FuelLedger i RefuelVolume. Próba tworzy dane w pamięci. Unity.cs zastępuje SerializeField pustym atrybutem. Application.persistentDataPath, Resources.Load, TextAsset.text i JsonUtility.FromJson rzucają NotSupportedException przy użyciu. Próba nie ładuje konfiguracji ani zapisów.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — gis.log, 77/77 PASS, 195,32 s.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BreakEvenSequence.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1214Tests.cs i .meta
- artifacts/codex-g36-b1214-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, gis.log i proba/{proba.csproj,Program.cs,Unity.cs}.

Unity i NUnit EditMode UNVERIFIED (D107). Lider uruchamia B1214Tests w zbiorczym odbiorze fali. Bez zmian UI, scen, źródła danych i profilu. Bez Unity, visual-qa i build_world.
