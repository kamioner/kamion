# Test właściciela — G29 i G920 w Windows

Status sprzętu **UNVERIFIED**. Zacznij z wyłączoną siłą. Zamocuj bazę, podłącz pedały i lewarek do bazy. Przy włączaniu zasilania zostaw miejsce na samoczynny obrót wieńca.

W G HUB ustaw 900°, oddzielne pedały i wyłącz wymuszone centrowanie oraz nadpisywanie ustawień gry, jeżeli sterownik udostępnia te opcje. Sprawdź osie w joy.cpl. Uruchom DrivingLab i otwórz ustawienia sterowania na PC. Podczas otwierania panelu koło trzymaj prosto, stopy zdejmij z pedałów.

## Dziesięć prób

1. W sekcji **Kierownica USB** ustaw „Obrót urządzenia” zgodnie z G HUB. Gra nie odczytuje tej wartości automatycznie. „Opór końcowy” ustaw początkowo na 900°. Wróć do podglądu na górze panelu.
2. Obróć do obu końców, wyprostuj. Wciśnij i zwolnij kolejno każdy pedał. Kliknij **Zapisz zakresy i środek**. Sprawdź 50% na wprost i pełne wychylenia. Powtórz po ponownym uruchomieniu.
3. Gaz, hamulec i sprzęgło powinny osobno przechodzić od 0 do 100%. Jeśli obydwa pierwsze pedały poruszają jedną osią, sprawdź ustawienie „wspólna” i kierunek. Na jednej osi nie da się odtworzyć równoczesnego nacisku. Sprzęgło skrzyni AMT pozostaje automatyczne.
4. Rusz na prostym odcinku. Auto powinno jechać prosto. Przy drżeniu zwiększ „Luz na środku”. Porównaj pedały liniowe i progresywne przy połowie nacisku.
5. Sprawdź łopatki, kierunkowskazy na krzyżaku i retarder góra/dół. Na postoju sprawdź bramki 1–6, zakres i R po wciśnięciu lewarka. Zgłoś każdą zamianę funkcji.
6. Zmniejsz **Limit siły** do 10% (WORKING_VALUE na pierwszą próbę), następnie włącz „Siła na kole”. Przy lekkim skręcie w ruchu koło powinno wracać. Jeśli samo dokręca skręt albo oscyluje, zatrzymaj próbę i wyłącz siłę.
7. Porównaj powolne obracanie na postoju i po ruszeniu. Zmień „Wspomaganie”. Na szerokim łuku porównaj 30 i 80 km/h w symulatorze. Zgłoś wzrost siły, nasycenie i ewentualny zanik przy utracie przyczepności.
8. Przejedź po asfalcie, bruku i szutrze. Powoli najedź jednym kołem na niski krawężnik. Oczekiwany jest krótki impuls. Przy mniejszym „Oporze końcowym” sprawdź oba ograniczniki bez forsowania wieńca.
9. Przy niezerowej sile włącz pauzę, menu i przełącz okno. W każdym przypadku siła gry powinna zniknąć. Sprawdź powrót do jazdy i zakończenie gry.
10. Na postoju odłącz USB i podłącz ponownie. Sprawdź środek, pedały, brak niekontrolowanego momentu i wznowienie jazdy.

W zgłoszeniu podaj model, tryb przełącznika, wersję sterownika, numer buildu, punkt próby, prędkość, nawierzchnię oraz wartości zakresu, limitu siły, wspomagania, luzu i krzywej. Dopisz, w którą stronę ciągnie koło i przy jakim ruchu. Przy błędach mapowania dołącz widok osi bez danych użytkownika.

## Sterownik i pochodzenie parametrów

Bez G HUB wejście zależy od udostępnienia joysticka HID. G920 może pozostać w trybie startowym Xbox. Sama nazwa urządzenia nie uruchamia siły. Backend wymaga pojedynczego pasującego urządzenia DirectInput z FFB oraz wyłącznego dostępu w aktywnym oknie. Przy braku obsługi pozostaje wejście dostępne w systemie. SDK producenta nie dodano. Ewentualna alternatywa wymaga osobnego sprawdzenia licencji i zgody lidera.

Mapowania VID/PID, osi Z i przycisków H oparto na [zestawieniu urządzeń LibreCorsa](https://docs.librecorsa.org/porting/wheel-hardware/). Tryby PS4 i Xbox oraz układ raportu na konkretnym komputerze pozostają UNVERIFIED. Definicje interfejsu porównano z [dinput.h](https://github.com/wine-mirror/wine/blob/master/include/dinput.h). Nie kopiowano implementacji.

Źródła fizyki to ADR 0263, WheelGroup.AssembleForces, SurfaceTable i dane pojazdu. Przełożenie oraz granice skrętu pochodzą z modelu. Pełne 900° urządzenia odpowiada pełnemu zakresowi kabiny, domyślnie 1600°. Ślad pneumatyczny maleje wraz ze znoszeniem. Dodatkowe ramię mechaniczne jest przybliżeniem, nie pomiarem kąta wyprzedzenia sworznia.

Wszystkie dodatkowe współczynniki w ForceFeedbackSettings to WORKING_VALUE, zapisywane w JSON controls.wheel. Ramię 0,012 m daje niewielki dodatkowy moment proporcjonalny do siły bocznej. Wagi faktury 0,003 / 0,008 / 0,018 / 0,025 oznaczają rosnący udział obciążenia dla asfaltu, betonu, szutru i bruku. Okres przestrzenny 0,9 m ogranicza częstotliwość przy kroku 100 Hz. To synteza zależna od kontaktu. Kostka korzysta z typu przypisanego przez mapę. Ramię impulsu 0,02 m skaluje boczną składową zderzenia. Dobór wymaga testów sprzętowych. Limit narastania 20/s pochodzi z wcześniejszego modelu i może rozłożyć dużą zmianę na wiele kroków.
