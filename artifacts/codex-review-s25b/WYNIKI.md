# Wyniki recenzji s25b

- Przejrzano 33 scalenia między `97c36fae0` a `f968ed908`. Wynik to **2 ważne i 2 drobne**. Szczegóły, linie kodu i propozycje poprawek są w [REVIEW.md](REVIEW.md).
- Najważniejsze są kontakt roślin z terenem po przełączeniu LOD oraz dodatkowe zakazy w syntetycznym grafie KRTG. W próbach zmierzono **0,60 m** różnicy między 1 m a grubszym LOD terenu oraz **2 oczekiwane → 4 zapisane** zakazy. Dalsze reprodukcje dotyczą kolejności docelowych dojazdów i pustego pasa bocznego krótkiego mostu. [Skrypt](probe.py) · [Log](probe.txt)
- **152/152 PASS** w pierwszym zestawie i **164/164 PASS** w dodatkowych regresjach. Cztery obowiązkowe zestawy budżetowe mają **62/62 PASS** w osobnym powtórzeniu. [Testy](pytest.txt) · [Integracja](pytest-integracja.txt) · [Budżety](pytest-budzet.txt)
- Zmiany na gałęzi `codex-review-s25b` obejmują `STATUS.md`, dokumenty oraz dowody w `artifacts/codex-review-s25b/`.
- Przejrzano archiwalne High clear/overcast i podgląd geometrii mostu. Aktualny visual QA, odczyt telemetrii, kompilacja C#/HLSL, Unity i regeneracja pełnych kafli nie były wykonywane. [Osadzenie](archiwum-osadzenie.png) · [Tykocin](archiwum-tykocin.png)
- Następny krok lidera to odtworzyć `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-s25b/probe.py`, potem potwierdzić kontakt roślin na przejściach LOD po udostępnieniu Unity i danych fali.
