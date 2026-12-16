# B-1307 · codex-g37-b1307-s25

Start a2b6e13f4 zawiera a0ccf72ae. Próba offline PASS (.NET SDK 10.0.404).

`dotnet run --project artifacts/codex-g37-b1307-s25/proba`

Dane WORKING_VALUE i logi w [base.log](base.log) oraz [after.log](after.log).
Przed zmianą FuelLedger.Snapshot zwrócił 4 paragony za 68,75 PLN bez grupowania.
Po zmianie na tych samych danych pozostają 4 paragony. Audyt wskazał jedną grupę
kursu A w sekundzie 42 (3 + 5 = 8 l, 50,00 PLN). Kurs B w sekundzie 42 (2 l)
i kurs A w sekundzie 43 (1 l) pozostały pojedyncze.
Dodatkowe asercje PASS dla pustego wejścia, braku mutacji, powtórzenia ID,
kolejności pierwszego wystąpienia i kosztu 13,127 PLN z dwóch cen.
W obrębie grupy liczy się pierwsze wystąpienie ID. Audyt sumuje decimal Cost,
nie ocenia poprawności zakupów i nie zmienia księgi ani UI.

Nowe pliki w game/Assets/_Project to Gameplay/RefuelSplitAudit.cs
i Tests/EditMode/B1307Tests.cs wraz z plikami .meta. W katalogu raportu
dodano STATUS.md, WYNIKI.md, oba logi i proba/{proba.csproj,Program.cs,Engine.cs}.
Projekt kopiuje do obj/src rzeczywiste FuelLedger, DeliveryLedger, DeliveryReceipt,
RefuelVolume i RefuelSplitAudit. Engine.cs zastępuje atrybut SerializeField.
Dostęp do Application, Resources, TextAsset i JsonUtility rzuca wyjątek.
Próba używa konstruktorów w pamięci, bez odczytu konfiguracji i zapisu profilu.

Unity i trzy testy NUnit EditMode UNVERIFIED do zbiorczego odbioru fali przez lidera (D107).
Bez visual-qa i testów GIS. Zakres obejmuje wyłącznie logikę C#.
