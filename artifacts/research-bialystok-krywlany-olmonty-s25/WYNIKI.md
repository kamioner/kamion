# Wyniki research-bialystok-krywlany-olmonty-s25

Odbiór częściowy. [Pakiet](../../research/refs-bialystok-krywlany-olmonty/README.md) rekomenduje kontrolę N–E przez rondo i osobną kontrolę W–S. Zachodni odcinek Olmont w starszym ORTO jest w budowie. Zachować trzy relacje zakazu manewrów przy rondzie i STOP na podporządkowanej.

## Zmiany i pomiary

Przed pracą pakiet nie istniał. Po pracy README.md, STATUS.md, osm.json (189 obiektów), manifest.csv (38 różnych SHA-256), 36 JPG ORTO i 2 JPG Commons. Przybyło 9 propozycji kamer i 2 warunkowe lokalizacje dostaw. Aktywowanych zleceń 0. Zmian świata 0.

- W tym katalogu 0.jpg–3.jpg to przegląd A01–A36. detail0.jpg pokazuje północny skraj gospodarstwa, detail1.jpg wjazd od Olmont, detail2.jpg rondo, west0.jpg zachodni plac. Wszystkie oglądane. Cztery źródłowe SHA-256 ORTO zgodne z wave-offline-orto. Odczyt BUBD 688 obiektów. Rekordy i ograniczenia szczegółowo w README.
- tests.txt zawiera wynik 77 passed in 91.55s. Polecenie z katalogu worktree:

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q -p no:cacheprovider --basetemp=artifacts/research-bialystok-krywlany-olmonty-s25/pytest tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

## Luki i decyzja lidera

Tylko 2 zdjęcia uliczne z 2010. Do 30 niezależnych fotografii ulicznych brakuje 28. Kadry lotnicze to wycinki czterech arkuszy. Nie potwierdzono obecnych znaków, gatunków, parametrów bram, toru skrętu ani ciągłości terenu poza szwem. ADR 0376 nie znaleziono w śledzonych plikach. Bez ingerencji w region, generator i Unity. Nie wykonywano build_world, kontroli trasy ani VQA clear/overcast. Dowody tylko w zleconym worktree.

Lider powinien najpierw sprawdzić w grafie przejazd 538821232 → rondo → 538821236 i kierunek odwrotny. Przed aktywacją dostaw potrzebne są aktualne ujęcia obu wjazdów i analiza obwiedni ruchu pojazdu. Do tego czasu pozostawić zabudowania jako tło.
