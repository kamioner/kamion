# B-1306 · codex-g37-b1306-s25

Start a2b6e13f4 zawiera a0ccf72ae. Dane i liczby prób to WORKING_VALUE.
Uruchomiono `dotnet run --project artifacts/codex-g37-b1306-s25/proba` (SDK 10.0.404). PASS 15/15.
[Przed](przed.log) i [po](po.log) zawierają wejścia i wyniki. Model bazowy porównuje pełny GUID N przez równość, symulując odczyt po ID. Nie było osobnego API wyszukiwania prefiksu.

| Filtr | Model bazowy | TryFind |
|---|---|---|
| AB, a, Ab0 | 0 | true, ab02… przed ab01… |
| ab01 | 0 | true, ab01… |
| pełny AB02… | 1 | true, ten sam paragon |
| abff (początek DeliveryId), AB na pustym wejściu | 0 | true, 0 |
| pusty, G, null, spacja przed AB, ab-, 33 cyfry hex, pełnoszerokie １ | 0 | false, 0 |

Pusty filtr również na pustym wejściu daje false. Przyjęto 1–32 znaki ASCII hex bez przycinania. Próby sprawdzają kolejność referencji, brak zmian tablicy i koszt 5,15 PLN w decimal. Wynik tylko do odczytu dla obu skórek, bez wyboru paragonu i zmian UI.

Pliki gry w game/Assets/_Project to Gameplay/FuelReceiptLookup.cs oraz Tests/EditMode/B1306Tests.cs z plikami .meta. Oba GUID unikalne w Assets.
W tym katalogu są STATUS.md, WYNIKI.md, trzy logi oraz proba/{Program.cs,Unity.cs,proba.csproj}.
MSBuild kopiuje FuelReceiptLookup, FuelLedger, DeliveryLedger, DeliveryReceipt i RefuelVolume do obj. Unity.cs zastępuje SerializeField i deklaruje Application, Resources, TextAsset oraz JsonUtility. Wywołania atrap silnika rzucają NotSupportedException. Próba omija pliki firmy i ładowanie ustawień.

[GIS](gis.log) 77/77 w 190,87 s. Uruchomiono przez wgpy.cmd z `-m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider uruchamia zbiorczo `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` przy odbiorze fali.
