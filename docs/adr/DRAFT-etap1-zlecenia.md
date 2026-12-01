# ADR (projekt) — oferty przewozu na drogach etapu 1

Status proponowany. Numer nada lider. Podstawa: plan d67-etap1, ADR 0302 i 0307.

Katalog `Gameplay/Resources/Nav/cargo_trips.authored.json` rozszerza format NavTrip o preset załadowanej naczepy, punkt odbioru w EPSG:2180, promień placu w metrach i odbiór terenowy. Używamy istniejącego wyboru celu na pełnej mapie. Kierowca przyjeżdża z podpiętą naczepą w odpowiednim presecie. To zlecenia przewozu bez rozliczeń ekonomicznych.

Wspólna bramka wymaga scen streamingowych wszystkich 14 kafli etapu w bieżącym wariancie zawartości oraz scen całego korytarza oferty. Listę ofert przeliczamy przy otwarciu mapy, a wybór sprawdzamy ponownie. GPS sprawdza każdą nogę od punktu odbioru do placu docelowego rzeczywistą masą zestawu (zaokrąglenie w górę do jednostki grafu). Wysokość zestawu pozostaje wartością roboczą GPS z ADR 0307. Pierwsza i ostatnia krawędź podlegają tym samym limitom. Brak legalnego przeplanowania kończy prowadzenie.

Trzy definicje mają nieodebrane place i szwy. Przed ustawieniem surveyAccepted zmierzyć pickupX, pickupY, pickupRadiusM, goalX i goalY oraz wpisać joins w formacie NavTrip (from, to, side, x, y). Dla powrotu zmierzyć szwy po właściwej jezdni. W Tykocinie wymagany jest przejazdowy wyjazd lub zawrotka na południowym brzegu bez cofania na DW671. Odebrać graf z limitami way 96942026 w obu kierunkach (3,7 m i 12 t, masa WORKING_VALUE). Współrzędne południowego przyczółka nie wyznaczają placu.
