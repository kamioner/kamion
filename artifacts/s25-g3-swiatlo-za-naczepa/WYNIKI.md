# B-085 — odbiór materiałów UNVERIFIED
Gałąź codex-g3-swiatlo-za-naczepa-s25, badany SHA 092d75bec63f9fb220541c5949dbab42acc19908. Git diff TruckExterior.shader względem 6da433c56 i c4ba86cd503d pusty.
Przeszukanie worktree przez rg --files --no-ignore nie znalazło Tractor4x2_TRAKT.prefab, WorldC.unity ani Kamion.exe. Zgodnie ze zleceniem bez Unity, regeneracji i ingerencji w paczkę #12.
Przed i po — 0/12 ujęć na etap. RGB belki, drogi i tła, zanik po wyłączeniu, p95 Win64 oraz High clear/overcast UNVERIFIED. Brak PNG. Bez potwierdzonego błędu pozostawiono shader bez zmian.
Kontrola kodu — TruckExterior.shader:672–674 dodaje do R odpowiedź pojazdu z albedo, metalicznością i ekspozycją. KamionLampPools.hlsl:45–91 uwzględnia odbicie od drogi, przy zerowej liczbie emiterów wkład wynosi zero. TruckLights.cs:145,206–208 steruje licznikiem i wyłączeniem. Nie dowodzi to poprawności materiału RUPD w scenie.
GIS PASS — 77/77 w 72,04 s przez wgpy.cmd, test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge. Dowód w gis.log.
## Próba dla lidera w gotowym WorldC
Po sprawdzeniu PHONE_RUN i zajęciu heavy dla s25-g3-swiatlo-za-naczepa (Release w finally), z podpiętą naczepą i zablokowaną ekspozycją uruchomić np.
`pwsh scripts/visual-qa.ps1 -Scene WorldC -BuildTarget Win64 -Pc -Tier Low -Lighting night -Cameras trailer-34 -TruckLamps matrix,low,nohalo,rearoff -Rq rq_wet=0,rq_rearspill=1 -OutputDir artifacts/B085/Low-dry-off`
Powtórzyć do osobnych katalogów dla Low/High × rq_wet=0/1 × wyłączone jak wyżej, pozycyjne matrix,low,nohalo, stop matrix,low,nohalo,brake. ADR 0182 blokuje zmierzch, LP_Night zachowuje tabelę. Sprawdzić identyczne exposure w logu B-067 i rear material emitters w VISUALQA. rq_ev to korekta, nie blokada.
Na pierwszym PNG zapisać prostokąty belki poza kloszem, asfaltu za nią i tła poza zasięgiem. Zachować te same współrzędne i rozdzielczość. Porównać średnie RGB oraz różnice względem off. Skontrolować powrót do off po stop. Dla izolacji odbicia powtórzyć z rq_rearspill=0 przy tych samych stanach.
W Win64 osobno zebrać frames.csv dla tych samych kadrów i stanów, porównać p95 w ms z odbiciem i bez. Nie łączyć -metrics z -shot. Dopiero po potwierdzeniu błędu belki poprawić shader i powtórzyć macierz oraz High clear/overcast przed i po.
