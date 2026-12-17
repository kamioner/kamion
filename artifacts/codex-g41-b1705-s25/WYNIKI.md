# B-1705 · codex-g41-b1705-s25

Wynik offline PASS. Start gałęzi 36f0a0379 zawiera bazę 56bd151e3.
W game/Assets/_Project dodano Gameplay/ChillReserveStops.cs i Tests/EditMode/B1705Tests.cs wraz z dwoma unikalnymi .meta.
W katalogu raportu znajdują się STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.
Komenda z katalogu worktree `dotnet run --project artifacts/codex-g41-b1705-s25/proba` (SDK 10.0.404, C# 9, kontrola przepełnień).
Projekt kopiuje CargoFit.cs i ChillReserveStops.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity.
Baza w 04e0d325c i przed.log. Wynik w po.log, 21/21 PASS. Dane prób WORKING_VALUE w ml, pojemność 1000, start 600, rezerwa 200.

| Odcinki (zużycie, tankowanie) | Przed dla Refrigeration | Po |
|---|---|---|
| (400,0) | Compatible | 200 ml, bez niedoboru |
| (400,0) (1,801) | Compatible | postój 2, 199 ml przed tankowaniem, brakuje 1 ml |
| (400,801) | Compatible | InvalidInput, przekroczenie o 1 ml |

Dla tych samych tras null zachowuje Unknown, None zachowuje Incompatible. Oba kończą ocenę przed obliczeniami.
Postoje od 1. Pusta trasa nie ma postoju do oceny. Niedobór obejmuje brak do dojazdu i rezerwę. Po wyczerpaniu paliwa przed dojazdem dalsze tankowania są nieosiągalne. Błędne dane mają pierwszeństwo przed ostrzeżeniem.
gis.log potwierdza 77 PASS przez wgpy.cmd dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge.
Unity UNVERIFIED (D107). Lider uruchamia pięć testów B1705Tests w zbiorczym EditMode. Bez zmian UI, profilu i scen, bez visual-qa i build_world.
