# B-155 — aktywny przewóz po odjeździe
Gałąź codex-g2-aktywny-przewoz-s25. Baza 8aaec5444, poprawka 53914e4cc, testowany kod 0269e881a, dowody po 62677b5e0.
Zmiany w game/Assets/_Project obejmują UI/Navigation/FullMapView.cs i Tests/PlayMode/ActiveCargoMapTests.cs z .meta. Pozostałe pliki to dowody i STATUS w artifacts/s25-g2-aktywny-przewoz.
Mapa pokazuje aktywny cel także podczas wyszukiwania. Brak ID blokuje przełączanie do wyczyszczenia celu. Lista z aktywnym ID zachowuje dotychczasowe przełączanie.
PlayMode Win64 w edytorze 0/2 przed → 2/2 po. Bazę odtworzono po zielonym przebiegu, używając tego samego testu i bazowego FullMapView.cs.
Przed, cargo → [] ukrywało przycisk. cargo → [ordinary] → klik wysyłało ordinary (probe.ps1, before.txt). Dolny panel już pokazywał postęp.
Po, cargo → [] lub [ordinary] → klik → cargo → Wyczyść trasę → brak. Przy [ordinary] kolejny wybór wysyła ordinary. Przy [cargo,ordinary] przełączenie nadal wysyła ordinary (after.txt).
Oba przebiegi po poprawce pokazały 1,2 km i 2 min → 720 m i 1 min. Dane drogi i promień syntetyczne WORKING_VALUE, katalog bez zmian. Test sprawdza żądanie wyboru, nie start kolejnej trasy.
Obejrzano mapy 1920×1080 z tej samej kamery, przed w przed/{empty,ordinary}.png i po w {empty,ordinary}.png. Logi playmode.txt i XML tests/ w obu katalogach.
GIS 77/77 w 94,56 s (gis.log). Oba sloty zwolnione, brak zmian ustawień.
UNVERIFIED — VQA High clear/overcast i próba samodzielnego playera Win64. Brakuje Tractor4x2_TRAKT.prefab. Zrzuty dotyczą UI PlayMode.
Lider po sprawdzeniu PHONE_RUN i zajęciu heavy w pełnym projekcie powinien wykonać próbę mapy w playerze oraz VQA obu pogodowych wariantów. Powtórzenie regresji pod slotem:
pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter ActiveCargoMapTests
