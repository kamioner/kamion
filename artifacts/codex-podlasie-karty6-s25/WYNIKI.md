# Podlasie • karty6 • 18.12.2026
Gałąź codex-podlasie-karty6-s25, stan regionów 16b6ca7604. Audyt 024939f3de, mapa 6648cdabb4.
Porównano ID z plan.csv z katalogami Data/Regions, sources.authored.json i kartami 01–573. Kopie planu mają identyczne SHA-256.
Etap 1 ma 456/456 pól z kartą i źródłami, etap 2 ma 93/93. Braki 0 → 0. Kart 573 → 573. Bez etapu 3 (D104).
[Pokrycie](pokrycie.csv) zawiera ścieżki do kart z wykazami arkuszy i miejscowości. [Mapa](mapa-podlasie.png) po kontroli PNG trafiła też do lead-s25/mapa-podlasie.png.
Plik junction_checks.authored.json występuje w 335/456 i 70/93 katalogach. Przejezdność UNVERIFIED.
Spośród 144 bez tego pliku 94 mają raport kafla, 38 nie ma raportu ani blokady prep5, 12 figuruje w wykazie blokad prep5 (PRG, NMT lub orto).
Lider powinien najpierw sprawdzić status 38 zleceń i odbiór 94 raportów, a dla 12 blokad potwierdzić dostępność danych. Brak pliku nie przesądza o wyniku zadania.
Filtr 38 pól w PowerShell
    Import-Csv artifacts/codex-podlasie-karty6-s25/pokrycie.csv | Where-Object { !$_.blokada_prep5 -and $_.junction_checks -eq '0' -and $_.raport_w_artifacts -eq '0' }
Prep5 i auto-kafle już istnieją. Partia 10 wyczerpała listę. Bez nowych ID nie dopisano zadań do queue.txt ani nie przydzielono ADR.
Po scaleniu przygotowania danych zlecenia tile-podlaskie-*-s25/task.md składa się z lead-s25/env.md, karty i notki „dane gotowe”, partiami po 30 do wyczerpania listy.
Zmieniono STATUS.md, dodano CSV, PNG, raport i [log](testy.log). Cztery zestawy GIS przez wgpy.cmd, 77/77 w 128,56 s.
Tylko dokumentacja. Bez Unity, build_world i visual-qa gry. Bez scalania i pushowania.
