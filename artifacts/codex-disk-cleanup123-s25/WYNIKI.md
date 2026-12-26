# Porządki dyskowe 26.12.2026

## Pomiar od 00:13 do 00:38 czasu lokalnego

GB dziesiętne. Zmiana netto obejmuje równoległe zadania. Usunięte bajty to rozmiary logiczne.

|Dysk|Przed GB|Po GB|Zmiana GB|Usunięto B|
|---|---:|---:|---:|---:|
|C|39.334|41.556|+2.222|4008232|
|D|28.672|24.493|-4.178|0|
|E|64.873|58.468|-6.405|7158|

## Wynik
Usunięto wyłącznie ignorowane cache zakończonych zadań oraz 6 plików (81 B) przez uv cache prune. Brak logów cli-try*.log powyżej 50 MB. Usunięto 0 worktree, 0 gałęzi i 0 sierot. git worktree prune -n -v nie zgłosił wpisów. D:/kamion-archive i D:/kamion-backup nie istnieją pod wskazanymi ścieżkami.

## Do decyzji lidera
- Najpierw D. Sprawdzić możliwość archiwizacji po odbiorze chronionego codex-odbior-13-s25 (39,56 GB). Pozostawiono oba katalogi Library.
- C. codex-integ-gra-s25 jest scalone (merge-base zwróciło 0), ale git status wykazał 17 pozycji, w tym .meta oraz game/Assets/_Shared/. Zweryfikować przed rmwt. Library zmalało podczas pracy bez mojego udziału. Pozostały pliki .meta.
- Sieroty na C. codex-game-triage126-s25 (0,483 GB) ma niescaloną gałąź i exit=0. Najpierw odebrać wynik. tile-bialystok-dojlidy-gorne-s25 jest chroniony.
- E. Zachować build12-s25 i prywatne produkty. Po odbiorze rozważyć przeniesienie archiwalnych buildów na dodatkowy nośnik.
- Nie uruchamiano Unity, visual-qa ani testów GIS. Zmiany dotyczą tylko cache i raportu.

## Usunięte katalogi i bajty
~~~
C:\kamion-wt\codex-integ-gra-s25\.pytest_cache 7158
C:\kamion-wt\codex-integ-gra-s25\tools\about-runner\Tests\obj 173168
C:\kamion-wt\codex-integ-gra-s25\tools\clock-runner\obj 276290
C:\kamion-wt\codex-integ-gra-s25\tools\controls-runner\Tests\obj 276443
C:\kamion-wt\codex-integ-gra-s25\tools\hud-runner\Tests\obj 248096
C:\kamion-wt\codex-integ-gra-s25\tools\loop-runner\Tests\obj 288802
C:\kamion-wt\codex-integ-gra-s25\tools\nav-runner\Runner\obj 242942
C:\kamion-wt\codex-integ-gra-s25\tools\nav-runner\Sim\obj 179522
C:\kamion-wt\codex-integ-gra-s25\tools\nav-runner\Tests\obj 445639
C:\kamion-wt\codex-integ-gra-s25\tools\physics-runner\Runner\obj 219892
C:\kamion-wt\codex-integ-gra-s25\tools\physics-runner\Sim\obj 496910
C:\kamion-wt\codex-integ-gra-s25\tools\physics-runner\Tests\obj 458096
C:\kamion-wt\codex-integ-gra-s25\tools\settings-runner\Tests\obj 192020
C:\kamion-wt\codex-integ-gra-s25\tools\sky-tile-runner\Tests\obj 168907
C:\kamion-wt\codex-integ-gra-s25\tools\spawn-runner\Sim\obj 134368
C:\kamion-wt\codex-integ-gra-s25\tools\spawn-runner\Tests\obj 199898
E:\kamion-wt\codex-podlasie-produkty91-s25\.pytest_cache 7158
~~~

## 30 największych worktree i sierot
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|203.8359|`E:\kamion-wt\build12-s25`|
|67.4166|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build`|
|59.0795|`E:\kamion-wt\codex-kafle-komplet-s25`|
|40.3385|`D:\kamion-wt\codex-kafle-poprawki-s25`|
|39.5563|`D:\kamion-wt\codex-odbior-13-s25`|
|27.1480|`D:\kamion-wt\codex-publikacja13-s25`|
|26.3943|`C:\kamion-wt\codex-kafle-ogon-s25`|
|17.6101|`E:\kamion-wt\codex-ktl-q13-player-s25`|
|13.5148|`E:\kamion-wt\codex-grajewo-build-s25`|
|13.1827|`E:\kamion-wt\codex-ktl-q16-zimny-start-s25`|
|12.5092|`E:\kamion-wt\codex-szybszy-generator-s25`|
|11.8239|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3`|
|11.4646|`D:\kamion-wt\codex-ktl-q15-ladowanie-s25`|
|11.4626|`E:\kamion-wt\codex-ktl-q14-knyszyn-s25`|
|11.2811|`D:\kamion-wt\codex-ktl-odbior-unity-s25`|
|10.3137|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25`|
|10.2017|`D:\kamion-wt\codex-siatki-pomiar-s25`|
|9.8003|`C:\kamion-wt\codex-integ-gra-s25`|
|9.3958|`D:\kamion-wt\codex-ktl-q5-19-s25`|
|8.7688|`E:\kamion-wt\codex-ktl-q12-obraz-s25`|
|8.4841|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425`|
|8.3533|`C:\kamion-wt\codex-ktl-profile-drog-s25`|
|8.0255|`C:\kamion-wt\tile-podlaskie-062-099-s25`|
|7.9653|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25`|
|7.8965|`E:\kamion-wt\tile-podlaskie-089-153-s25`|
|7.7534|`C:\kamion-wt\tile-podlaskie-088-151-s25`|
|7.7449|`E:\kamion-wt\tile-podlaskie-091-136-s25`|
|7.6332|`C:\kamion-wt\tile-podlaskie-062-099-r2-s25`|
|7.3853|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25`|
|7.3731|`D:\kamion-wt\tile-podlaskie-067-106-r2-s25`|

## C:\kamion-wt
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|26.3943|`C:\kamion-wt\codex-kafle-ogon-s25`|
|9.8003|`C:\kamion-wt\codex-integ-gra-s25`|
|8.3533|`C:\kamion-wt\codex-ktl-profile-drog-s25`|
|8.0255|`C:\kamion-wt\tile-podlaskie-062-099-s25`|
|7.7534|`C:\kamion-wt\tile-podlaskie-088-151-s25`|
|7.6332|`C:\kamion-wt\tile-podlaskie-062-099-r2-s25`|
|6.7366|`C:\kamion-wt\codex-petla-fix-01-s25`|
|6.3191|`C:\kamion-wt\codex-integ-kursy-s25`|
|6.3173|`C:\kamion-wt\codex-ktl-q11-las-szwy-s25`|
|6.3090|`C:\kamion-wt\codex-integ-szerokosci-s25`|
|6.3061|`C:\kamion-wt\codex-integ-generator-s25`|
|6.3050|`C:\kamion-wt\codex-fala-s26`|
|6.1314|`C:\kamion-wt\codex-etap3-plan-s25`|
|6.0621|`C:\kamion-wt\tile-podlaskie-104-151-r2-s25`|
|6.0547|`C:\kamion-wt\codex-g80-b5601-s25`|
|6.0049|`C:\kamion-wt\tile-podlaskie-069-118-s25`|
|5.9856|`C:\kamion-wt\codex-g70-b4614-s25`|
|5.8902|`C:\kamion-wt\codex-g63-b3907-s25`|
|5.8798|`C:\kamion-wt\codex-g63-b3903-s25`|
|2.1421|`C:\kamion-wt\studio-swiat`|
|2.0887|`C:\kamion-wt\studio-jazda`|
|2.0839|`C:\kamion-wt\studio-silnik`|

## D:\kamion-wt
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|40.3385|`D:\kamion-wt\codex-kafle-poprawki-s25`|
|39.5563|`D:\kamion-wt\codex-odbior-13-s25`|
|27.1480|`D:\kamion-wt\codex-publikacja13-s25`|
|11.4646|`D:\kamion-wt\codex-ktl-q15-ladowanie-s25`|
|11.2811|`D:\kamion-wt\codex-ktl-odbior-unity-s25`|
|10.2017|`D:\kamion-wt\codex-siatki-pomiar-s25`|
|9.3958|`D:\kamion-wt\codex-ktl-q5-19-s25`|
|7.3731|`D:\kamion-wt\tile-podlaskie-067-106-r2-s25`|
|7.3320|`D:\kamion-wt\tile-podlaskie-079-085-r2-s25`|
|7.1762|`D:\kamion-wt\tile-podlaskie-063-107-r2-s25`|
|6.1296|`D:\kamion-wt\codex-ktl-eksport-001-s25`|
|6.0778|`D:\kamion-wt\codex-g91-b6703-s25`|
|5.8151|`D:\kamion-wt\codex-g56-b3201-s25`|
|4.7540|`D:\kamion-wt\codex-post12-integ4-s25`|
|4.7461|`D:\kamion-wt\codex-post12-integ3-s25`|
|2.0950|`D:\kamion-wt\studio-interfejs`|
|2.0817|`D:\kamion-wt\studio-pierwsza-godzina`|
|2.0738|`D:\kamion-wt\studio-rezyser`|

## E:\kamion-wt
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|203.8359|`E:\kamion-wt\build12-s25`|
|59.0795|`E:\kamion-wt\codex-kafle-komplet-s25`|
|17.6101|`E:\kamion-wt\codex-ktl-q13-player-s25`|
|13.5148|`E:\kamion-wt\codex-grajewo-build-s25`|
|13.1827|`E:\kamion-wt\codex-ktl-q16-zimny-start-s25`|
|12.5092|`E:\kamion-wt\codex-szybszy-generator-s25`|
|11.4626|`E:\kamion-wt\codex-ktl-q14-knyszyn-s25`|
|8.7688|`E:\kamion-wt\codex-ktl-q12-obraz-s25`|
|7.8965|`E:\kamion-wt\tile-podlaskie-089-153-s25`|
|7.7449|`E:\kamion-wt\tile-podlaskie-091-136-s25`|
|6.3145|`E:\kamion-wt\codex-siatki-wspolne-s25`|
|6.3074|`E:\kamion-wt\codex-slepe-pasy-s25`|
|6.3059|`E:\kamion-wt\codex-brama-magazynu-s25`|
|6.3058|`E:\kamion-wt\codex-podlasie-produkty91-s25`|
|6.3057|`E:\kamion-wt\codex-disk-cleanup123-s25`|
|6.2803|`E:\kamion-wt\codex-ktl-luki-naprawa-s25`|
|6.2254|`E:\kamion-wt\codex-ktl-eksport-027-s25`|
|5.9917|`E:\kamion-wt\codex-g71-b4703-s25`|
|4.9493|`E:\kamion-wt\codex-g11-polskie-nazwy-s25`|
|2.0158|`E:\kamion-wt\grok-odczyt`|

## C:\Users\matma\Documents\Claude\kamion\artifacts
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|13.5017|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-kafle-przebudowa12-s25`|
|7.1044|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-integ-gra-s25`|
|6.0328|`C:\Users\matma\Documents\Claude\kamion\artifacts\fala-s26`|
|4.9348|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dw669-publikacja-s25`|
|4.5864|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity-s25`|
|3.1575|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-przeglad-szerokosci3-s25`|
|3.0977|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity5-s25`|
|2.8805|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-integracja-s25`|
|2.7617|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity4-s25`|
|2.4289|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-bramy-dw669-s25`|
|2.4185|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity2-s25`|
|2.3925|`C:\Users\matma\Documents\Claude\kamion\artifacts\build13-s26`|
|2.2243|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-petla-odbior3-s25`|
|1.8253|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-limity-predkosci-s25`|
|1.2574|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-nowe-kafle-s25`|
|1.0750|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tekstury-wspolne-s25`|
|0.9790|`C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-115-077-s25`|
|0.9039|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-odbior-s25`|
|0.7568|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q5-02-s25`|
|0.7552|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dojazd-do-doku-s25`|
|0.7237|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-pomiar-s25`|
|0.6467|`C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-122-r2-s25`|
|0.6149|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-pomiar-bez-zdjec-s25`|
|0.4950|`C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-101-s25`|
|0.4788|`C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-086-136-s25`|
|0.3666|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25`|
|0.3544|`C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25`|
|0.3141|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-grajewo-naprawa-s25`|
|0.2409|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-13-s25`|
|0.2334|`C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q15-ladowanie-s25`|

## C:\Users\matma\Documents\Claude\kamion\.claude\worktrees
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|67.4166|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build`|
|11.8239|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3`|
|10.3137|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25`|
|8.4841|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425`|
|7.9653|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25`|
|7.3853|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25`|
|6.8945|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-23-s25`|
|6.8020|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-waskie-drogi-pomiar-s25`|
|6.7659|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-domy-na-drodze-s25`|
|6.3431|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-place-odbioru-s25`|
|6.3168|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-starty-ofert-s25`|
|6.3042|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-ktl-droga-teren-s25`|
|6.3033|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-limity-tras-s25`|
|6.3026|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-strzalki-pasow-s25`|
|6.3011|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-znaki-miejsca-s25`|
|6.3010|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-zatrzymania-obrazu-s25`|
|6.3009|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-start-kursu-przeglad-s25`|
|6.3005|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-ktl-092-092-s25`|
|6.2993|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-znaki-naprawa-s25`|
|6.2983|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-znaki-poprawki-s25`|
|6.2981|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-znaki-oferty-s25`|
|6.2981|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-szerokosc-poprawki2-s25`|
|6.2977|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-szerokosc-poprawki-s25`|
|6.2973|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-dzialki-szybkosc-s25`|
|6.2973|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-budynki-na-jezdni-s25`|
|6.2972|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\opus-przeglad-dzialki-s25`|
|6.2961|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\grok-przeglad-tekstury-s25`|
|6.2847|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-backlog-stan-s25`|
|6.2438|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-eksport-036-s25`|
|6.2438|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-eksport-040-s25`|

## game/Library
Rozmiary logiczne przed czyszczeniem, bez junctionów. Pomiary sekwencyjne. Library wchodzi też do sumy worktree.

|GB|Katalog|
|---:|---|
|48.9421|`E:\kamion-wt\build12-s25\game\Library`|
|18.8309|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library`|
|5.6344|`D:\kamion-wt\codex-odbior-13-s25\game\Library`|
|3.1505|`C:\kamion-wt\codex-integ-gra-s25\game\Library`|
|2.8783|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library`|
|0.5810|`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library`|
|0.0069|`D:\kamion-wt\codex-kafle-poprawki-s25\game\Library`|

## Niescalone gałęzie z zakończonym CLI (233)
Stan względem main d850fa0e27. Kod 0 oznacza poprawne zakończenie procesu. Pozostałe wymagają weryfikacji.

|Gałąź|Zadanie|Status|
|---|---|
|codex-b092-s25|codex-b092-s25|exit=0|
|codex-b092fix-s25|codex-b092fix-s25|exit=0|
|codex-b103-s25|codex-b103-s25|exit=0|
|codex-b106-s25|codex-b106-s25|exit=0|
|codex-b113-s25|codex-b113-s25|exit=0|
|codex-b113fix-s25|codex-b113fix-s25|exit=0|
|codex-b116-s25|codex-b116-s25|exit=0|
|codex-b116fix-s25|codex-b116fix-s25|exit=0|
|codex-b131-s25|codex-b131-s25|exit=0|
|codex-b134-s25|codex-b134-s25|exit=0|
|codex-b135-s25|codex-b135-s25|exit=0|
|codex-b135fix-s25|codex-b135fix-s25|exit=0|
|codex-b136-s25|codex-b136-s25|exit=0|
|codex-b136fix-s25|codex-b136fix-s25|exit=0|
|codex-b137-s25|codex-b137-s25|exit=0|
|codex-b137fix-s25|codex-b137fix-s25|exit=0|
|codex-b138-s25|codex-b138-s25|exit=0|
|codex-b139-s25|codex-b139-s25|exit=0|
|codex-b141-s25|codex-b141-s25|exit=0|
|codex-b142-s25|codex-b142-s25|exit=0|
|codex-b144-s25|codex-b144-s25|exit=0|
|codex-b146-s25|codex-b146-s25|exit=0|
|codex-b147-s25|codex-b147-s25|exit=0|
|codex-b152-s25|codex-b152-s25|exit=0|
|codex-b153-s25|codex-b153-s25|exit=0|
|codex-b154-s25|codex-b154-s25|exit=0|
|codex-b155-s25|codex-b155-s25|exit=0|
|codex-b155fix-s25|codex-b155fix-s25|exit=0|
|codex-b156-s25|codex-b156-s25|exit=0|
|codex-b156fix-s25|codex-b156fix-s25|exit=0|
|codex-b157-s25|codex-b157-s25|exit=0|
|codex-b157fix-s25|codex-b157fix-s25|exit=0|
|codex-b158-s25|codex-b158-s25|exit=0|
|codex-b158fix-s25|codex-b158fix-s25|exit=0|
|codex-b162-s25|codex-b162-s25|exit=0|
|codex-b163-s25|codex-b163-s25|exit=0|
|codex-b165-s25|codex-b165-s25|exit=0|
|codex-b165fix-s25|codex-b165fix-s25|exit=0|
|codex-b167-s25|codex-b167-s25|exit=0|
|codex-b168-s25|codex-b168-s25|exit=0|
|codex-b169-s25|codex-b169-s25|exit=0|
|codex-b169fix-s25|codex-b169fix-s25|exit=0|
|codex-b170-s25|codex-b170-s25|exit=0|
|codex-b171-s25|codex-b171-s25|exit=0|
|codex-b171fix-s25|codex-b171fix-s25|exit=0|
|codex-b172-s25|codex-b172-s25|exit=0|
|codex-b173-s25|codex-b173-s25|exit=0|
|codex-b174-s25|codex-b174-s25|exit=0|
|codex-b175-s25|codex-b175-s25|exit=0|
|codex-b176-s25|codex-b176-s25|exit=0|
|codex-b177-s25|codex-b177-s25|exit=0|
|codex-b181-s25|codex-b181-s25|exit=0|
|codex-b186-s25|codex-b186-s25|exit=0|
|codex-b188-s25|codex-b188-s25|exit=0|
|codex-b189-s25|codex-b189-s25|exit=0|
|codex-b189fix-s25|codex-b189fix-s25|exit=0|
|codex-b190-s25|codex-b190-s25|exit=0|
|codex-b191-s25|codex-b191-s25|exit=0|
|codex-b192-s25|codex-b192-s25|exit=0|
|codex-b193-s25|codex-b193-s25|exit=0|
|codex-b194-s25|codex-b194-s25|exit=0|
|codex-b195-s25|codex-b195-s25|exit=0|
|codex-b195fix-s25|codex-b195fix-s25|exit=0|
|codex-b196-s25|codex-b196-s25|exit=0|
|codex-b197-s25|codex-b197-s25|exit=0|
|codex-b198-s25|codex-b198-s25|exit=0|
|codex-b199-s25|codex-b199-s25|exit=0|
|codex-b199fix-s25|codex-b199fix-s25|exit=0|
|codex-b200-s25|codex-b200-s25|exit=0|
|codex-b201-s25|codex-b201-s25|exit=0|
|codex-b206-s25|codex-b206-s25|exit=0|
|codex-b207-s25|codex-b207-s25|exit=0|
|codex-b208-s25|codex-b208-s25|exit=0|
|codex-b209-s25|codex-b209-s25|exit=0|
|codex-b210-s25|codex-b210-s25|exit=0|
|codex-b211-s25|codex-b211-s25|exit=0|
|codex-b212-s25|codex-b212-s25|exit=0|
|codex-b213-s25|codex-b213-s25|exit=0|
|codex-b229-s25|codex-b229-s25|exit=0|
|codex-b231-s25|codex-b231-s25|exit=0|
|codex-b234-s25|codex-b234-s25|exit=0|
|codex-b239-s25|codex-b239-s25|exit=0|
|codex-b240-s25|codex-b240-s25|exit=0|
|codex-b241-s25|codex-b241-s25|exit=0|
|codex-b243-s25|codex-b243-s25|exit=0|
|codex-b246-s25|codex-b246-s25|exit=0|
|codex-b247-s25|codex-b247-s25|exit=0|
|codex-b249-s25|codex-b249-s25|exit=0|
|codex-b250-s25|codex-b250-s25|exit=0|
|codex-b252-s25|codex-b252-s25|exit=0|
|codex-b254-s25|codex-b254-s25|exit=0|
|codex-b255-s25|codex-b255-s25|exit=0|
|codex-b256-s25|codex-b256-s25|exit=0|
|codex-b257-s25|codex-b257-s25|exit=0|
|codex-b258-s25|codex-b258-s25|exit=0|
|codex-b259-s25|codex-b259-s25|exit=0|
|codex-b260-s25|codex-b260-s25|exit=0|
|codex-b261-s25|codex-b261-s25|exit=0|
|codex-b262-s25|codex-b262-s25|exit=0|
|codex-b263-s25|codex-b263-s25|exit=0|
|codex-b264-s25|codex-b264-s25|exit=0|
|codex-b266-s25|codex-b266-s25|exit=0|
|codex-b267-s25|codex-b267-s25|exit=0|
|codex-b268-s25|codex-b268-s25|exit=0|
|codex-b269-s25|codex-b269-s25|exit=0|
|codex-b270-s25|codex-b270-s25|exit=0|
|codex-b271-s25|codex-b271-s25|exit=0|
|codex-b272-s25|codex-b272-s25|exit=0|
|codex-b455-s25|codex-b455-s25|exit=0|
|codex-b549-s25|codex-b549-s25|exit=0|
|codex-b551-s25|codex-b551-s25|exit=0|
|codex-b556-s25|codex-b556-s25|exit=0|
|codex-etap3-plan-s25|codex-etap3-plan-s25|exit=0|
|codex-g11-polskie-nazwy-s25|codex-g11-polskie-nazwy-s25|exit=0|
|codex-g121-b9712-s25|codex-g121-b9712-s25|exit=0|
|codex-g50-b2609-s25|codex-g50-b2609-s25|exit=0|
|codex-g51-b2701-s25|codex-g51-b2701-s25|exit=0|
|codex-g51-b2702-s25|codex-g51-b2702-s25|exit=0|
|codex-g51-b2715-s25|codex-g51-b2715-s25|exit=0|
|codex-g54-b3001-s25|codex-g54-b3001-s25|exit=0|
|codex-g56-b3201-s25|codex-g56-b3201-s25|exit=0|
|codex-g56-b3207-s25|codex-g56-b3207-s25|exit=0|
|codex-g56-b3210-s25|codex-g56-b3210-s25|exit=0|
|codex-g56-b3214-s25|codex-g56-b3214-s25|exit=0|
|codex-g63-b3903-s25|codex-g63-b3903-s25|exit=0|
|codex-g63-b3907-s25|codex-g63-b3907-s25|exit=0|
|codex-g70-b4614-s25|codex-g70-b4614-s25|exit=0|
|codex-g71-b4703-s25|codex-g71-b4703-s25|exit=0|
|codex-g80-b5601-s25|codex-g80-b5601-s25|exit=0|
|codex-g91-b6703-s25|codex-g91-b6703-s25|exit=0|
|codex-game-triage126-s25|codex-game-triage126-s25|exit=0|
|codex-grajewo-build-s25|codex-grajewo-build-s25|exit=0|
|codex-kafle-komplet-s25|codex-kafle-komplet-s25|exit=130|
|codex-kafle-ogon-s25|codex-kafle-ogon-s25|exit=0|
|codex-kafle-poprawki-s25|codex-kafle-poprawki-s25|exit=0|
|codex-ktl-eksport-001-s25|codex-ktl-eksport-001-s25|exit=0|
|codex-ktl-eksport-002-s25|codex-ktl-eksport-002-s25|exit=0|
|codex-ktl-eksport-004-s25|codex-ktl-eksport-004-s25|exit=0|
|codex-ktl-eksport-007-s25|codex-ktl-eksport-007-s25|exit=0|
|codex-ktl-eksport-008-s25|codex-ktl-eksport-008-s25|exit=0|
|codex-ktl-eksport-010-s25|codex-ktl-eksport-010-s25|exit=0|
|codex-ktl-eksport-012-s25|codex-ktl-eksport-012-s25|exit=0|
|codex-ktl-eksport-014-s25|codex-ktl-eksport-014-s25|exit=0|
|codex-ktl-eksport-016-s25|codex-ktl-eksport-016-s25|exit=0|
|codex-ktl-eksport-018-s25|codex-ktl-eksport-018-s25|exit=0|
|codex-ktl-eksport-020-s25|codex-ktl-eksport-020-s25|exit=0|
|codex-ktl-eksport-027-s25|codex-ktl-eksport-027-s25|exit=0|
|codex-ktl-eksport-030-s25|codex-ktl-eksport-030-s25|exit=0|
|codex-ktl-eksport-031-s25|codex-ktl-eksport-031-s25|exit=0|
|codex-ktl-eksport-032-s25|codex-ktl-eksport-032-s25|exit=0|
|codex-ktl-eksport-033-s25|codex-ktl-eksport-033-s25|exit=0|
|codex-ktl-eksport-034-s25|codex-ktl-eksport-034-s25|exit=0|
|codex-ktl-eksport-035-s25|codex-ktl-eksport-035-s25|exit=0|
|codex-ktl-eksport-036-s25|codex-ktl-eksport-036-s25|exit=0|
|codex-ktl-eksport-037-s25|codex-ktl-eksport-037-s25|exit=0|
|codex-ktl-eksport-038-s25|codex-ktl-eksport-038-s25|exit=0|
|codex-ktl-eksport-039-s25|codex-ktl-eksport-039-s25|exit=0|
|codex-ktl-eksport-040-s25|codex-ktl-eksport-040-s25|exit=0|
|codex-ktl-eksport-042-s25|codex-ktl-eksport-042-s25|exit=0|
|codex-ktl-luki-naprawa-s25|codex-ktl-luki-naprawa-s25|exit=1|
|codex-ktl-odbior-unity-s25|codex-ktl-odbior-unity-s25|exit=0|
|codex-ktl-profile-drog-s25|codex-ktl-profile-drog-s25|exit=0|
|codex-ktl-q11-las-szwy-s25|codex-ktl-q11-las-szwy-s25|exit=0|
|codex-ktl-q12-obraz-s25|codex-ktl-q12-obraz-s25|exit=0|
|codex-ktl-q13-player-s25|codex-ktl-q13-player-s25|exit=0|
|codex-ktl-q14-knyszyn-s25|codex-ktl-q14-knyszyn-s25|exit=0|
|codex-ktl-q15-ladowanie-s25|codex-ktl-q15-ladowanie-s25|exit=0|
|codex-ktl-q16-zimny-start-s25|codex-ktl-q16-zimny-start-s25|exit=0|
|codex-ktl-q5-19-s25|codex-ktl-q5-19-s25|exit=0|
|codex-odbior-kursow-s25|codex-odbior-kursow-s25|exit=0|
|codex-odbior-nowe-kafle-s25|codex-odbior-nowe-kafle-s25|exit=0|
|codex-oferty-przebudowa-s25|codex-oferty-przebudowa-s25|exit=0|
|codex-petla-fix-01-s25|codex-petla-fix-01-s25|exit=0|
|codex-place-odbioru-s25|codex-place-odbioru-s25|exit=0|
|codex-playmode-ktl-s25|codex-playmode-ktl-s25|exit=0|
|codex-podlasie-produkty91-s25|codex-podlasie-produkty91-s25|exit=0|
|codex-post12-integ-s25|codex-post12-integ-s25|exit=0|
|codex-post12-integ2-s25|codex-post12-integ2-s25|exit=0|
|codex-post12-integ3-s25|codex-post12-integ3-s25|exit=0|
|codex-post12-integ4-s25|codex-post12-integ4-s25|exit=0|
|codex-przeglad-galezi-s25|codex-przeglad-galezi-s25|exit=0|
|codex-publikacja13-s25|codex-publikacja13-s25|exit=0|
|codex-rozwidlenia-znak-s25|codex-rozwidlenia-znak-s25|exit=0|
|codex-siatki-pomiar-s25|codex-siatki-pomiar-s25|exit=0|
|codex-siatki-wspolne-s25|codex-siatki-wspolne-s25|exit=0|
|codex-slepe-pasy-s25|codex-slepe-pasy-s25|exit=0|
|codex-szerokosci-reszta-s25|codex-szerokosci-reszta-s25|exit=0|
|codex-tykocin-obrys-s25|codex-tykocin-obrys-s25|exit=0|
|grok-przeglad-tekstury-s25|grok-przeglad-tekstury-s25|exit=0|
|helium-budynki-na-jezdni-s25|helium-budynki-na-jezdni-s25|exit=0|
|helium-dzialki-szybkosc-s25|helium-dzialki-szybkosc-s25|exit=0|
|helium-kafle-obrazy-s25|helium-kafle-obrazy-s25|exit=0|
|helium-ktl-092-092-s25|helium-ktl-092-092-s25|exit=0|
|helium-ktl-droga-teren-s25|helium-ktl-droga-teren-s25|exit=0|
|helium-przyciecia-kod-s25|helium-przyciecia-kod-s25|exit=0|
|helium-publikacja-przeglad-s25|helium-publikacja-przeglad-s25|exit=0|
|helium-starty-ofert-s25|helium-starty-ofert-s25|exit=0|
|helium-strzalki-pasow-s25|helium-strzalki-pasow-s25|exit=0|
|helium-tor-naczepy-s25|helium-tor-naczepy-s25|exit=0|
|helium-znaki-miejsca-s25|helium-znaki-miejsca-s25|exit=0|
|helium-znaki-naprawa-s25|helium-znaki-naprawa-s25|exit=0|
|mistral-backlog-stan-s25|mistral-backlog-stan-s25|exit=0|
|mistral-domy-na-drodze-s25|mistral-domy-na-drodze-s25|exit=0|
|mistral-limity-tras-s25|mistral-limity-tras-s25|exit=0|
|mistral-place-odbioru-s25|mistral-place-odbioru-s25|exit=0|
|mistral-review-integration2-s25|mistral-review-integration2-s25|exit=0|
|mistral-review-w20-vqa-s25|mistral-review-w20-vqa-s25|exit=0|
|mistral-runnery-net-s25|mistral-runnery-net-s25|exit=0|
|mistral-start-kursu-przeglad-s25|mistral-start-kursu-przeglad-s25|exit=0|
|mistral-szerokosc-poprawki-s25|mistral-szerokosc-poprawki-s25|exit=0|
|mistral-szerokosc-poprawki2-s25|mistral-szerokosc-poprawki2-s25|exit=0|
|mistral-waskie-drogi-pomiar-s25|mistral-waskie-drogi-pomiar-s25|exit=0|
|mistral-zatrzymania-obrazu-s25|mistral-zatrzymania-obrazu-s25|exit=0|
|mistral-zdjecia-kafli-a-s25|mistral-zdjecia-kafli-a-s25|exit=0|
|mistral-zdjecia-kafli-b-s25|mistral-zdjecia-kafli-b-s25|exit=0|
|mistral-zdjecia-kafli-c-s25|mistral-zdjecia-kafli-c-s25|exit=0|
|mistral-znaki-oferty-s25|mistral-znaki-oferty-s25|exit=3|
|mistral-znaki-poprawki-s25|mistral-znaki-poprawki-s25|exit=0|
|opus-przeglad-dzialki-s25|opus-przeglad-dzialki-s25|exit=3|
|studio-integ|codex-odbior-13-s25|exit=0|
|tile-dk65-grajewo-22-s25|tile-dk65-grajewo-22-s25|exit=0|
|tile-dk65-grajewo-23-s25|tile-dk65-grajewo-23-s25|exit=3|
|tile-podlaskie-062-099-r2-s25|tile-podlaskie-062-099-r2-s25|exit=0|
|tile-podlaskie-062-099-s25|tile-podlaskie-062-099-s25|exit=0|
|tile-podlaskie-063-107-r2-s25|tile-podlaskie-063-107-r2-s25|exit=0|
|tile-podlaskie-067-106-r2-s25|tile-podlaskie-067-106-r2-s25|exit=0|
|tile-podlaskie-069-118-s25|tile-podlaskie-069-118-s25|exit=0|
|tile-podlaskie-079-085-r2-s25|tile-podlaskie-079-085-r2-s25|exit=0|
|tile-podlaskie-088-151-s25|tile-podlaskie-088-151-s25|exit=0|
|tile-podlaskie-089-153-s25|tile-podlaskie-089-153-s25|exit=0|
|tile-podlaskie-090-138-s25|tile-podlaskie-090-138-s25|exit=0|
|tile-podlaskie-091-136-s25|tile-podlaskie-091-136-s25|exit=0|
|tile-podlaskie-104-151-r2-s25|tile-podlaskie-104-151-r2-s25|exit=0|

## STATUS
Zakończono pomiar, kontrolę ochrony i czyszczenie. Następna komenda lidera
~~~
git -C C:/kamion-wt/codex-integ-gra-s25 status --short --untracked-files=all
~~~
