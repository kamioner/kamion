# Q5-10 — szew materiału gruntu

**Łatka sprawdzona offline. Odbiór otwarty.** HEAD bcf9719c7c nie zawiera fabryki KtlRoot. Zmiany gry są w seam.patch. Na gałęzi zadania zmieniono STATUS.md i niniejsze artefakty. Bez zmian archiwum, danych wspólnych i ustawień.

## Wynik

| Pomiar | dw678-11 / 092-092 północ | knyszyn-w / 090-108 wschód |
|---|---:|---:|
| Profile RGBA sceny w KTL przed → po | 0 → 513 | 0 → 513 |
| Teksle brzegu z pełną wagą sceny przed → po | 0 → 1024 | 0 → 1024 |
| Maks. różnica LOD0 względem profilu LOD2 przed, jednostki 8-bit | 34 | 41 |
| Aktywne teksle po zmianie | 16079 | 15198 |
| Linie skrócone przy granicy działki | 31 | 154 |
| Poligony sekcji 3 | 64 | 82 |

Przed oznacza pokrycie Q5-05 bez udziału sceny. Po oznacza wynik CPU. W obu przypadkach po zmianie 0 rozbieżnych bajtów względem wypieku LOD2 z 8 GLB na scenę. Model próbkowania CPU co metr w 2049 punktach po ponownym odkodowaniu profilu spełnia tolerancję 0,01 jednostki 8-bit (WORKING_VALUE). Cztery powtórzenia tej kontroli nie wykonują przełączeń LOD Unity. Rzeczywista różnica po stronie GPU, barwa, bruzdy, szerokość widocznego pasa, koszt playera i poprawność kompilacji shadera UNVERIFIED.

KtlCover.cs używa sekcji 3 i zapisuje wagę w alfa mapy 2 m. Wygaszenie 32 m i korekta sceny na 4 m to WORKING_VALUE. Pierwsza zmiana poligonu kończy wpływ sceny, także w próbie A/B/A. Ograniczeniem pozostaje rozdzielczość mapy Q5-05 i filtrowanie na krawędzi. WorldPBR.shader używa wspólnego profilu dla LOD sceny i KTL, tej samej projekcji świata i przesuwa współrzędne mozaiki o długość kafla do układu sąsiada. KtlRoot.cs przywraca materiały przy usunięciu. Bez załadowanego sąsiada z materiałem _GROUNDMASKS pozostaje powierzchnia Q5-05. Sprawdzić również późne załadowanie sceny.

## Odtworzenie

Z katalogu repozytorium polecenie poniżej tworzy prywatne kopie i sprawdza oba warianty.

    pwsh artifacts/codex-ktl-q5-10-s25/check.ps1

offline.log dokumentuje Roslyn .NET 10, 0 błędów i ostrzeżeń w obu wariantach. Użyto DLL Unity i NUnit, Stubs.cs zastępuje otoczenie fabryki, Jobs i elementy test runnera. Probe.cs wykonuje rzeczywisty KtlReader, sekcję 3, Rasterize bez opcjonalnej tekstury koron, SetWeights oraz odczyt profilu na candidate Q5-07. Bez wykonywania silnika. budgets.log zawiera 77 PASS z czterech wskazanych zestawów na gałęzi. masks.log i profiles.txt pochodzą z generatora aktualizującego też seam.patch.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-ktl-q5-10-s25/bake.py

## Integracja lidera

1. Baza bez etapowania to 764a752299 Q5-05. Wariant etapowany wymaga fabryki a5c8a64a03 z factory.patch Q5-04 oraz streamera i review Q5-04. Z Q5-05 zachować KtlCover.cs z meta i zmiany LabBuild. Gdy etapowany KtlRoot nadal ma jednolity materiał NMT, zastosować q04-cover.patch zamiast hunka KtlRoot z cover.patch Q5-05. Pominąć adapter, jeśli sekcja 3 jest już podłączona. Q5-06 dotyczy profili drogowych i wymaga osobnego sprawdzenia. Q5-07 dostarcza wysokości i próbki kontrolne.
2. Po połączeniu bazy wykonać poniższe polecenia. Sprawdzono czyste kopie Q5-05 i wariant z zastąpionym KtlRoot Q5-04. Pełny streamer i pozostałe równoległe zmiany UNVERIFIED.

    git apply --check artifacts/codex-ktl-q5-10-s25/seam.patch
    git apply artifacts/codex-ktl-q5-10-s25/seam.patch

3. Q5-19 ustawia KTL_INPUT na katalog z manifestem obejmującym oba kafle i uruchamia KtlFactoryTests.GroundWeightsAreBoundedAndMonotone i KtlFactoryPlayTests.GroundProfilesSurviveLodAndReload. PlayMode ma syntetycznego sąsiada z LODGroup. Potrzebny osobny odbiór rzeczywistych scen. Przed Unity sprawdzić PHONE_RUN i zająć heavy, po zakończeniu zwolnić.
4. Q5-19 porówna Win64 D3D11 High 1280×720 clear i overcast, photos/cameras.txt i seams KtlReview względem artifacts/codex-ktl-odbior-unity-s25/retest/final, bez zmiany kamery, celu i FOV. Osobno zbliżenia obu szwów. Sprawdzić linie barwy, bruzdy, rozmycie, granice działek oraz zmianę LOD i ponowny wczyt. W D107 nie wykonywano Unity, renderu ani build_world.
