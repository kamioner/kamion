# B-185 — nocna podłoga przy wymianie opraw

Gałąź codex-g2-nocna-pula-low-s25. Baza 49e99845a490cd856d6cfcef67fd4998707821a0, pomiar c7c6f2b63, poprawka e8817ab12.

Maksymalna bezwzględna zmiana podłogi w lx na tych samych punktach jezdni w syntetycznej alei, granica ±0,0001 m (WORKING_VALUE), po jednej wymianie.

| Profil | clear przed → po | overcast przed → po |
|---|---|---|
| Low 4 | 0,04952675 → 0 | 0,040846765 → 0 |
| High 16 | 0 → 0 | 0 → 0 |

W game/Assets/_Project/Rendering/Shaders/KamionLampPools.hlsl obie pętle ograniczają radialny fade wagą przed podniesieniem do kwadratu. Waga 0 zostawia tło tak jak pominięcie oprawy w aktywnej puli. Waga 1 zachowuje bazę. Pośrednie wagi mogą obniżyć jasność także poza remisem. StreetLamps bez zmian. Wszystkie 1028 wierszy pule.csv zgodne poza kolumnami podłogi. Maks. zmiana składowej bezpośredniej przy remisie Low 0,00016593933 lx przed i po, High 0.

PowerShell na win-x64, dotnet, próba funkcjonalna offline przeszła. tools/lamp-check/b185-offline.ps1 poprawia pustą tablicę osi w generowanej sondzie, przenosi funkcję HLSL do C# i sprawdza obie pętle, końce zakresu oraz remis. Dowody w before/ i after/ (pule.csv, profil.csv), probe.log, gis.log. Cztery bramki GIS 77/77.

Brak Tractor4x2_TRAKT.prefab w game/Assets. Unity, kompilacja GPU, jazda w grze Win64, VQA i oględziny PNG UNVERIFIED. Lider po zapewnieniu prefabu i zwolnieniu PHONE_RUN powinien porównać bazę i poprawkę w tym samym kadrze WorldC, z identycznym FOV i rozdzielczością. Preset night jest osobny. Potrzebna też seria nocna przy remisie z kontrolą zachmurzenia.

~~~powershell
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-nocna-pula-low
if ($LASTEXITCODE) { throw "Brak slotu" }
try {
  $sha = git rev-parse --short HEAD
  foreach ($tier in 'High','Low') {
    foreach ($light in 'clear','overcast','night') {
      pwsh scripts/visual-qa.ps1 -Scene WorldC -Pc -BuildTarget Win64 -Tier $tier -Lighting $light -OutputDir "artifacts/s25-g2-nocna-pula-low/$sha/$tier-$light"
    }
  }
} finally {
  pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-nocna-pula-low
}
~~~
