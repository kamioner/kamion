# g23-glify-s25 · B-625 · Wykryć utratę polskich znaków w nazwach miejscowości po zmianie fontu

Fala 23 · M (WORKING_VALUE). Cel gracza — Odczytać nazwy miejscowości z polskimi znakami w obu wyglądach.
Start od bf34e0957. Bez zależności od innych kart fali.
D105 · Dyspozytornia domyślna i List przewozowy alternatywny. Jeden ViewModel, wspólny widok, zasoby z rejestru skórek.

## Zakres
Tylko odczyt względem game/Assets/_Project — `UI/UiFonts.cs`, `UI/Skins/SkinCatalog.cs`, `Tests/PlayMode/SkinSwitchTests.cs`.
Przełącz SkinCatalog.Select w pamięci dysp → list → dysp. Na tych samych etykietach sprawdź font wynikający ze stylu po podpięciu panelu oraz UiFonts.Default i Strong. Użyj nazw Łódź, Białystok, Żółkiewka i pełnego zestawu ąćęłńóśźż w obu wielkościach. Sprawdź obecność glifów w wybranym zasobie przed fallbackiem i tekst po przełączeniu. Przywróć wybór w finally.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave23B625Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave23B625Tests.cs.meta`

## Odbiór
Wskaż skórkę, faktyczny font, nazwę i U+ każdego brakującego znaku. Symulowana utrata Ł w predykacie dostępności ma dać U+0141. Nie zastępuj rzeczywistej kontroli fontów samym porównaniem napisów. Dołącz zrzuty etykiet obu skórek i obejrzyj je.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-glify-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-glify-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-625 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-glify-s25/WYNIKI.md.
