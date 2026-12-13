# B-087 · Rozdzielenie świecących okien wieżowca Andersa

M (WORKING_VALUE) · Shader nocy · `codex-g8-okna-noca-s25` · [Backlog B-087](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/KamionNightWindows.hlsl`
- `game/Assets/_Project/Tests/EditMode/NightWindowTests.cs`

## Punkt wyjścia

`game/Assets/_Project/Rendering/Runtime/Sky/NightWindows.cs`. Przeczytaj także źródła z wiersza B-087.

Odtwórz pasy światła na kondygnacjach z kabiny nocą. Sprawdź identyfikatory okien i próbkowanie atlasu z bliska i z daleka. Przy potwierdzeniu popraw dobór świecących pól w shaderze, zachowując istniejący zegar, udział biur i dzienny wygląd.

## Odbiór

Porównaj maskę zapalonych okien na tej samej kondygnacji przed i po oraz przy powrocie kamery na Low i High. Zmierz długość najdłuższego ciągłego pasa. Żaden ciemny odstęp z atlasu nie świeci, wzór jest stabilny przy ruchu. Bez zmian opraw ulicznych.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-okna-noca-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-okna-noca-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
