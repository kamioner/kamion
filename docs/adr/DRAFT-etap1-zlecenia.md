# ADR (projekt) — oferty przewozu na drogach etapu 1

Status proponowany. Numer nada lider. Podstawa: plan d67-etap1, ADR 0302 i 0307.

Katalog `Gameplay/Resources/Nav/cargo_trips.authored.json` rozszerza format NavTrip o preset załadowanej naczepy, punkt odbioru w EPSG:2180, promień placu w metrach i odbiór terenowy. Używamy istniejącego wyboru celu na pełnej mapie. Kierowca przyjeżdża z podpiętą naczepą w odpowiednim presecie. To zlecenia przewozu bez rozliczeń ekonomicznych.

Wspólna bramka wymaga dostępności wszystkich 14 kafli etapu oraz całego korytarza oferty według polityki aktywnego streamera (ADR 0273). Kafel jest dostępny, gdy jest już gotowy do jazdy albo źródło streamera może wczytać jego scenę addytywną w wybranym wariancie zawartości. Załadowana scena bazowa spełnia bramkę bez własnej sceny `_Tile`. Po wyładowaniu jej regionu powrót wymaga sceny addytywnej. Po otwarciu mapy sprawdzamy oferty przyrostowo, po jednym odcinku na klatkę. Oferta trafia na listę po sprawdzeniu wszystkich odcinków. Przy wyborze ponownie sprawdzamy kwalifikację zestawu i dostępność kafli. Zachowany plan można przyjąć przy tej samej pozycji, orientacji i limitach.

GPS sprawdza każdy odcinek od punktu odbioru do placu rzeczywistą masą zestawu (zaokrąglenie w górę do jednostki grafu). Wysokość zestawu pozostaje wartością roboczą GPS z ADR 0307. Bezwzględny zakaz dotyczy także pierwszej i ostatniej krawędzi. Wyjątek `hgv=destination` dotyczy krawędzi przy placu docelowym. Na szwie obie skierowane krawędzie muszą kończyć i zaczynać się w tym samym miejscu. Planer sprawdza węzeł i końce polilinii z tolerancją 0,05 m (WORKING_VALUE) oraz zgodność kierunku. Węzły muszą leżeć w promieniu 2 m od autorskiego punktu szwu (WORKING_VALUE wspólne z generatorem grafu kafli).

Pełna mapa pokazuje nazwę aktywnego przewozu na podstawie bieżącego prowadzenia, również poza promieniem odbioru i podczas odświeżania ofert. „Zmień cel trasy” pokazuje kolejno dostępne cele, pomijając aktywny przewóz. „Zastąp trasę” zatwierdza wyświetlony cel przez istniejący mechanizm startu, a „Wyczyść trasę” jawnie kończy prowadzenie. Ponowne otwarcie mapy i zniknięcie proponowanego celu zamykają jego podgląd.

Podczas aktywnego przewozu ustawianie pinezki jest zablokowane. Aby wybrać punkt na mapie, kierowca najpierw używa „Wyczyść trasę”. Ta reguła dotyczy zarówno kliknięcia myszą, jak i dotknięcia mapy.

Zmiana limitów zestawu unieważnia trasę od bieżącego odcinka. GPS wyświetla nowe prowadzenie po sprawdzeniu wszystkich pozostałych odcinków. Jeśli nie ma dozwolonej trasy albo zestaw opuścił korytarz, pełna mapa pokazuje przyczynę przerwania, a zwykły cel zapisany w `nav.trip` pozostaje dostępny po restarcie.

Trzy definicje mają nieodebrane place i szwy. Przed ustawieniem surveyAccepted zmierzyć pickupX, pickupY, pickupRadiusM, goalX i goalY oraz wpisać joins w formacie NavTrip (from, to, side, x, y). Dla powrotu zmierzyć szwy po właściwej jezdni. W Tykocinie wymagany jest przejazdowy wyjazd lub zawrotka na południowym brzegu bez cofania na DW671. Odebrać graf z limitami way 96942026 w obu kierunkach (3,7 m i 12 t, masa WORKING_VALUE). Współrzędne południowego przyczółka nie wyznaczają placu.
