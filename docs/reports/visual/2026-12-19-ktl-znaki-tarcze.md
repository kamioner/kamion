# KTL — tarcze znaków zamiast szarych płyt (2026-12-19, ocena 3)

**PASS.** Laboratorium KTL, nie scena gry URP. Lica są bez mnożenia światła i bez mipmap; to jest założenie tej bramki. Obejrzane ponownie, bez przejmowania werdyktu oceny 2: `overlay-A7-projection.png`, `tight-A7.png`, `tight-A7-overcast.png`, `tight-D1.png`, `tight-B33-face.png`, `after-clear-above.png`, `after-clear-polna.png`, `faces/A-7.png`. Do kamer bramki doszły `after-clear-fields.png`, `tight-above-D1.png`, `tight-B33-back.png`, `tight-B33-face-polna.png` oraz albedo `faces/D-1.png` i `faces/B-33_90.png`. Porównanie ze wzorem: `art-source/world/signs/A-7.png`, `D-1.png`, `B-33_90.png` oraz `docs/reports/visual/world-c/v34/signs_putry_entry.jpg`. W `art-source/**/refs/` nie ma osobnych zdjęć znaków. Brak zrzutu z telefonu. Kamery stałe: `dk65_polna`, `dk65_fields_nw`, `goniadzka_above`. Nie dokładam kadru. FAIL tylko wtedy, gdy na tych kamerach tarcza nie zgadza się z kodem albo zostaje szarym prostokątem.

## Pomiar A-7

Współrzędne świata (521,14, 499,52), `faceDot` +0,74 i dystans 80,8 m nie dają się odczytać z PNG. Z klatki i z overlay sprawdzone są rzuty ekranowe.

Na `after-clear-above.png` (1920×1080) tarcza A-7 ma 22 piksele żółci albo czerwieni, bbox x 701–706, y 398–405. Barwy są wyłącznie (250, 196, 0) i (196, 30, 36). Mapa zgadza się z podanym wycinkiem:

```
398 .......R
399 ......RR
400 .....YY
401 ...YYY
402 .RYYYR
403 .RYYR
404 ..RYR
405 ...RR
```

Skrajne piksele renderu: najwyższy i najbardziej prawy (706, 398) czerwony; najbardziej lewy (701, 402) czerwony; najniższe (704, 405) i (705, 405) czerwone. Najszerszy wiersz ma y = 402. Lewy skraj leży w połowie wysokości. Dół leży po prawej, pod prawym górnym narożnikiem.

Podane wierzchołki siatki `plate_A-7`: (706,6, 398,2), (700,7, 402,9), (705,1, 406,8). Kąt krawędzi od (706,6, 398,2) do (700,7, 402,9), liczony przy osi Y w dół, wynosi 141,46°. Wierzchołek (705,1, 406,8) jest najniższy z trzech.

`overlay-A7-projection.png` ma 384×416. Przy początku wycinka (692, 390) i skali 16 skrajne piksele cyjanu mapują się na (706,56, 398,13), (700,63, 402,75) i (705,06, 406,81). Zielone kółko ma środek (209, 268), czyli (705,06, 406,75) w klatce. To jest dolny wierzchołek siatki, nie lewy skraj renderu.

Liczby 22 z 29 nie odtworzyłem tym samym rasteryzatorem. Środki 22 pikseli leżą w trójkącie tych wierzchołków; 20 z nich jest żółtych albo czerwonych, a (702, 401) i (701, 403) są szarymi przerwami przy słupku. Test przecięcia kwadratu piksela z trójkątem daje 37 pikseli, z czego 22 są żółcią albo czerwienią tarczy. Pokrycie renderu z rzutem jest więc zmierzone, a podana para 22/29 zostaje niezweryfikowana co do mianownika.

`tight-A7.png` jest powiększeniem 10× tego samego rastra: 2200 pikseli tarczy, te same dwie barwy, bbox 130–189 × 120–199. `tight-A7-overcast.png` ma identyczne piksele lica; różni się tło. `faces/A-7.png` i wzór mają najszerszy wiersz u góry i jeden piksel na dole. `tight-A7-before.png` ma w miejscu tarczy jednolitą szarość (77, 79, 80).

Odczyt „trójkąt wierzchołkiem w lewo” bierze lewy skraj (701, 402) za wierzchołek, a prawie pionowy prawy bok za bazę. Pomiar temu przeczy. Wierzchołek siatki i najniższe piksele tarczy są na dole. Lewy skraj jest narożnikiem pochylonej bazy. Prawy bok biegnie od górnego narożnika bazy do dolnego wierzchołka i przy kamerze patrzącej w dół wychodzi prawie pionowo. Na wycinku widać żółte pole, czerwony rant i trzy narożniki: górny prawy, środkowy lewy, dolny. Poziomej bazy z wysokości kierowcy na tej kamerze nie ma, bo lico jest skośne, a kamera patrzy w dół. To jest ograniczenie stałego kadru. Kształt i barwa kodu są na wycinku widoczne.

## Odpowiedzi wprost

- **Czy tarcze są zgodne z kodem?** Tak, w zakresie tej bramki. A-7 na kamerze above jest żółtym polem z czerwonym rantem, a raster leży w rzucie odwróconego trójkąta z wierzchołkiem siatki na dole. D-1 jest żółtym rombem z białą obwódką na above i na polnej. B-33 jest kołem z czerwonym pierścieniem i białym polem; tył na `tight-B33-back.png` jest szarym kołem z obejmami. Na polnej A-7 ma 6 pikseli żółci i czerwieni (1090–1091, 506–509): góra szersza, dół czerwony. Kształtu trójkąta przy tej skali nie da się rozstrzygnąć osobno; barwa kodu jest. Na fields jedyny znak w kadrze jest tyłem albo krawędzią: słupek 3 px i czerwony odcinek 1×3 px, (143, 22, 18), ok. (1056, 549). Dystansu 340 m nie zmierzyłem z PNG; lica na tym kadrze nie ma.
- **Czy tarcze są szarymi prostokątami?** Nie. Po poprawce lica niosą barwę znaku. Szarość (77, 79, 80) została na `tight-A7-before.png`. Na `after-clear-above.png` ta barwa występuje w 43 pikselach wzdłuż cienkiego słupka, nie jako płyta tarczy. Na polnej i na fields w klatce clear tej barwy nie ma. Tył B-33 ma być szary.
- **Czy A-7 jest odwróconym trójkątem?** Tak, w rzucie tej kamery. Wierzchołek siatki jest najniższym z trzech punktów, a najniższe piksele tarczy leżą pod nim. Baza na ekranie ma kąt 141,5°, bo kamera patrzy w dół, a lico jest skośne. Na polnej zostaje kilka pikseli; orientacji nie żądam z nowego kadru.

## Ograniczenia, które nie otwierają bramki

- Skośna perspektywa stałej kamery above: baza A-7 nie jest pozioma na ekranie. Na wycinku `tight-A7.png` widać jednak trzy narożniki, żółte pole i czerwony rant.
- Cyfry B-33 są nieczytelne. Na `tight-B33-face.png` pierścień (196, 30, 36), pole (245, 245, 242) i ciemne znaki (24, 24, 24) są, a „90” nie składa się w cyfry. Na above ok. (324, 251) zostają pierścień, biel i trzy ciemne piksele. Na polnej ok. (984, 510) tarcza ma ok. 3×3 px: czerwień i biel, bez cyfr.
- D-1 na polnej ok. (1044, 512) jest rombem z białą obwódką; dolny wierzchołek od y = 513 jest już samą żółcią. Na above romb jest ścięty perspektywą, obwódka zostaje na części boków.
- Druga plama A-7 na above ok. (1139, 567) ma kilka pikseli żółci i czerwieni. Kształtu nie rozstrzyga; barwa kodu jest.
- Fields nie pokazuje lica. Tego kadru nie używam do oceny kształtu tarczy.
- Laboratorium nie jest kadrem URP. Brak zrzutu z telefonu. Lica są płaską naklejką, bez ziarna folii i bez złożonego rantu ze zdjęcia z Ronda Putry.

## Problemy

| Priorytet | Gdzie | Problem | Poprawka |
|---|---|---|---|
| P1 | A-7, słupek pod tarczą na `tight-A7.png` i na `after-clear-above.png` ok. x 704–706, y 406–418 | Słupek jest przerywany: odcinek, dziura, odcinek. Tarcza wygląda na oderwaną od ziemi. | Ciągły słupek od obejmy w dół, bez dziur w rasteryzacji. |
| P2 | `tight-A7.png`, środek kadru; above ok. (703, 401) | Baza A-7 stoi na ekranie pod kątem ok. 141°. Przy tej stałej kamerze to skutek patrzenia w dół i skośnego lica. | Nie zmieniać kamery dla tej bramki. Przy późniejszym kadrze z wysokości kierowcy baza ma być pozioma, a wierzchołek nad słupkiem. |
| P2 | `tight-B33-face.png`; above ok. (324, 251); polna ok. (984, 510) | Pierścień i białe pole są. „90” nie da się odczytać. | Przy tej skali zapisane jako ograniczenie. Przy późniejszym zbliżeniu cyfry mają być czarne i czytelne. |
| P2 | D-1 na polnej ok. (1044, 512); D-1 na above | Dolny wierzchołek gubi biały rant. Romb i żółć zostają. | Obwódka ma dojść do dolnego wierzchołka, gdy tarcza urośnie ponad kilka pikseli. |
| P2 | lica A-7, D-1, B-33 | Płaska naklejka, bez ziarna folii, bez czytelnego rantu blachy, bez zużycia ze zdjęcia referencyjnego. | Poza progiem tej bramki. Przy zbliżeniu folia i rant mają odróżniać tarczę od naklejki. |
| P2 | `after-clear-fields.png` ok. (1056, 549) | Znak to słupek i czerwony odcinek 1×3 px. Lica nie widać. | Zgodne z kamerą fields, na której znak jest tyłem. Nie oceniać kształtu lica na tym kadrze. |

## Co odróżnia render od wzoru

Wzór A-7, albedo i zdjęcie z Ronda Putry: żółty trójkąt, pozioma baza u góry, czerwony rant, wierzchołek w dół, złożony rant i zużyta folia. Render above: ta sama żółć i ta sama czerwień, wierzchołek na dole, ale baza pochylona perspektywą stałej kamery, rant szeroki na jeden piksel, bez zużycia. Wzór D-1: żółty romb z białą obwódką. Render polnej: ten sam romb i ta sama obwódka, dolny czubek bez bieli. Wzór B-33: czerwony pierścień, białe pole, czarne „90”. Render z bliska above: pierścień i pole są, cyfry nie. Tył jest szary i to zgadza się z kodem.

## Oceny

| Kategoria | Ocena | Uzasadnienie |
|---|---:|---|
| Skala i proporcje | 6/10 | D-1 trzyma romb, B-33 koło, A-7 trójkąt z wierzchołkiem na dole w rzucie above. Przy kilku pikselach proporcja kodu znika. |
| Światło i ekspozycja | 8/10 | Lica niosą albedo bez przyciemnienia. Clear i overcast dają to samo lico A-7. To nie jest ocena światła URP. |
| Materiały | 4/10 | Barwa folii jest właściwa. Powierzchnia jest płaską naklejką. Tył i słupek są szare. |
| Zużycie i osadzenie | 3/10 | Brak zabrudzeń. Słupek A-7 jest w kawałkach. Świat laboratorium poza tą bramką. |
| Powtarzalność | 6/10 | Mało znaków w kadrze; nie widać klonowania tarcz. |
| Polskie realia | 6/10 | D-1 czyta się jako droga z pierwszeństwem. B-33 jako zakaz z pierścieniem. A-7 na wycinku above ma żółte pole, czerwony rant i wierzchołek na dole. Cyfr i poziomej bazy z tej kamery nie ma. |
| Czytelność | 5/10 | D-1 da się poznać na polnej i na above. B-33 daje pierścień, nie cyfry. A-7 na above daje kształt i barwę kodu na wycinku; na polnej zostaje kilka pikseli. Fields lica nie pokazuje. |
| Artefakty | 4/10 | Silna pikseloza przy tej skali i przerwany słupek. Szwów i z-fightingu na tarczach nie widać. |

Werdykt: **PASS**. Na kamerach bramki tarcze nie są szarymi prostokątami. A-7, D-1 i B-33 niosą kształt i barwę kodu tam, gdzie wycinek ma dość pikseli. Skośna baza A-7 i nieczytelne cyfry zostają ograniczeniem stałych kamer.
