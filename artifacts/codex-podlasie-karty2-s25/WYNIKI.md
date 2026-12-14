# Podlasie — karty 21–80

[Indeks](zadania.md) · [Arkusze](arkusze.csv) · [Miejscowości](miejscowosci.csv) · [Etap 2b](etap-2b.csv) · [Testy](testy.log)

Kolejka wzrosła z 20 do 80 kart. Dodano 60 plików zadania/*/task.md, indeks, trzy CSV, log i raport. Uzupełniono STATUS.md. Bez powtórek z inwentarz.csv i pierwszej dwudziestki.

| Karty | Oś wejściowa | Zależność początkowa |
|---|---|---|
| 21–35 | S8 od Zambrowa do granicy | s8-zambrow-23 |
| 36 | S19 przy Jeronikach | dk8-s8-jeroniki oraz szew z s8-01 |
| 37–63 | S19 przez rejon Bielska | karta 20 |
| 64–76 | DK19 przez rejon Siemiatycz do granicy | karta 63, sprawdzić włączenie z S19 |
| 77–80 | DK8 w kierunku Augustowa | dk8-korycin-18 |

## Kontrola i ograniczenia

- Sprawdzono bbox i sąsiadów z plan.csv. Wszystkie 60 wejść przecina wybraną oś na wspólnej krawędzi 2048 m. Geometria OSM podlaskie-261108 (© OpenStreetMap contributors, ODbL) nie potwierdza przejezdności. Karty 34, 35 i 76 wymagają danych poza województwem.
- 186 wystąpień i 98 różnych SIMC. Importować jako tekst z zerami początkowymi. Nałożono osie na OT_ADMS_A i uwzględniono też obszary z budynkami poza osią. Długości sumują jezdnie. Punkty OSM przystanków i kultu wymagają kontroli na ortofoto wraz ze skrzyżowaniami i zabudową.
- Plan podawał 16 181 budynków (OSM i BDOT10k). Centroidy OT_BUBD_A z podlaskich powiatów dają 15 750 (−431, WORKING_VALUE). Zmieniono metodę i pokrycie. Części miejscowości mogą się nakładać. Źródło — GUGiK BDOT10k schemat2021/GPKG/20.
- Etap 2b obejmuje 107 ośrodków, w tym miasta powiatowe dla kontroli. Wybrano miasta i miejscowości odpowiadające nazwom gmin oraz m.in. Piątnicę Poduchowną, Krypno Kościelne i Rutki-Kossaki. Każdy punkt ADMS_P leży w kaflu z obszarem tego SIMC. Po odjęciu inwentarza i kart 01–80 pozostaje 956 unikalnych pól przecinających ADMS_A. Najpierw sprawdzić kafel punktu i zwartą zabudowę, granice obejmują też pola i lasy. TERC_BDOT zachowuje wersję źródła, zwłaszcza dla Grabówki sprawdzić aktualność.
- 231 przypisań do kart daje 116 godeł. Siatka 1:5000 (1/32° długości i 1/48° szerokości) przecięta z bbox EPSG:2180 bez bufora. Dla 175/175 istniejących manifestów z NMT wyliczony zestaw był podzbiorem wykazu. Dostępność roczników NMT i orto pozostaje UNVERIFIED. Sprawdzić WFS, bufor i SHA przed pobraniem.
- Cztery wymagane zestawy pytest przez wgpy.cmd — 77 zaliczonych w 112,51 s. Tylko dokumenty, bez Unity, build_world i wizualnego QA.

## Następny krok lidera

Przydzielić ADR i staging dla kart 21, 36, 37 i 77 po odbiorze zależności. Następna karta DK8 to podlaskie-097-121. Po tej partii w drogi.csv pozostaje 35 pól DK8, 63 DK63, 30 DK65, 8 S19 i 17 DK19 (osie współdzielą pola). Dokończyć DK8, następnie DK63 i DK65, wyjaśnić pusty wpis DK61 przed wyborem pól i połączyć północne S19/DK19 w kierunku Kuźnicy.
