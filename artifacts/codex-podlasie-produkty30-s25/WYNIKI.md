# Produkty30, 19.12.2026

13 scalonych R2 z exit=0 skopiowano na F i usunięto wraz z gałęziami po kontroli SHA-256, rozmiarów, glTF 2, KRTG i junctionów. 7 światów, 910 GLB świata, 6 paczek samych dowodów.

|Kafel R2|Dysk|Bajty paczki|Przyrost GB|SHA|GLB świata|
|---|---|---:|---:|---|---:|
|podlaskie-089-153|D:|1344880168|7.597|OK|130|
|podlaskie-072-100|D:|1225872089|7.474|OK|130|
|podlaskie-071-083|D:|1202565480|7.451|OK|130|
|podlaskie-069-118|D:|1188710021|5.774|OK|130|
|podlaskie-095-162|C:|9978|1.116|OK|0|
|podlaskie-094-159|C:|5602|2.961|OK|0|
|podlaskie-092-155|C:|9936|6.158|OK|0|
|podlaskie-090-150|C:|4385|6.146|OK|0|
|podlaskie-090-149|C:|7270|4.402|OK|0|
|podlaskie-088-151|C:|1208181307|3.643|OK|130|
|podlaskie-088-136|C:|1308468344|7.559|OK|130|
|podlaskie-082-058|C:|8107|2.709|OK|0|
|podlaskie-061-108|C:|1162746329|6.307|OK|130|

Razem 8641469016 B. Suma zmian podczas usuwania 69.295 GB. Równoległe zapisy wpływają na pomiar. GB dziesiętne.

Przed — C 346.858 GB, D 104.467 GB, E 52.371 GB, F 3697.956 GB
Po — C 341.611 GB, D 91.520 GB, E 39.444 GB, F 3689.306 GB

Na E pozostawiono 109-063, 115-121, 117-079 i 120-107 R2 bez cli.status. Brak Library i Temp w kwalifikujących się zakończonych worktree na SSD. Bez zmian gry, Unity, visual-qa i testów GIS.

Dowody obejmują kopie manifestów, plany rmwt i removed.csv (kafel, dysk, SHA, bajty, pliki, GLB świata, KRTG, wolne B przed i po, ścieżka manifestu). Zmieniono STATUS.md i docs/produkty-podlasie-s25.md. Lider powinien sprawdzić statusy E i odebrać siedem światów według dokumentacji.
