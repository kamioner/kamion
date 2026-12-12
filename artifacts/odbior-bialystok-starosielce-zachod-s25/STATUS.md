Offline 76/77 budżety, 83/84 GIS. Brak derived, osiem arkuszy dostępnych. Błędy globalne w logach.
Następnie: pwsh -File artifacts/odbior-bialystok-starosielce-zachod-s25/odbior.ps1
Szwy E i N łącznie 37 dróg i 2 FAIL poza trasą. Obejrzano O02/O06/O08 z grafem. S bez grafu.
Następnie po uzyskaniu heavy w trwającym odbior.ps1: Get-Content artifacts/odbior-bialystok-starosielce-zachod-s25/world.log -Tail 10
Prywatna kopia projektu w run. Preflight kabiny OK. Przygotowano import przez wgpy i VQA Win64 z kontrolą PHONE_RUN.
Po eksporcie: pwsh -File artifacts/odbior-bialystok-starosielce-zachod-s25/win.ps1
