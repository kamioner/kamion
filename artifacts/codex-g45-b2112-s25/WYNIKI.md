# B-2112 · wynik offline

.NET SDK 10.0.404, dotnet run --project artifacts/codex-g45-b2112-s25/proba. Kopie CargoFit.cs i DockTransferLane.cs z Gameplay. Bez atrap. Program.cs sprawdza status przed i po, trzy sekwencje i brak zmian w obu wejściach. 55/55 asercji. Puste pole oznacza pustą sekwencję. Każda litera w próbie oznacza osobne ID.

~~~text
WORKING_VALUE lane|request|declared|CargoFit|status|prefix|aside|missing
ABCD|AD|Pallets|Compatible|Compatible|ABCD|BC|
ABCD|A|Pallets|Compatible|Compatible|A||
ABCD|D|Pallets|Compatible|Compatible|ABCD|ABC|
ABCD|ZY|Pallets|Compatible|Compatible|||YZ
ABCD||Pallets|Compatible|Compatible|||
|A|Pallets|Compatible|Compatible|||A
aABC|ZBBAx|Pallets|Compatible|Compatible|aAB|a|Zx
AB|BZ|null|Unknown|Unknown|||
AB|BZ|None|Incompatible|Incompatible|||
AB|BZ|8|Unknown|Unknown|||
ArgumentNullException lane
ArgumentNullException requested
ArgumentException lane
ArgumentException lane
ArgumentException requested
PASS 55
~~~

Dane WORKING_VALUE. Dla ABCD i AD wcześniej dostępna była sama zgodność Compatible. Teraz prefiks ma 4 sztuki, do odstawienia 2, braków 0. Koniec prefiksu wyznacza ostatnia obecna żądana sztuka. Same braki dają prefiks długości 0.

Przy Compatible null zamiast kanału lub żądań daje ArgumentNullException. ABB, pojedyncza spacja w kanale i null jako żądane ID dają ArgumentException. ID sztuk unikalne, żądania deduplikowane, braki sortowane Ordinal. Indeks plus jeden nie przekracza Count. Model nie sumuje czasów ani ilości. Karta FIFO nie zawiera okien czasowych ani dodatkowych limitów.

Logi dotnet.log i pytest.log. Przez wgpy.cmd przeszło 77/77 testów z test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge w 73,32 s.

Brak BACKLOG-S40.md i nierozwinięte $p oraz $q. Przyjęto Gameplay/DockTransferLane.cs i Tests/EditMode/B2112Tests.cs pod game/Assets/_Project wraz z .meta. Bez UI i zmian wizualnych. Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B2112Tests przy odbiorze fali.
