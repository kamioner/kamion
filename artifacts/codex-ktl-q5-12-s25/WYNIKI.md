# Q5-12 | podlaskie-121-090 | D107 offline

**Łatka sprawdzona na kopii. Brak integracji i odbioru Unity.**
HEAD gałęzi codex-ktl-q5-12-s25 nie zawiera fabryki. Sprawdzono gałęzie Q5-04 (WorldStreamer), 05 (fabryka i pokrycie), 06 (profile dróg), 07 (szew NMT) oraz 11 (woda). Próba używa kodu Q5-05 764a752299 i water.patch z Q5-11 f2eb2178f3. Nie odtwarza całego streamingu ani ponownego eksportu GIS.

Po integracji fabryki, Q5-05 i Q5-11 lider wykonuje z korzenia repo
```powershell
git apply --check artifacts/codex-ktl-q5-12-s25/shore.patch
git apply artifacts/codex-ktl-q5-12-s25/shore.patch
```
Łatka zmienia World/Runtime/Procedural/{KtlRoot,KtlCover,KtlWater,KtlPoints}.cs oraz Tests/{EditMode/KtlWaterTests,PlayMode/KtlWaterPlayTests}.cs. WorldStreamer → KtlRoot.Build → sekcja 3 Rasterize → sekcja 4 Terrain/PublishWater → sekcja 5 Points. Maska pozostaje dostępna do końca odczytu punktów. Kontakt uzyskano wygaszeniem wysokości tafli względem NMT. Geometria gruntu i collider są bez zmian. WORKING_VALUE pas 2 m, maks. odsunięcie 8 cm z Q5-11, wilgotna ziemia sRGB (61,65,48). Cięcie kafla traktowane jako kontynuacja wody, interpolacja na wspólnych węzłach co 2 m. Zgodność końców odcinków maski po obu stronach jest założeniem. Filtr dotyczy podstaw drzew, zasięg koron UNVERIFIED.

| Pomiar .NET na 121-090 | Q5-11 | Q5-12 |
|---|---:|---:|
| Trójkąty tafli | 442143 | 475893 |
| Pole XZ m² | 2363393,033138 | 2363393,033136 |
| Min / maks. tafla minus płaszczyzna NMT, mm, wszystkie wierzchołki | 79,975 / 80,024 | −0,026 / 80,021 |
| Instancje PTS1 | 2864 wejściowe | 2851 po filtrze |

Minimalne zagłębienie 0,026 mm po konwersji float. Pole pierścieni 2363393,0352 m². Kontrola orientacji całej tafli, przekroje syntetyczne przez wklęsłość i wyspę, 32 próbki na stronę cięcia z dodatkowym podziałem po stronie wyspy PASS. Pole testu wyspy 48 m². Rzeczywista para sąsiadów UNVERIFIED.

Odtworzenie po zmianie w tym worktree
```powershell
pwsh -File artifacts/codex-ktl-q5-12-s25/offline.ps1
pwsh -File artifacts/codex-ktl-q5-12-s25/compile.ps1
```
before.log z sondy Q5-11. after.log z Probe.txt i check.csproj na F:\kamion-archiwum\ktl-podlasie\podlaskie-121-090.ktl tylko odczyt. Sonda wykonuje odczyt KTL, rasteryzację bez atlasu, Writer na tablicach zarządzanych, budowę geometrii i pętlę PTS1 bez natywnych macierzy i renderera. compile.log obejmuje pełne zmienione pliki i testy z DLL Unity i zastępnikami w Dependencies.txt, 0 błędów i ostrzeżeń. budgets.txt 77/77 przez wgpy.cmd. Bez Unity i build_world.

Q5-19 wykonuje EditMode i PlayMode, profilowanie playera oraz przed/po Win64 D3D11 High 1280×720 clear i overcast. Wzorzec artifacts/codex-ktl-odbior-unity-s25/retest/final, photos/cameras.txt i seams z KtlReview bez zmian pozycji, FOV i celu. Osobno ujęcia z poziomu brzegu. Sprawdzić szczeliny, migotanie kontaktu, jasną obwódkę, roślinność, ciągłość materiału oraz koszt +33750 trójkątów. Wszystkie wyniki wizualne i wydajność UNVERIFIED.
