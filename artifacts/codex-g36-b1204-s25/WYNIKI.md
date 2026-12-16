# B-1204 · codex-g36-b1204-s25

Start a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres karty.
Pliki w game/Assets/_Project to Gameplay/RefuelInterval.cs i Tests/EditMode/B1204Tests.cs oraz ich .meta. Oba GUID-y unikalne w Assets.

## Odtworzenie
`dotnet run --project artifacts/codex-g36-b1204-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje do obj źródła FuelLedger, DeliveryLedger, DeliveryReceipt, RefuelVolume i RefuelInterval. proba/Engine.cs zastępuje SerializeField atrybutem, a Application.persistentDataPath, Resources.Load, TextAsset.text i JsonUtility.FromJson zgłaszają NotSupportedException przy użyciu. proba/Program.cs tworzy rzeczywiste Receipt i Snapshot w pamięci. NUnit używa refleksji ze względu na wewnętrzny konstruktor Receipt.

## Wynik
Dane próby WORKING_VALUE, skróty GUID według pierwszego pola. Dostawa 4, po 1 l i 1 PLN/l.
- przed.log · Snapshot.Costs zwraca ID/sekundy 3/90, 1/10, 2/90 oraz w drugim wariancie jeszcze 3/90. Brak pola odstępu.
- po.log · PASS. W obu wariantach 3 wyniki. ID 1 brak poprzednika, ID 2 odstęp 80 s, ID 3 odstęp 0 s. Kolejność wejścia zachowana. Pusta historia daje pusty wynik.
- budzet.log · wgpy.cmd -m pytest -p no:cacheprovider -q dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge w tests/gis. 77 passed in 157.28s.

Wywołujący przekazuje historię jednej firmy, bo Receipt nie zawiera firmy. Przyjęto ArgumentException dla sprzecznych danych tego samego ID. Bez zapisu profilu i zmian UI.
Unity i EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B1204Tests przy zbiorczym odbiorze fali. Bez zmian wizualnych i renderów.
