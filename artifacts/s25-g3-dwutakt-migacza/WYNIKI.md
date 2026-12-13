# B-166 · Dwutakt kierunkowskazu

Baza 092d75bec63f9fb220541c5949dbab42acc19908, implementacja 576648512ae842035da2fe252fa015b363b49449. Kontroler i narzędzie na starcie bez różnic względem c4ba86cd503d. Brak przypisanego ADR w B-166. ADR 0142 przewiduje mocny i słaby klik.

**PASS offline, odbiór słuchowy UNVERIFIED.** W TruckAudioController.cs tylko ujemne zbocze w kabinie z ważnym nagraniem dostaje ×1,5 (+3,52 dB, WORKING_VALUE). Pozostaje mocniejszy tick. Bez zmiany próbek, zegara, syntezy, widoku zewnętrznego ani liczby wywołań PlaySet. Jedno wywołanie na odczytane zbocze. Kolejka mieści ostatnie zbocze, więc bez próby w grze nie potwierdzam dostarczenia każdego zdarzenia.

## Próba

tools/audio/b166_indicator_ab.py --cabin --output artifacts/codex-g3-dwutakt-migacza-s25 przez wgpy.cmd, z soundfile w prywatnym deps. Mono 48 kHz, float32, 4 cykle 1,5 Hz, po 16 000 próbek na stan. Maksimum RMS K w przesuwanym oknie 480 próbek (10 ms, WORKING_VALUE), energia K całego stanu, true peak. Domyślne relayVolume 0,55. Tabela dotyczy wyizolowanego przekaźnika przed szyną kabiny w obu warunkach. Pary wartości oznaczają przed → po.

| Klip | impuls dBFS K | energia dB FS²s K | dBTP |
|---|---:|---:|---:|
| el_indicator_tick | −16,97 → −16,97 | −35,44 → −35,44 | −10,55 → −10,55 |
| el_indicator_tock | −23,32 → −19,80 | −41,89 → −38,37 | −15,60 → −12,07 |
| indicator_tick_cab | −15,41 → −15,41 | −34,73 → −34,73 | −6,30 → −6,30 |
| indicator_tock_cab | −14,43 → −14,43 | −33,32 → −33,32 | −6,49 → −6,49 |

Symulacja WORKING_VALUE używa tła ambientowego na postoju bez silnika. Jazda dodaje drogę, wiatr według cab_mix.py dla 80 km/h i stałą warstwę silnika on 1200 obr./min. Tło identyczne w obrębie porównania, bez filtrów i dynamiki Unity. Weryfikacja odczytanych WAV potwierdziła zmiany wyłącznie w czterech oknach tock nagranej pary na warunek. Każdy stan zawiera jeden wstawiony klip.

| Warunek | szczyt miksu nagrań dBTP | szczyt syntezy dBTP | nagrany tock względem równoczesnego tła w dB, zakres 4 prób |
|---|---:|---:|---:|
| postój | −10,15 → −10,15 | −5,98 → −5,98 | +18,12…+22,68 → +21,65…+26,20 |
| jazda | −6,20 → −5,68 | −3,17 → −3,17 | −8,22…−3,54 → −4,70…−0,01 |

Kontrast mierzony od próbki 781 zbocza w tych samych 480 próbkach K dla sygnału i tła. Podczas jazdy nadal możliwe maskowanie. Poziom impulsu tick przewyższa tock o 2,83 zamiast 6,35 dB. Historyczne LU nie wyznaczały korekty.

## Dowody i odbiór

W tym worktree w artifacts/codex-g3-dwutakt-migacza-s25/ są kabina.csv (64 okna), WAV według wzoru {elevenlabs,synteza-kabina}-{silnik-off,jazda}-{przed,po}.wav, check.log i kontrast.log. Osobny eksperyment źródłowy obejmuje pomiary.csv (ścieżki i SHA-256 sześciu klipów), trzy pliki *-AB.wav i przed.png, po.png. B wyrównuje energię i nie reprezentuje poprawki kontrolera. GIS 77 PASS (gis.log), audio 2 PASS (audio.log). Dowody lokalne poza gitem.

Lider powinien odsłuchać oba warunki w docelowym buildzie i sprawdzić jeden rozróżnialny akcent na każde zbocze oraz szczyty na wyjściu. Brak Tractor4x2_TRAKT.prefab, bez Unity, kompilacji, nagrania z gry i odsłuchu sprzętowego. VQA UNVERIFIED, brak zmian obrazu.
