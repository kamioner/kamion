# Odbiór pętli do buildu #13 — NIE

Gałąź codex-petla-odbior2-s25, przegląd 2895cdad30. Włączono main do e3d5de7b13. Brakuje potwierdzenia dwóch pełnych przejazdów fizycznych i zielonych pełnych zestawów. Wyniki Unity pochodzą z przebiegów przed aktualizacją main, w tym ostatni filtr po poprawce granicy kafla. Po scaleniu powtórzono .NET Loop.

## Kryteria

- TAK dla księgi. V1 i v2 są odczytywane, zapis bez porzuceń pozostaje v2. Status 2 wymaga v3. Testy obejmują odrzucenie go w v2.
- TAK dla porzucenia. Usunięto drugi zapis pozycji po zatwierdzeniu księgi, który mógł zatrzymać sprzątanie manifestu. Recovery rozpoznaje porzucenie również ze starszym checkpointem. Test obejmuje oba stany pliku, bez fizycznego odcięcia zasilania.
- TAK dla zapłaty i naczepy. Ponowne potwierdzenie rampy nie zwiększa salda. Porzucony wpis nie daje wypłaty. TryConfirm porównuje identyfikator z Begin, przypadek A/B pokrywa InvalidChoiceDoesNotWrite.
- TAK dla pięciu tras z pustą naczepą i planowaniem wg masy po załadunku. Sprawdzono dw669-palety, jezewo-materialy, jezewo-powrot, etap2-tam i etap2-powrot oddzielnie. Jednoczesna dostępność w świecie UNVERIFIED.
- TAK dla dwóch kursów w jednej sesji PlayMode. Petla08 przechodzi od dyspozytorni przez symulowane pozycje GPS do rampy i odczytu dwóch pokwitowań z dysku. NIE dla odbioru dwóch pełnych jazd po drogach na fizyce.
- TAK dla porzucenia w AwaitingCoupling, Driving i AtDock bez zmiany salda, ochrony aktywnego kursu przed „Wyczyść trasę” oraz zwykłego GPS.
- TAK dla zapisu i odczytu stanu przez Recovery.Inspect na profilu testowym. Zapis między przekroczeniem granicy a aktualizacją GPS zachowuje ostatni spójny punkt. Trzy błędy w 033556, zero w 033702. Pełne wznowienie po ponownym uruchomieniu gracza UNVERIFIED.
- TAK dla resetu Gross40t w DrivingLab i powrotu do menu Boot po regeneracji sceny. Lokalna scena i zastane pliki .meta nie wchodzą do commitu.
- Obejrzano ui.jpg i qa.jpg z PNG. Obie skórki pokazują potwierdzenie i anulowanie, kwotę wypłaty i saldo. Długi identyfikator dominuje w małym pokwitowaniu. Kadry UI są izolowane na białym tle z danymi testowymi. Na placu High clear i overcast bez widocznej zmiany położenia zestawu między seriami.

## Dowody w katalogu raportu

XML 021637 → 030230, Win64. EditMode 2969/3182 → 3018/3182, błędy 23 → 2, pominięto 162. PlayMode 662/760 → 707/761, błędy 43 → 3, nierozstrzygnięte 5 → 3, pominięto 48. Zmieniono też dane i odtworzono scenę, więc różnica nie mierzy wyłącznie poprawki kodu.
EditMode nadal zgłasza AssemblyFlagCoversCurrentRoadFrontsWithoutOverridingAuthoredMaterials i ImportedHeroLandmarksKeepTheirLodAndShadowPolicies. PlayMode zgłasza ForestSceneLodsKeepOnePlacementPerTrunk i RepeatedTurnaroundsReleaseGeometry. Trzeci błąd OfferStatusAndOrdinaryButtonAcrossRescans po korekcie B221 przeszedł w filtrze 033702 (61/61). Nierozstrzygnięte WorldC_LaneClearance, Dw678, Knyszyn.
GIS 77/77 (gis.txt), Loop 50/50 (loop-final.txt), Nav 11/11 (nav.txt). PNG w przed-*, po-*, dysp-* i list-*.

Zmiany obejmują DeliveryLedger, DeliveryResumeAdapter, NavStreamFollower, NavTrip, testy ActiveCargoMap, B221Wave3, DrivingLabScene, NavTrip, Petla03, Petla08, PetlaRepair oraz STATUS.md i raport.
Lider powinien powtórzyć pełny zestaw po odtworzeniu zasobów świata na zintegrowanej gałęzi, wyjaśnić pozostałe błędy i przejechać dwa kursy z wczytaniem w połowie na osobnym profilu przed zatwierdzeniem #13.
