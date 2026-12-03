# B-043 — Zachodni szczyt Kuronia 3

ADR 0242 wprowadził `cladding_cassette_grey` z poziomą fugą co 1,15 m i stykiem co 3,5 m (WORKING_VALUE). Recenzja s20-0185 §P2.3 wskazała pozostałą różnicę w zachodniej elewacji. Referencją jest ukośny kadr P11-001 autorstwa Rakoon (CC0, 23.06.2024), obejrzany z kopii 1280 × 720 w repozytorium i ujęty w LICENSES.md. [P11-001 na Wikimedia Commons](https://commons.wikimedia.org/wiki/File:20240623_142113_June_2024_in_Bia%C5%82ystok.jpg)

Na zachodnim odcinku obrysu o długości 12,63 m dwa krótkie pasma mają po cztery pola szyb. Przy południowym narożniku ciemny pion mieści dwie niższe szyby i trzy pola górne. Pozycje, szerokości, proporcje ram i wysokości odczytano z ukośnej fotografii i zapisano jako WORKING_VALUE. Dla tej bryły wyłączono automatyczne rury spustowe, których P11-001 nie pokazuje przy narożnikach ani na długiej ścianie.

Opcjonalny klucz `facades[].glazed_frontage` wybiera istniejący renderer `frontage` na jednej elewacji. `glazing` i `accents` mają format `frontage`, a ich kierunek pochodzi z reguły `facades`. LOD0 korzysta z ościeży i płaskich lic ram, LOD1 z ciemnych pól szyb rozdzielonych profilami. Wspólny układ otworów i materiały z istniejącego katalogu służą obu LOD. Zmiana obejmuje bryłę `override:kuronia3-office-block`. Kamera `kuronia3_west` służy do odbioru szczytu.

Izolowana bryła ma 1123 → 999 trójkątów w LOD0 i 163 → 157 w LOD1. Pokrycie i optyka szyb w URP wymagają kontroli w High clear i overcast po odtworzeniu `bialystok-dojlidy`. P11-001 jest też punktem odniesienia dla długiej ściany. Dok z wiatą, dokładny profil górnej wstęgi tej ściany i pomiar okien ze zdjęcia na wprost pozostają do osobnego sprawdzenia.
