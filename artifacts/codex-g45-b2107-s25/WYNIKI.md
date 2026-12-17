# B-2107 — plan przejazdów wózka

Gałąź codex-g45-b2107-s25. Model c5d203d3e, testy b2c924e6a. Ścieżki za niewypełnione $p i $q dobrano według CargoFit i B1913Tests.
W game/Assets/_Project dodano Gameplay/DockTransferLift.cs oraz Tests/EditMode/B2107Tests.cs i oba .meta. Poza grą dodano próbę, logi i wpisy STATUS.md.

## Przed i po (WORKING_VALUE)
CargoFit z b887c95397 oceniał jedynie zgodność. Dla A 4 kg i limitu 1 szt./4 kg deklaracja null daje Unknown → Unknown, None daje Incompatible → Incompatible, Pallets daje Compatible → Complete (1 przejazd). Flaga 128 daje Unknown nawet przy błędnych limitach.
Dalej deklaracja Pallets, przed zawsze Compatible. Kolejka Z 4, a 6, A 1, B 2 kg.

| Limit szt./kg | Wynik | Przejazdy z masą w kg |
|---|---|---|
| 4/10 | Complete | Z,a 10 oraz A,B 3 |
| 3/20 | Complete | Z,a,A 11 oraz B 2 |
| 4/5 | Blocked na a | Z 4 |
| 4/3 | Blocked na Z | 0 |

Pusta kolejka przy 1/1 daje Complete i 0 przejazdów. X long.MaxValue i Y 1 przy maksymalnych limitach dają 2 przejazdy. Null kolejki, limit 0 szt., limit −1 kg, powtórzone ID, ID ze spacją jako jedynym znakiem i masa 0 dają InvalidInput bez przejazdów.
Założenia: całkowite dodatnie kg, unikalne ID porównywane Ordinal. Blokada kończy odczyt kolejki. Brak danych czasowych w zadaniu, model nie wyznacza godzin.

## Dowody
- dotnet run --project artifacts/codex-g45-b2107-s25/proba — SDK 10.0.404, C# 9, kontrola przepełnienia, dotnet.log PASS 144 asercje. 16 przypadków, każdy plan liczony dwukrotnie z kontrolą stanu, ID blokady, grup, mas i niezmienności wejścia. Kopie modelu i CargoFit bez atrap. Program.cs używa własnej asercji zamiast NUnit.
- pytest.log — wgpy.cmd -m pytest -q dla tests/gis/test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py, 77 zaliczonych w 68,27 s.
- Unity UNVERIFIED zgodnie z D107. Lider uruchamia Game.Tests.EditMode.B2107Tests przy odbiorze fali. Bez zmian UI, ekonomii, scen i danych, bez visual-qa.
