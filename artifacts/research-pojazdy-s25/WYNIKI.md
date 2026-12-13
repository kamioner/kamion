# research-pojazdy-s25

Na gałęzi research-pojazdy-s25 powstały research/refs-pojazdy/README.md, manifest.csv, commons.py i STATUS.md. Przed pracą brak manifestu zadania. Po selekcji 177 różnych SHA-1 i 177 sprawdzonych lokalnych miniatur w indeksie. Ciągniki 54/40, wnętrza 37/30, naczepy 49/30, Białystok 37/30. Źródłem jest Wikimedia Commons. Pełne rozdzielczości dostępne przez strony plików.

Dowody w tym katalogu obejmują game.png z czterech archiwalnych kamer tunnel-0211/vqa-r2/High-overcast oraz tests.txt z wynikiem 77/77 w 65,74 s dla budget_0221, typology_0238, world_v31 i hero_bridge. Plansze JPG są roboczym przeglądem kandydatów przed selekcją. Obowiązuje manifest, a nie zawartość katalogu roboczego.

Bez zmian modeli, Unity, generowania świata i nowej pary renderów przed/po High clear i overcast. Nie mierzono częstości pojazdów ani fotometrii. Część wnętrz i tyłów służy wyłącznie do detali. Zadania artystyczne i kryteria odbioru są w README.

Lider powinien otworzyć Data/raw/refs/refs-pojazdy/index.html w tym worktree i przy integracji porównać B-083 i B-085 w High clear, overcast oraz po zmroku. Na innej kopii repozytorium odtworzyć indeks przez uv run --no-project python research/refs-pojazdy/commons.py --fetch.
