# Pieczurki — wynik researchu

Gałąź research-bialystok-pieczurki-s25. [Pakiet](../../research/refs-bialystok-pieczurki/README.md) gotowy do przeglądu. Przed pracą pakietu nie było. Po pracy jest 36 unikatowych miniatur CC0 z 119 lokalizacji zdjęć w bbox, 9 porównań z ORTO, 491 wayów, 527 punktów, 13 relacji, 3 kandydatury i 9 kamer. Potwierdzonych przejazdów zestawem 0.

Najważniejsza rozbieżność jest na rondzie Ofiar Zbrodni Wołyńskiej. ORTO 2024 pokazuje przecinkę i prostą ulicę, OSM 2026 rondo. Dla generatora preferować OSM. Wyciąg miejski nie pokrywa tego obszaru w trzech sprawdzonych warstwach.

Zmienione pliki pod research/refs-bialystok-pieczurki to README.md, STATUS.md, manifest.csv, P01–P36.jpg, drogi.csv, punkty.csv, restrictions.json oraz all, gate, east, south, mid, small, A, B i C w JPG. Dowody w katalogu raportu obejmują [arkusz miniatur](photos.jpg) i [log pytest](testy.log). Polecenie w STATUS.md uzupełniono o --basetemp=artifacts/research-bialystok-pieczurki-s25/pytest-tmp i PYTHONDONTWRITEBYTECODE=1. Cztery wskazane pliki GIS po zmianach dały 77 passed w 77,07 s. Bez pomiaru bazowego.

Zakres wyłącznie badawczy. Bez ingestu, build_world, edycji regionu, generatorów, importu Unity i VQA High clear/overcast. ADR 0367 nie występuje jako plik w bazie. Nie potwierdzono aktualnych tarcz, azymutów zdjęć ani dopuszczalnych promieni skrętu. Lider powinien sprawdzić obwiednię zestawu przy bramie 4191376836 i potwierdzić dostęp przed aktywacją zlecenia B. Plac A ma odcinek prywatny.
