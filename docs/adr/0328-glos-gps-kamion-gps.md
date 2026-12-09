# ADR 0328 — Głos nawigacji GPS „Kamion GPS” (ElevenLabs Voice Design + TTS) i odtwarzacz w kabinie

Status: propozycja (gałąź `gps-voice-s24`, nie scalone). Zgoda właściciela: 2026-11-23 (czat z liderem) — jeden głos z
Voice Design + paczka komunikatów z `docs/owner/ELEVENLABS-GPS-VOICE.md`, nic poza tym.

## Kontekst

`NavVoice` / `NavVoiceDriver` / `NavVoiceAnnouncer` (ADR 0150, 0168, navlog s24) wybierają zdania pakietu GPS_Bxx #i
i wołają hak `NavVoiceAnnouncer.Spoken`, ale gra nie miała ani nagrań, ani odtwarzacza.

## Decyzja

1. **Głos:** Voice Design (`eleven_multilingual_ttv_v2`, seed 2411) z opisu prompt packa (spokojna, wyraźna polska
   lektorka ok. 35 lat, sucho, bez pogłosu). Z 3 podglądów wybrany obiektywnie (`tools/audio/gps/voice_qa.py`): #3 —
   pełne pasmo, cyfrowa cisza między zdaniami, F0 ok. 208 Hz; odrzucone: #2 (pasmo obcięte do 4,5 kHz + szum),
   #1 (pasmo 8,5 kHz). Zapisany jako „Kamion GPS”. Ocena brzmienia należy do właściciela (próbki w
   `artifacts/gps-voice-s24/demo/`).
2. **Zakres paczki = to, co kod zleca:** 96 zdań (B01–B05 ×8, B06 ×10, B07 ×7, B08 ×7, B09 ×5, B10 #5 i #11, B12 ×12,
   B13 ×11, B14 ×2; `tools/audio/gps/pack.py`). Nieużywane zdania prompt packa (B01 #9, reszta B10, B11) nie są
   generowane, dopóki kod ich nie zleca. Jedna wersja zamiast dwóch (oszczędność kredytów).
3. **Generacja:** TTS Multilingual v2, partie zdań rozdzielone `<break time="1.5s" />`, cięcie po ciszy z kontrolą liczby
   zdań. Kontrola tempa mowy (sylaby/s, `MAX_SYL_PER_S = 8`, `WORKING_VALUE`) wykryła partię B12 z połkniętymi słowami
   (9–11 sylab/s): B12 #2–#9 wygenerowane ponownie pojedynczo, #1 z próbki testowej. Konektor nie udostępnia ustawień
   stability/similarity — użyte domyślne ustawienia głosu (inaczej niż tabela §2 prompt packa). Format źródła: MP3 128 kb/s
   44,1 kHz (WAV niedostępny przez konektor).
4. **Obróbka:** −16 LUFS na klip (docs/08, `WORKING_VALUE`; rozrzut zmierzony 0,86 LU), limiter look-ahead do −1 dBFS,
   margines 40 ms i zanik 5 ms (brak kliknięć: próbki brzegowe = 0). Klipy: `game/Assets/_Project/Audio/Voice/Gps/`
   (LFS), manifest `Audio/Voice/gps_manifest.json` (tekst, plik, sha256, id generacji, głos, model, LUFS).
5. **Import (zasada 7):** `Game.Editor.Audio.GpsVoiceImporter` buduje `NavVoiceBank`
   (`Audio/Generated/Resources/GpsVoice/`, poza gitem) z manifestu; wołany z `VehicleAudioImporter.ImportIfNeeded`
   (czyli przed każdym buildem). Ustawienia importu: mono, Decompress On Load, Android Vorbis 0,6, Windows PCM (ADR 0286);
   osobny postprocesor (`GpsVoicePostprocessor`) — klipy nie leżą pod `ElevenLabs/Clips`, żeby nie dziedziczyć reguł pętli
   silnika.
6. **Odtwarzanie:** `NavVoicePlayer` (Game.Core.Navigation — `Game.Audio` nie widzi `Game.Core`, a zmiana asmdef należy do
   lidera): jedno AudioSource 2D (głośnik radia w kabinie), priorytet 16, głośność `Volume × AudioMixLevels.Ui` (brak
   miksera w projekcie, ADR 0270). Kolejka `NavVoiceClipQueue`: klipy komunikatu po kolei z przerwą 80 ms, komunikaty
   nigdy się nie nakładają (≥ 0,6 s przerwy); komunikat, który jeszcze nie zaczął mówić, jest zastępowany nowszym, a ten,
   który mówi, kończy się. Zero alokacji na klatkę. Podpięcie: `NavigationInstaller` → `NavVoicePlayer.Install(host, nav.Voice)`.

## Konsekwencje

- Gra mówi po polsku na trasie; brak banku = cisza + jedno ostrzeżenie.
- `Duck01` (0..1) jest wystawione, ale ściszanie silnika i wyłącznik w ustawieniach nie są jeszcze podpięte (osobne zadanie:
  TruckAudioController + panel ustawień).
- Zauważone w kodzie nawigacji (nie zmieniane): dla `Maneuver.Arrive` `PlanBand` mówi „Jesteś u celu” już w paśmie dalekim
  (np. 500 m przed celem), a po manewrze rondowym słychać „Na rondzie zjedź …” + „na rondzie Putry” (dwa razy „na
  rondzie”). Do decyzji nawigacji.
- Warunki szczegółowe Voice Design/TTS: `UNVERIFIED` (docs/LICENSES.md, `audio-elevenlabs-tts-gps-voice`).

## Audyt kanałów źródłowych (B-593)

Audyt materiału źródłowego `voice_qa.py` podaje `peak_dbfs` i `clip_samples` dla miksu mono 44,1 kHz.
Tablica `source_channels` zawiera te same pola dla kanałów w kolejności dekodowania FFmpeg,
przed miksem i resamplingiem. Licznik w obu torach uwzględnia próbki o amplitudzie bezwzględnej
≥0,999 pełnej skali. Szczyt wyraża maksimum próbek w dBFS, a dla cichego kanału źródłowego ma wartość `null`.

## Korekta true peak (s25)

Audyt `clip_audit.py` wykrywa powtórzone pola sprawdzanej polityki importu GPS (B-777).
Sprawdza jawny `Android` lub dziedziczone `defaultSettings` oraz `Standalone`.
Także przy identycznych wartościach podaje ścieżkę .meta, sekcję, pole i wszystkie wartości
w kolejności zapisu. Diagnostyka trafia na stderr oraz do `import_check` i `import_meta_error` w CSV.
`--strict` zwraca kod 1 po zapisaniu pomiarów możliwych do odczytania klipów.

Po wygenerowaniu lub odtworzeniu klipów wykonaj `tools/audio/clip_audit.py --output <CSV>`, przekaż CSV do
`tools/audio/limit_clip_peaks.py <CSV>` i powtórz audyt. Dla jednorazowych WAV PCM16 próg wynosi −1 dBTP.
Użyj pełnego CSV. Korektor sprawdza SHA-256 kwalifikujących się plików i stosuje maksimum z pomiaru 4×
(z uwzględnieniem szczytu próbek) i 16× zarówno przy wyborze klipów, jak i przy weryfikacji PCM po korekcie (B-582).
Kolumna `true_peak_dbtp` w audycie nadal opisuje pomiar 4×.
Narzędzie używa stałego wzmocnienia lub limitera z wyprzedzeniem 3 ms oraz powrotem 30 ms.
Celem dla GPS pozostaje −16 LUFS ±0,5 LU. Korekta zachowuje liczbę próbek i aktualizuje SHA-256,
LUFS oraz szczyty zmienionych klipów w manifeście. Pola `gain_db` i `limiter_gr_db` opisują pierwotny etap
`process_pack.py`.

Każdy WAV powyżej progu może wystąpić tylko raz na liście celów audytu (B-332). Korektor porównuje
rozwiązane ścieżki. Duplikat kończy przebieg kodem 2 przed obróbką i zapisem WAV lub manifestu.

Od B-764 korektor używa blokady `.gps-pack-publishing` od odczytu banku do zakończenia zapisu.
Przygotowuje wszystkie wyniki i kopie wejść w katalogu `.clip-peaks-*` pod katalogiem audio,
po czym podmienia WAV i na końcu manifest. Błąd przygotowania lub podmiany zwraca kod 1
z nazwą pliku. Po błędzie podmiany korektor przywraca wcześniej podmienione WAV, dzięki czemu
można ponowić próbę z tym samym CSV. Jeśli system odmówi również przywrócenia, korektor zgłasza
ścieżki wadliwych plików i zachowanych kopii do ręcznego odzyskania. Import uruchamiaj po zakończeniu korektora.

## Publikacja banku (B-302)

`process_pack.py` przygotowuje WAV w tymczasowym katalogu obok manifestu. Pełny przebieg oraz
`--only` publikują wynik dopiero po przejściu wszystkich kontroli wybranych partii. Błąd liczby segmentów,
tempa lub redukcji limitera zwraca kod 1 i zachowuje opublikowane WAV, manifest oraz dema.
`--only` scala aktualizację z bieżącym manifestem pod blokadą publikacji. Klipy zachowują stałe ścieżki
dla importera, manifest jest podmieniany jako ostatni, a błąd podmiany przywraca wcześniej podmienione
pliki z kopii. Dema powstają po publikacji banku.

Od B-612 przebieg `--only` sprawdza pod tą samą blokadą plik i SHA-256 każdego zachowanego wpisu
manifestu. Brak pliku, błąd odczytu lub rozbieżność SHA daje kod 1 i diagnostykę z kluczem oraz
ścieżką klipu. Manifest, WAV i dema zachowują stan sprzed tego wywołania. Aby odtworzyć wadliwy
klip, dołącz jego partię do listy `--only`.

Od B-671 `--only` sprawdza pod blokadą komplet kluczy w scalonym manifeście względem `PACK`,
w tym historyczne klipy B14. Brakujący, powtórzony lub obcy klucz daje kod 1 i diagnostykę z kluczem
przed podmianą jakiegokolwiek pliku. Ponowienie z partią zawierającą uszkodzony wpis pozwala go odbudować.

Od B-739 przed obliczeniem SHA generator wymaga dla każdego zachowanego klipu dokładnej ścieżki
`Gps/<key>.wav`. Rozbieżność daje kod 1 i diagnostykę z kluczem oraz rzeczywistą i oczekiwaną
ścieżką. Kontrola odbywa się pod blokadą publikacji. Ponowienie z partią wadliwego wpisu odtwarza
jego ścieżkę, plik WAV i SHA.

Od B-797 generator wybiera wpisy do odtworzenia na podstawie bloku zapisanego w kluczu.
Ponowienie odtwarza całą wybraną partię z `PACK`, w tym usuwa nieoczekiwane indeksy tej partii.
Pod blokadą publikacji sprawdza, czy oba pola adresu odtwarzania każdego zachowanego klipu
są liczbami całkowitymi i odpowiadają parze `block/index` przypisanej jego kluczowi w `PACK`.
Rozbieżność daje kod 1 z kluczem oraz rzeczywistą i oczekiwaną parą. Bank, manifest i dema
zachowują stan sprzed próby. Dołączenie właściwej partii do `--only` odtwarza adres z `PACK`.

Od B-808 generator mierzy głośność każdego wyciętego segmentu przed obliczeniem wzmocnienia.
Brak mierzalnego LUFS kończy pełny przebieg lub `--only` kodem 1. Diagnostyka podaje klucz,
ścieżkę źródła i próg bramki pomiarowej. Opublikowane WAV, manifest i dema zachowują dotychczasowe
sumy SHA-256. Po podmianie materiału źródłowego można ponowić próbę.

Od B-881 generator porównuje tekst każdego zachowanego klipu z bieżącym `PACK` pod blokadą
publikacji. Brak pola, pusty tekst, błędny typ lub rozbieżność zwracają kod 1 przed podmianą
plików. Diagnostyka podaje klucz, tekst oczekiwany i zastaną wartość lub brak pola. Dołącz
partię klipu do `--only`, aby odtworzyć wpis. Po zmianie zdania użyj nagrania z jego nowym brzmieniem.

Import uruchamiaj po zakończeniu generatora. Po wymuszonym przerwaniu procesu w trakcie publikacji sprawdź
SHA klipów względem manifestu i zachowaj katalog roboczy `.gps-pack-*` z kopiami w `previous/`.
Pozostałą blokadę `.gps-pack-publishing` usuń po potwierdzeniu, że generator już nie działa.

## Granice detekcji ciszy (B-304)

`split_take.py` mierzy RMS także na ostatniej niepełnej ramce, licząc wyłącznie dostępne próbki.
Koniec segmentu jest ograniczony do długości wejścia. Pusty sygnał i cyfrowa cisza dają zero segmentów.
`process_pack.py` podaje nazwę źródła oraz przyczynę odrzucenia przy błędzie dekodowania, braku próbek
lub braku segmentów. Każdy taki błąd kończy przebieg kodem 1 przed publikacją banku.

## Koniec klipu w audycie głosu (B-702)

`voice_qa.py` mierzy RMS w ramkach 20 ms. RMS niepełnej końcowej ramki obejmuje dostępne próbki.
Cisza końcowa i tempo korzystają z końca ostatniej aktywnej ramki, ograniczonego długością sygnału.
Klip z sygnałem krótszym niż jedna pełna ramka nadal podlega diagnostyce B-445.

## Metadane tempa w audycie głosu (B-735)

W opcjonalnym `--chars-json` nazwy klipów muszą być unikalne po zdekodowaniu JSON, a liczby
znaków muszą być dodatnimi liczbami całkowitymi (B-674). Powtórzenie nazwy zwraca kod 1
i wskazuje plik metadanych oraz klip na stderr. Audyt zachowuje pozostałe metryki i opcjonalny
spektrogram klipu, pomija jego `chars_per_s` i mierzy tempo klipów z poprawnymi wpisami.

Od B-774 plik `--chars-json` musi być czytelnym obiektem JSON na poziomie głównym. Gdy odczyt,
dekodowanie lub sprawdzenie typu zawiedzie, audyt zgłasza ścieżkę i przyczynę na stderr,
zwraca kod 1 i zapisuje komplet możliwych pomiarów oraz zamówione spektrogramy. W całej partii
pomija wtedy pole `chars_per_s`.

## Ucięte dane WAV w audycie głosu (B-758)

`voice_qa.py` sprawdza długość zadeklarowanego bloku `data` w WAV RIFF/RIFX względem
fizycznego końca pliku. Kontrola wykrywa również ucięcie po pełnym pakiecie dekodera.
FFmpeg przerywa dekodowanie WAV po błędzie wejścia. Obie kontrole dotyczą miksu mono,
kanałów źródłowych i spektrogramu. Audyt zgłasza nazwę wadliwego pliku i przyczynę na
stderr, zwraca kod 1 i zapisuje rekordy oraz spektrogramy pozostałych klipów.

Od B-882 audyt przed dekodowaniem porównuje także zadeklarowany koniec kontenera RIFF/RIFX
z fizycznym rozmiarem pliku. Przekroczenie końca pliku daje kod 1 z nazwą WAV i oboma
rozmiarami. Audyt zachowuje szczegółową diagnostykę uciętego bloku `data` oraz obsługę
WAV strumieniowego z rozmiarem `0xFFFFFFFF`.
