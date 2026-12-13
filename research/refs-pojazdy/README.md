# Pojazdy • Białystok

[Manifest](manifest.csv) obejmuje 177 fotografii Wikimedia Commons. Każdy identyfikator prowadzi w galerii do strony pliku z oryginałem. W katalogu głównym worktree uruchom

~~~powershell
uv run --no-project python research/refs-pojazdy/commons.py --fetch
Start-Process Data/raw/refs/refs-pojazdy/index.html
~~~

Bez flagi skrypt sprawdza lokalne miniatury i odtwarza indeks offline. Pliki JPG, robocze wyniki wyszukiwania i indeks pozostają w Data/raw/refs/refs-pojazdy/. SHA-1 dotyczy oryginału w Commons. Różne kadry jednego pojazdu są przydatne do modelowania, więc liczba zdjęć nie określa liczby pojazdów.

| Zestaw | Zdjęcia | Od czego zacząć |
|---|---:|---|
| Ciągniki 4×2 | 54 | c2 i p1 z boku, b1 i v2 z przodu, o4 i x5 od tyłu |
| Kabina | 37 | d18, d20, tb32 dla układu, f0 i f2 dla zegarów, d22 i d25 dla przełączników |
| Naczepy | 49 | g7 i g8 dla kurtyny, r37 i r6 dla izolowanej skrzyni, s19 i s14 dla wywrotu |
| Białystok | 37 | j33 i j34 dla autobusu, l28 i z31 dla osobowych, tf6 i tf10 dla dostaw |

Dobór europejskich ciągników opiera się na 4×2 w tytule, opisie lub kategoriach pliku. To odniesienie konstrukcyjne dla Polski. Udziały we flocie PL są UNVERIFIED. Lokalność sprawdzano osobno dla grupy miejskiej. Kierownicę po prawej, kabiny pozaeuropejskie i obce układy lamp traktować wyłącznie jako przykłady materiałów i detali. Nie przenosić znaków, malowań, tablic ani charakterystycznych wzorów frontu. Zdjęcia służą do oglądania. Przy dalszym udostępnianiu zachować odpowiednią licencję i atrybucję z wiersza CSV.

## Zadania dla artystów

Punktem porównania są obejrzane PNG z [High overcast](../../artifacts/tunnel-0211/vqa-r2/High-overcast/) i dokumentacja. Kadry archiwalne nie potwierdzają stanu najnowszego buildu.

| Priorytet i kadr | Obserwacja i zadanie | Kryterium odbioru |
|---|---|---|
| P1 • truck-34 i truck-34r | Na tle bocznej szyby obudowa lustra zlewa się z ramą. Porównać b1, v2 i p6. Rozdzielić stopę, ramię i obudowę cieniem kontaktowym. Przy reflektorze oddzielić klosz od ciemnego wkładu. | W obu ujęciach widać mocowanie oraz głębokość wyłączonej lampy bez rozjaśniania całego frontu. |
| P1 • cab-dash | Prawy ekran jest jasnym prostokątem, a dolny panel ginie w cieniu. Zestawić d18, d20, f1 i d22. Zróżnicować satynę plastiku, ranty klawiszy i odbicie w szkle. | W pozycji kierowcy da się rozróżnić grupy przycisków i odczytać stan ekranu przy stałej ekspozycji. |
| P1 • trailer-34, B-083 | Na archiwalnym kadrze dół drzwi ciemnieje szerokim pasem. Porównać r6, tc13 i r0. [ADR 0182](../../docs/adr/0182-dusk-civil-twilight-end-rear-soiling.md) opisuje już poprawkę maski. Najpierw sprawdzić ją w URP. | Osad pod okuciami różni się między skrzydłami. Na progu widać film bez twardych plam, a klosze zachowują czytelność. |
| P1 • B-085 | [ADR 0297](../../docs/adr/0297-noc-ciezarowki-swiatla-tylne-kabina-cienie.md) wskazuje brak zasłaniania światła przez geometrię. Z o4, x5 i r6 odczytać relację komory do błotnika i belki. | Po zmroku zestawić pozycyjne i hamowanie w tej samej pozie. Sprawdzić przeciek czerwieni za wspornikiem oraz odrębność klosza i odbicia. Fotometria ze zdjęć dziennych pozostaje UNVERIFIED. |
| P2 • trailer-34 | Rytm fałd boku jest regularny. Z g7 i g8 wyprowadzić lokalne naprężenia przy zapięciach. Dla chłodni zachować sztywne panele i agregat r37, dla wywrotki odrębną klapę i oś obrotu s19. | Typ naczepy rozpoznawalny po sylwetce bez napisów i koloru. |
| P2 • ruch | [ADR 0041](../../docs/adr/0041-world-life-parked-cars-noise-cassettes.md) opisuje mały van w zestawie zaparkowanych aut. W tf6 i tf10 widać też wysokie nadwozia dostawcze. Wykonać wariant z wyższą skrzynią. Dla autobusu sprawdzić zwisy, pas szyb i podział przegubu z j34 i u0. | Na wspólnym kadrze ulicy porównać linię dachów z l36 i z15. Obecność tych wariantów w aktywnym ruchu wymaga weryfikacji. |
