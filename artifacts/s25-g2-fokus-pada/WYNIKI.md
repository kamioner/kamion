# B-188 — fokus pada w ustawieniach

Gałąź codex-g2-fokus-pada-s25. Baza c7ffdd4826ddc5b4e5b09bd65ab3626302a5ba0d, pomiar 92f4799e3, poprawka 0268da9e0, PlayMode dbd9ad149, próba playera 74f77c18f946c8f6e56c3763326566b270b16257.

## Wynik

W game/Assets/_Project/UI/Settings/PcSettingsPanel.cs odświeżenie przelicza kierunki po zmianie dostępności. Pomija wyłączone pola i wiersze. Gdy wyłącza się wybrany przycisk, panel szuka najbliższego aktywnego pola w wierszu, następnie pierwszego pola panelu. Respektuje właściciela fokusu i dialog. Regresje w game/Assets/_Project/Tests/PlayMode/SettingsFocusTests.cs i odpowiadającym .meta. Pozostałe zmiany to dowody w artifacts/s25-g2-fokus-pada/.

## Grafika, pomiar .NET

Polecenie pwsh artifacts/s25-g2-fokus-pada/graph.ps1 kompiluje bieżące metody nawigacji z atrapami Selectable i przeszukuje graf od pierwszej regulacji. Porównanie before.txt i after.txt liczy tylko ścieżki przez aktywne pola. Przed poprawką Unity mogło wskazać wyłączony element. Pomiar nie odtwarza fizycznych wejść kontrolera.

| VSync | Edycja | Przed | Po | Pominięte przed → po |
|---|---|---|---|---|
| wył. | brak | 18/18 | 18/18 | 0 → 0 |
| wył. | tak | 19/19 | 19/19 | 0 → 0 |
| wł. | brak | 12/16 | 16/16 | 4 → 0 |
| wł. | tak | 12/17 | 17/17 | 5 → 0 |

Ścieżka w dół od rozdzielczości przez tryb okna i VSync prowadziła do wyłączonego limitu FPS. Po zmianie przechodzi prosto do jakości, dalej do stopki. W prawo od przywrócenia domyślnych są Anuluj i przy zmianach Zastosuj. Po wyłączeniu Zastosuj fokus wraca na Anuluj.

## Próby po zmianie

Unity 6000.3.28f1 PlayMode z celem Win64, 3/3 PASS. Dowody play.log i playmode-20261212-022329.xml. Test wysyła OnMove we wszystkich kierunkach, porównuje z aktywnymi elementami m_Rows. Grafika 18/18 i po włączeniu VSync 17/17, sterowanie 8/8, dźwięk 17/17, rozgrywka 17/17, lusterka 21/21 i po wyłączeniu 16/16. Głośność minimum 18/18, maksimum 17/17. Różnicę w liczbie aktywnych daje Zastosuj. Dialog 2/2 bez wyjścia pod spód, po zachowaniu 17/17 od FirstItem. Anulowanie wraca do przycisku menu. W każdej próbie 0 pominiętych. Stan po Apply odtworzony przez przywrócenie czystych danych i RefreshAll bez zapisu preferencji. Dialog otwarty bez zmiany trybu ekranu. Pełne Apply, cofnięcie trybu i fizyczny pad UNVERIFIED.

GIS 77/77 PASS w 128,15 s (gis.log). git diff --check dla game bez uwag. Sloty zwolnione, brak zmian ProjectSettings i Packages.

## Odbiór lidera

StandaloneWindows64 UNVERIFIED. Budowa testowego playera zakończona kodem 3 przed testami, brak Tractor4x2_TRAKT w DrivingLab (win64.txt, lokalny player-build.log). VQA High clear i overcast przed i po UNVERIFIED z powodu braku tego prefabu. Brak PNG. Po integracji w projekcie z prefabem sprawdzić PHONE_RUN, następnie wykonać w PowerShell z katalogu repozytorium.

~~~powershell
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-fokus-pada
if ($LASTEXITCODE -eq 0) {
    try {
        . ./scripts/env.ps1
        Invoke-UnityBatch -BuildTarget Win64 -NoQuit -LogFile "$LogsDir/focus-player.log" -Arguments @('-runTests','-testPlatform','StandaloneWindows64','-testResults',"$ArtifactsDir/focus-player.xml",'-testFilter','SettingsFocusTests')
    } finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-fokus-pada }
}
~~~

Powtórzyć VQA dla obu wersji i pogód w identycznym kadrze. Padem przejść VSync → jakość → stopka, zastosować zmianę, sprawdzić Anuluj i oba wyjścia dialogu.
