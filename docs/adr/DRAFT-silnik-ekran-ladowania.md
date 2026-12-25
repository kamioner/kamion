# DRAFT: ekran ładowania i start jazdy rozłożony na klatki

Status: propozycja (dział `silnik`, 25.12.2026). Numer nadaje producent.

## Problem
`SceneManager.LoadScene` z menu zamrażał grę na 0,8–2,3 s bez informacji dla gracza, a zapisany kurs przenosił ciężarówkę już po oddaniu sterowania.

## Decyzja
- Każdy start z menu i z `-scene` idzie przez `GameLoader`: wczytanie w tle, kolejka kroków `StartupQueue`, ekran `LoadingScreen`.
- Bezpośrednie wczytanie sceny (testy, narzędzia) działa jak dotąd: `StartupGate` jest wtedy zamknięta i `DrivingLabBootstrap` robi cały start w `Awake`.
- W `Awake` zostaje wszystko, na czym polegają zaczepy `sceneLoaded` (nawigacja, podpięcie naczepy, sterowanie). Na później idą kafle, log startu, oświetlenie i kamera.
- Dane map rozebrane na wątkach roboczych trafiają do `StartupPrepared`; zwykłe funkcje wczytujące pytają tam najpierw. Pamięć jest czyszczona przy odsłonięciu gry.
- Kroki wymagane kończą się powrotem do menu po czasie bez postępu, a kroki dodatkowe są pomijane po limicie.

## Odrzucone
- Zatrzymanie czasu gry (`timeScale = 0`) za ekranem: ryzyko dla fizyki w pierwszym kroku; zestaw i tak stoi na hamulcu.
- Scena ładowania jako osobna scena Unity: wymaga zmiany listy scen buildu.

## Skutki
Budowa sceny nadal jest jedną długą klatką, tylko zasłoniętą. `loads.seconds` w pomiarach PC oznacza teraz czas do odsłonięcia gry. Porównanie ze starym startem: `-loader 0`.
