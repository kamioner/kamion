# Fala 26 · 15.12.2026 · codex-game-triage26-s25

Obowiązuje polecenie z 22:25: `docs/owner/BACKLOG-S26.md`, baza `24702b62f`. Pokrycie kartami tej fali: 0/30 → 12/30, pozostaje 18. To plan, nie wdrożenie. Zmiany: 12 plików `zadania/*.md` wymienionych niżej, ten raport i główny `STATUS.md`.

## Kolejność przy ograniczonych slotach

Wszystkie zadania startują z bazy lub jej potomka w osobnych worktree. Nie ma zależności między kartami. Moduły wymienione poniżej są już w bazie i pozostają tylko do odczytu.

| Priorytet | Karta | Zależność i odbiór |
|---|---|---|
| 1 | B-701 `plac.md` | DeliveryRecovery i DeliveryFlow: restart bez drugiego przyjęcia |
| 1 | B-702 `brama.md` | CompanyDirectory i UnloadGate: poprawny cel mimo pomyłki |
| 1 | B-703 `dok.md` | DockEnvelope, UnloadGate i DeliveryFlow: ponowienie bez utraty ID |
| 2 | B-704 `polnoc.md` | CompanyDaySeries i CashReconciliation: granica zamkniętego dnia |
| 2 | B-705 `wynik.md` | FuelLedger i DeliveryReceipt: historyczny wynik PLN |
| 2 | B-706 `oferty.md` | CustomerOffers i DeliveryReceipt: filtr po trzeciej wypłacie, bez B-705 |
| 3 | B-708 `zator.md` | BayQueue i FollowingController: makieta PlayMode, D103 |
| 3 | B-722 `szablon.md` | SkinCatalog: diagnostyka PlayMode z referencją Game.UI, D105 |
| 3 | B-723 `pedal.md` | WheelAxisMath i AxisCalibrator: EditMode bez sprzętu |
| Równolegle bez Unity | B-715 `powrot.md` | TileSaveMap przez projekt .NET (lokalny SDK 10.0.404); EditMode nie referencjonuje TileLab. D104 bez migracji |
| Równolegle bez Unity | B-729 `archiwum.md` | Format postbuild-windows.py: pełny hash danych zamiast sumy launchera |
| Równolegle bez Unity | B-730 `zrodla.md` | Manifesty build_region.py: preflight bez budowania świata |

D102: sześć adapterów z testami EditMode. Lider łączy je później z grą, nie zleca równoległych zmian wspólnych ekranów ani zapisu. B-708, 722 i 723 dodają wyłącznie testy. D106: obie kontrole PowerShell można wykonać na fiksturach bez HDD. B-728 wymaga rzeczywistej kontroli po restarcie i pozostaje poza falą.

## Kontrola przydziału

Nagłówki porównano z pełnymi tytułami S26. Z wierszy „Tylko odczyt” sprawdzono 28 odwołań: 0 braków. Listy zapisu: 36 różnych nowych ścieżek z meta, 0 przecięć z odczytem. Szukanie nazw plików bez rozróżniania wielkości liter w 722 wcześniejszych kartach `artifacts/*/zadania/*.md` dało 0 trafień, w tym w 25 kartach ruchu AI i 20 KTL. Każda karta ma własny katalog dowodów. Wspólny STATUS.md wymaga zebrania dopisków przy scalaniu.

W tej bazie brak katalogu `artifacts/codex-ui-skorki-s25/zadania` i osobnego zestawu kart kierownic. Porównanie z nieobecnymi kartami: UNVERIFIED. B-722 i B-723 zapisują tylko Wave26B722Tests.cs w PlayMode i Wave26B723Tests.cs w EditMode z meta, poza UI i Input. Lider może porównać te nazwy z lokalnymi rezerwacjami przed przydziałem.

Nieprzydzielone: B-707, B-709–714, B-716–721, B-724–728. Tylko dokumenty, bez zmian gry i danych, Unity, visual-qa oraz testów GIS. Bez kopiowania poza worktree. Po integracji odczytaj kolejkę: `Get-ChildItem artifacts/codex-game-triage26-s25/zadania/*.md | ForEach-Object { Get-Content $_ -First 1 }`.
