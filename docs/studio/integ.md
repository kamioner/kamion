# Odbiór etapu 2 na Win64 High

26 grudnia 2026, `studio-integ`, Unity 6000.3.28f1. Pełny raport, 25 PNG,
wiersze `[STARTUP]` i pomiary klatek są w `artifacts/studio/integ/` w głównym
katalogu Kamiona. Punktem wejścia jest `WYNIKI.md`.

Prywatny build `6aac5efbce`, zawartość `29930dcc2295`, zawiera 14 kafli
z `Data/build_regions.etap2-trasa.json`. KTL wyłączony. Kompilacja przeszła,
budowanie zgłosiło 8 ostrzeżeń shaderów. Na końcowym playerze bez sondy
sprawdzono rozruch i zgodność obrazu menu w 1080p.

Na kopiach pomiarowych sonda wysyłała zdarzenia klawiatury Unity Input System.
Każdy proces miał odrębny `KAMION_DATA_DIR`. Dwa przejazdy 1× bez myszy
zakończyły się rozliczeniem `etap2-powrot`, przyjęciem `etap2-tam`
i wznowieniem z saldem 214,15 zł po restarcie. Drugi przejazd obejmował
poprawkę odstępu pod wypłatą w 720p. Fizyczna klawiatura pozostaje UNVERIFIED.

W pomiarze na `fb6ca74b44` od wyboru do sterowania upłynęło 8,934 s w 1080p
i 8,508 s w 720p z pauzą na kartę. Od drugiego Entera odpowiednio 103 i 90 ms.
Na pełnej trasie w 1080p jedna klatka po przejęciu sterowania przekroczyła
100 ms przy aktywacji `dw669-wiadukt` (113,188 ms).

| Zestaw | Wynik |
|---|---|
| Runnery | 1100/1100 oraz clock-runner. W powtórce pojedynczy błąd alokacji, potem 5/5 prób i 482/482 fizyki. Przyczyna UNVERIFIED. |
| EditMode | 3145 zaliczonych, 141 pominiętych, 0 błędów. |
| PlayMode przed ostatnią korektą odstępu | 781 zaliczonych, 50 pominiętych, 3 nierozstrzygnięte, 4 znane błędy KTL. Pominięte i nierozstrzygnięte UNVERIFIED. |
| Testy uzupełniające | 9/9 oraz 4/4 testy wypłaty po korekcie odstępu. |
