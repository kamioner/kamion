# KAMION — druga runda oceny interfejsu

**Werdykt: menu przestało wyglądać jak narzędzie testowe. Podczas jazdy interfejs nadal wymaga od gracza zbyt dużo czytania.** Największa różnica względem ETS2 leży w hierarchii informacji. W dobrym symulatorze wystarczy zerknąć na instrumenty. W Kamionie trzeba jeszcze ustalić, na który instrument spojrzeć.

Moja ocena na podstawie kadrów:

| Obszar | Ocena | Czy w sekundę wiem, co zrobić? |
|---|---:|---|
| Menu główne | 8/10 | Tak |
| Przyjęcie kursu | 6/10 | Tak, ale słabo pamiętam szczegóły |
| Jazda | 6/10 | Zwykle |
| Cofanie | 4/10 | Nie |
| Ponowienie próby | 6/10 | Po przeczytaniu |
| Wypłata | 5/10 | Nie wiem, ile faktycznie zarobiłem |

Oceniam statyczne obrazy. Wielkość tekstu względem ekranu, kompozycję i konkurencję komunikatów widać. Czas reakcji, zachowanie podczas ruchu i skuteczność podpowiedzi pozostają hipotezami do sprawdzenia.

## 1. Pięć rzeczy poniżej poziomu najlepszych

### 1. Cofanie wymaga patrzenia w cztery strony naraz

**Dowód — obrazy 2 i 3.** Dwa duże lusterka, niewielka kamera u góry, pod nią odległość, odchylenie i kąt. Osobno komunikat na szybie, minimapa na dole oraz informacje o kursie. Kamera pokazuje szczególnie istotny fragment nawierzchni w jednym z najmniejszych obszarów ekranu.

**Moja diagnoza:** gracz początkujący prawdopodobnie będzie przeskakiwał wzrokiem między liczbami a obrazem, zamiast obserwować ruch naczepy. Doświadczony kierowca zapewne zignoruje znaczną część pomocy.

**Recepta — 2–3 dni.** Osobny układ HUD na czas manewru.

- Powiększyć obraz kamery z około 22% do 30–34% szerokości ekranu.
- Schować zegary kursu i minimapę po rozpoczęciu cofania.
- Pod kamerą pozostawić jeden dominujący komunikat zależny od sytuacji, np. „Tył naczepy za daleko w lewo”.
- Dokładny kąt i odchylenie przenieść do opcjonalnego widoku instruktorskiego.
- Zachować pełną użyteczność lusterek.

Wzorzec jakościowy to dobre samochodowe systemy wspomagania parkowania. Geometrię powinno się przede wszystkim widzieć.

### 2. GPS pokazuje manewr, ale słabo komunikuje jego pilność

**Dowód — obraz 2, kadry z 1,2 km i 280 m.** Niemal identyczny żółty prostokąt, zbliżony rozmiar symbolu, podobna hierarchia dystansu i nazwy ulicy. Przy 280 m pojawiają się drobne oznaczenia pasów, trudne do rozpoznania na pierwszy rzut oka.

**Moja diagnoza:** po kilku minutach jazdy gracz może przyzwyczaić się do stale obecnego żółtego pola. Nadchodzące rondo nie wywołuje dostatecznie wyraźnej zmiany wizualnej.

**Recepta — 1–2 dni.** Wprowadzić trzy stany nawigacji.

| Stan | Przykładowy dystans | Wygląd |
|---|---:|---|
| Zapowiedź | 1,2 km | Ciemne tło, jasny symbol i dystans |
| Przygotowanie | 280 m | Żółte tło, duży symbol, czytelne pasy |
| Wykonanie | 60 m | Dominujący kierunek i numer zjazdu |

Progi dostosować do prędkości i rodzaju skrzyżowania. Zacząć od jednego ronda na pierwszym kursie.

W ETS2 Route Advisor daje kierowcy stałe miejsce do szukania informacji. Kamion ma już takie miejsce. Brakuje mu wyraźnego rozróżnienia, **kiedy trzeba zacząć działać**.

### 3. Najważniejszy instrument w kabinie przegrywa z dekoracją

**Dowód — obraz 2, kadry z prędkościami 23, 28, 50 i 51 km/h.** Cyfrowa prędkość znajduje się głęboko w ciemnej desce, pomiędzy kierownicą a pozostałymi instrumentami. Obowiązujące ograniczenie jest daleko po lewej, w rogu minimapy. Na obrazie 3 kamera zewnętrzna ma znacznie czytelniejszy prędkościomierz.

**Moja diagnoza:** sprawdzenie, czy jadę prawidłowo, wymaga dwóch osobnych spojrzeń. Przy mniejszym monitorze problem będzie prawdopodobnie większy.

**Recepta — 1–2 dni.**

- Powiększyć cyfry prędkości w zestawie wskaźników o około 35%.
- Podnieść kontrast cyfr i jednostki.
- Umieścić obok prędkości miniaturowy znak ograniczenia.
- Przy przekroczeniu limitu zmienić wygląd znaku, bez migania i dodatkowych komunikatów.

Nie dokładałbym kolejnego wielkiego prędkościomierza na szybie. Kabina powinna być funkcjonalnym interfejsem sama w sobie.

### 4. Pierwsze zlecenie gubi swoją tożsamość między menu a kartą

**Dowód — obrazy 1 i 2.** Menu obiecuje „Opakowania zwrotne”. Jedna karta pokazuje „Opakowania zwrotne” za 246 zł, druga „Przejmij zestaw” za 120 zł. Na krótszej karcie właściwa nazwa ładunku znika z nagłówka, pozostaje informacja „24 t ładunku”.

Nie zakładam, że obie karty występują kolejno w tej samej sesji. Problem jest widoczny już przy zestawieniu menu z krótszym wariantem proponowanym przez reżysera.

**Moja diagnoza:** „Przejmij zestaw” opisuje czynność, ale nie pozwala zapamiętać, co właściwie przewożę. Ginie też fabularny powód przejęcia ciężarówki.

**Recepta — 1 dzień.** Zastąpić tabelę pierwszego kursu krótkim zleceniem.

> **Opakowania zwrotne · 24 t**　　　　　　　　 **120 zł**
>
> Zmiennik skończył czas pracy. Przejmij zestaw i dowieź ładunek do magazynu przy węźle Wiadukt.
>
> Niewodnica Korycka → Białystok  
> 5,7 km · około 16 min
>
> **Jadę**

Wartości z obrazu są tutaj przykładem układu. Zachować mapę nad zleceniem. Usunąć numerację wierszy 01–04 z tej karty.

Gracz powinien móc opowiedzieć komuś swój pierwszy kurs jednym zdaniem.

### 5. Wypłata eksponuje kwotę, której gracz nie dostał do dyspozycji

**Dowód — obraz 3, ekran zakończenia.** Największy napis to **+120,00 zł**. Zysk 85,55 zł jest znacznie mniejszy. Koszt paliwa −34,45 zł znajduje się kilka sekcji niżej. Pomiędzy nimi ekran sprzedaje już kolejny kurs za 251 zł.

**Moja diagnoza:** po sekundzie odpowiem, że zarobiłem 120 zł. Po sprawdzeniu salda mogę uznać, że gra zabrała mi pieniądze bez wyjaśnienia. To szczególnie niebezpieczne przy budowaniu kariery ekonomicznej.

**Recepta — 1–2 dni.** Przestawić hierarchię rozliczenia.

> Kurs zakończony  
> **+85,55 zł zysku**
>
> Zapłata 120,00 zł　−　Paliwo 34,45 zł  
> Saldo firmy 85,55 zł　✓ Zapisano
>
> Dostarczono 24 t · Naczepę ustawił placowy
>
> ─────────────────────────
>
> **Następny kurs · Palety**  
> Zakład przy DW678 · 251 zł za kurs
>
> **Biorę**　　Wystarczy na dziś

Pozostałe statystyki pod „Szczegóły kursu”.

Tutaj świadomie kwestionuję wizję reżysera. Jeżeli gracz ma pamiętać jedną kwotę, powinien pamiętać przyrost majątku firmy.

## 2. Trzy nieoczywiste pomysły

### A. Lusterko, które uczy patrzeć

Podczas pierwszego ciasnego zakrętu delikatnie rozjaśnia się na moment wewnętrzna krawędź właściwego lusterka. Bez strzałki, dźwięku i kolejnego zdania na szybie.

Celem jest wyrobienie prawdziwego odruchu kierowcy ciężarówki.

**Najmniejsza wersja:** jeden ręcznie oznaczony zakręt, jedno lusterko, półsekundowe rozjaśnienie. Tylko podczas pierwszego kursu.

**Test:** po przejeździe przynajmniej 4 z 5 początkujących potrafią powiedzieć, co robiła naczepa na łuku.

### B. Pokaż przyszłość ostatniego metra naczepy

Kamera cofania może pokazywać krótką, półprzezroczystą prognozę położenia tylnej krawędzi naczepy po przejechaniu kolejnych dwóch metrów przy obecnym ustawieniu kierownicy.

Gracz zobaczy konsekwencję skrętu, zanim zdąży pogłębić błąd.

**Najmniejsza wersja:** jedna poprzeczna linia przewidywanego położenia, wyłącznie na postoju i przy bardzo wolnym cofaniu. Bez pełnej symulacji całego parkowania. Najpierw sprawdzić zgodność prognozy z fizyką zestawu.

**Test:** porównać liczbę korekt i ponowień pierwszego manewru z pomocą oraz bez niej.

### C. Naucz Białegostoku przez rozpoznawanie miejsc

Przed pierwszym wyjazdem pokazać na karcie kursu mały, prawdziwy kadr docelowej bramy widzianej z drogi. Ten sam kadr można przywołać podczas postoju.

To wykorzystuje przewagę Kamiona nad dużymi symulatorami — możliwość nauczenia się konkretnego, rzeczywistego miejsca.

**Najmniejsza wersja:** jeden zrzut z kamery kierowcy, podpis „Tak wygląda wjazd do magazynu”, tylko dla pierwszego magazynu.

**Test:** po pierwszym przejeździe sprawdzić, czy gracz rozpoznaje właściwy wjazd na zdjęciu pozbawionym HUD.

## 3. Jedna rzecz do wycięcia

**Stały panel w prawym dolnym rogu podczas jazdy.**

Na obrazie 2 przez kolejne kilometry oglądam nazwę magazynu, zegar, przyjazd i czas jazdy. Panel zajmuje zauważalną część kabiny, a żadna z tych informacji nie jest konieczna do pokonania najbliższych stu metrów.

Zostawić mały zegar w kabinie. Pełne dane kursu udostępnić pod jednym klawiszem lub przyciskiem pada. Pokazywać je automatycznie po przyjęciu zlecenia i na żądanie.

Najpierw zrobiłbym próbę z całkowicie wyłączonym panelem. Koszt eksperymentu jest minimalny.

## 4. Co zrobić jako pierwsze

**Pierwszy sprint poświęcić wyłącznie cofaniu.**

To moment, w którym Kamion sprawdza jednocześnie umiejętności kierowcy, zrozumienie fizyki zestawu i zdolność odczytania interfejsu. Według wizji reżysera gracz będzie wtedy miał za sobą około dziewięciu minut inwestycji. To najgorszy moment na utratę orientacji.

| Dzień | Praca |
|---|---|
| 1 | Osobny HUD cofania, ukrycie zbędnych elementów, większa kamera |
| 2 | Jeden komunikat sytuacyjny, uproszczenie wskazań, czytelność w 1280 × 720 |
| 3 | Test na pięciu osobach, poprawki na podstawie nagrań |

### Kryteria odbioru

Wartości poniżej proponuję jako cele testowe, nie wyniki obecnej wersji.

- **5/5** po sekundowym pokazaniu kadru rozumie, jaki jest aktualny cel manewru.
- **4/5** po pokazaniu błędnego ustawienia potrafi wskazać, po której stronie naczepa wychodzi poza pole.
- **4/5** znajduje możliwość ponowienia bez pomocy prowadzącego.
- **Minimum 3/5** samodzielnie kończy parkowanie w ciągu 3,5 minuty.
- **5/5** dociera do wypłaty, również z pomocą placowego.

Testować na osobach, które nie znają projektu. Przynajmniej dwie powinny nigdy wcześniej nie cofać naczepą w symulatorze.

---

**Ostateczna rekomendacja:** zamrozić na razie prace nad wyglądem menu. Po poprzedniej rundzie problem pierwszego wrażenia jest w dużej mierze rozwiązany. Teraz największy zwrot przyniesie ograniczenie liczby informacji, które kierowca musi równocześnie interpretować.

Kamion powinien wymagać skupienia na prowadzeniu ciężarówki. Dzisiaj za dużą część tego skupienia zabiera sam interfejs.