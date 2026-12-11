# B-232 · Cichy GPS bez ściszania kabiny

- **Wynik.** Przy głośności GPS równej zero silnik i otoczenie po zwolnieniu obwiedni odzyskują mnożnik 1. Słyszalna zapowiedź nadal osiąga pełne tłumienie po 150 ms. Wyłącznik GPS nadal przerywa komunikat i czyści kolejkę.
- **Gałąź i baza.** `codex-g-gps-wyciszenie-s25`, baza `fc8c85a75`, poprawka `39927be34`. Zmieniono `game/Assets/_Project/Core/Navigation/NavVoicePlayer.cs` i `game/Assets/_Project/Tests/EditMode/NavVoicePlayer0328Tests.cs`. Kafle do odświeżenia: 0.
- **Testy.** EditMode Win64 9/14 przed (5 oczekiwanych niepowodzeń) → 14/14 po, 0 pominiętych. Cztery wskazane bramki budżetowe GIS 77/77 w 96,09 s. [EditMode przed](editmode-przed.txt) · [EditMode po](editmode-po.txt) · [GIS](gis-po.txt)

| Moment próby | VoiceDuck01 przed → po | DuckGain przed → po |
| --- | ---: | ---: |
| UI 0 od startu, po 150 ms | 1 → 0 | 0,5 → 1 |
| UI 0 w trakcie, 200 ms od wyciszenia | 1 → 0,5 | 0,5 → 0,75 |
| UI 0 w trakcie, 400 ms od wyciszenia | 1 → 0 | 0,5 → 1 |
| UI 50% po przywróceniu, koniec narastania | 1 → 1 | 0,5 → 0,5 |

- **Ślady.** `Volume=0`, `Muted` i master 0 dają tę samą obwiednię zwalniania co UI 0 w trakcie. Wyłącznik GPS przechodzi ten scenariusz na obu rewizjach. Obejrzano PNG obwiedni z próby .NET z atrapą audio. [Ślad przed](slad-przed.txt) · [Ślad po](slad-po.txt) · [Wykres](obwiednia-ui.png)
- **Integracja UNVERIFIED.** Cztery próby High Win64 w `DrivingLab`, kadr `cab-view-0-fov55-hud`, 960 × 540, clear i overcast, przerwał brak prefabrykatu TRAKT (`4cd4c98f4f348194ea87e419fbf570d6`). Powstało 0 kadrów. Brak zaimportowanej sceny z trasą w tym worktree zablokował odsłuch Win64 na tym samym manewrze. Lokalną pamięć `game/Library` przeniesiono tymczasowo na C: po zapełnieniu D:. [Clear przed](vqa-przed-clear.txt) · [Overcast przed](vqa-przed-overcast.txt) · [Clear po](vqa-po-clear.txt) · [Overcast po](vqa-po-overcast.txt)
- **Dla lidera.** `git show 39927be34`. W worktree z zaimportowanym TRAKT i sceną trasy powtórz VQA pod slotem heavy poleceniem `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Width 960 -Height 540 -Cameras cab-view-0-fov55-hud -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. W obu playerach zarejestruj ten sam manewr z kabiny przez `-audio_view cab -audio_capture <plik.wav>`. Zachowaj trasę, prędkość, poziomy master/silnik/otoczenie i obroty silnika. Porównaj UI 50%, UI 0% od startu oraz przejście 50% → 0% → 50% w trakcie zapowiedzi i zapisz ślad `VoiceDuck01` z chwilami zmian.
