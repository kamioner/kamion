# Q5-13 • pola • D107 offline

Odbiór otwarty. Baza bcf9719c7c bez KtlRoot. Po integracji Q5-05 (764a752299, blob KtlCover 205f1763b5) lider wykonuje z katalogu repo

    git apply --check artifacts/codex-ktl-q5-13-s25/fields.patch
    git apply artifacts/codex-ktl-q5-13-s25/fields.patch

Łatka zmienia Procedural/KtlCover.cs, dodaje EditMode/KtlFieldTests.cs i PlayMode/KtlFieldPlayTests.cs z meta. KtlRoot.Build → sekcja 3 → CoverMaterial → Rasterize → piksele tekstury NMT dla Terrain. Nie zmienia UV, NMT ani masek lasu i wody. Uzgodnić edycje KtlCover z innymi kartami. Q5-04 dotyczy publikacji, Q5-06 profili drogi, Q5-07 szwów wysokości. Nie dostarczają brakujących granic. Q5-14 może korzystać z pierścieni źródła, nie z różnic RGB.

## Porównanie z Q5-05

Kafel | piksele FIELD przed i po / 1048576 | ID | największe ID w pikselach | otwory FIELD | różne RGB FIELD przed → po
---|---:|---:|---:|---:|---:
109-078 | 977746 | 4 | 661634 | 7 | 2 → 84
082-085 | 951650 | 2 | 834903 | 4 | 2 → 22
087-063 | 886499 | 2 | 872435 | 11 | 2 → 38
080-080 | 872702 | 4 | 749738 | 6 | 3 → 64

W każdym kaflu 0 rekordów PARCEL. export_batch.cover_masks zapisuje obszar PTTR uprawa, bez granic wewnętrznych działek, kierunku prac i gatunku. Potrzebne dodatkowe granice z trwałym ID do dokładniejszego podziału, zwłaszcza 087-063. Nie dogenerowano granic. FieldFallback oznacza zastępcze uprawę, ściernisko lub łąkę oraz kierunek z ID i variant. Paleta, kontrast i skale WORKING_VALUE. Faza z globalnych współrzędnych co 2 m. Widoczne będą co najwyżej szerokie pasy prac, pojedyncze bruzdy poniżej rozdzielczości maski. Liczność RGB nie dowodzi jakości wizualnej.

## Dowody

    pwsh -NoProfile -File artifacts/codex-ktl-q5-13-s25/retest.ps1

retest.txt i masks.txt. Skrypt nakłada łatkę na świeżą kopię, korzysta z lokalnych bibliotek edytora i NUnit, .NET 10 oraz odczytu czterech KTL z F:. Roslyn bez ostrzeżeń i błędów. Partial.cs zastępuje otoczenie Unity, w tym Build, brak pliku koron. Faktycznie uruchomiono KtlReader i kod do bufora Color32 przed wysłaniem do GPU. Probe.cs sprawdza każdą komórkę przez całkowitoliczbowe przecięcia i parzystość, brak zmian poza FIELD oraz identyczność po przeładowaniu. Zero rozbieżności. Test syntetyczny wywołany w .NET sprawdza otwór z wodą na środkach tekseli i podział na dwa fragmenty. budgets.txt zawiera wynik czterech zestawów pytest, 77 PASS.

Q5-19 wykonuje oba testy w Unity, w tym odczyt GPU materiału NMT po dwóch budowach każdego kafla. Render i koszty playera UNVERIFIED. Bez Unity i build_world. Przed i po na tych samych photos/cameras.txt i seams z KtlReview, bez zmian celu, FOV i pozycji, Win64 D3D11 High 1280×720 clear i overcast, wzorzec codex-ktl-odbior-unity-s25/retest/final. Sprawdzić widoczność granic, powtórzenia, szachownicę i szwy, dodatkowe kadry osobno.
