using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

/// <summary>
/// Audyt 20.12.2026 (artifacts/codex-audyt-codex-s25/WYNIKI.md, ustalenie 8 / TOP 6): podpory naczepy po rebase'ie
/// początku świata. Kotwice przylgnięcia nóg (TrailerModel.LegContact) są zapamiętywane w układzie światowym;
/// WorldStreamer.Rebase przesuwa ciało fizyczne o offset, więc aktywna kotwica musi dostać ten sam offset
/// (TrailerModel.OffsetWorldAnchors, podpięte w TrailerBody pod FloatingOrigin.Moved). Bez tego cały offset
/// rebase'u wchodzi do sprężyny stycznej i wymusza tarcie graniczne na podporach.
/// Scenariusz couple_uncouple@empty: naczepa od startu stoi na podporach (coupled: false).
/// </summary>
public class LegRebaseTests
{
    readonly Xunit.Abstractions.ITestOutputHelper _log;
    public LegRebaseTests(Xunit.Abstractions.ITestOutputHelper log) => _log = log;

    static SimContext ParkedOnLegs()
    {
        var s = ScenarioRunner.Setup(Suites.Find("couple_uncouple@empty"), new RunOptions());
        var inp = new DriverInput { Brake = 1 };   // ciągnik na hamulcu, naczepa stoi na podporach
        for (int i = 0; i < 2500; i++)              // 25 s: korba opuszcza podpory (crankSpeed 0,05 m/s), potem stoją
        {
            s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, inp, s.Ground);
            ScenarioRunner.StepBodies(s, 0.01);
        }
        return s;
    }

    [Fact]
    public void RebaseMovesStickingLegAnchorsWithTheWorld()
    {
        var offset = new Vec3(2048, 0, -2048);     // typowy offset rebase'u kafla 2048 m (WorldStreamer.Rebase)
        var brake = new DriverInput { Brake = 1 };

        var baseline = ParkedOnLegs();
        Assert.True(baseline.Combo.Trailer.LandingGearLoad > 1000,
            $"podpory mają faktycznie kontakt: LandingGearLoad = {baseline.Combo.Trailer.LandingGearLoad:F1} N");
        Vec3 f0 = baseline.Combo.Trailer.TotalForce;
        Vec3 t0 = baseline.Combo.Trailer.TotalTorque;
        // Tolerancje względem ciężaru naczepy (skala siły), nie względem ~zerowego momentu: przesunięcie o 2048 m
        // wprowadza w obliczeniach world-spaceowych zaokrąglenia rzędu 1e-13 m, czyli ~1e-7 N na styku.
        double w = baseline.Combo.Trailer.Mass * 9.81;
        double fTol = 1e-6 * w + 1e-3;
        double tTol = 1e-6 * w * 2.0 + 1e-3;

        // Wariant z poprawką: kotwice dostają offset razem ze światem, ciało też (jak WorldStreamer.Rebase).
        var fixedRun = ParkedOnLegs();
        fixedRun.Combo.Trailer.OffsetWorldAnchors(offset);
        fixedRun.TrailerBody.Position += offset;
        fixedRun.Combo.Step(0.01, fixedRun.Body.State, fixedRun.TrailerBody.State, brake, fixedRun.Ground);
        Vec3 fFix = fixedRun.Combo.Trailer.TotalForce;
        Vec3 tFix = fixedRun.Combo.Trailer.TotalTorque;
        Assert.True((fFix - f0).Magnitude <= fTol,
            $"siła po rebase z poprawką ma być jak w bazie: {fFix} vs {f0} (diff {(fFix - f0).Magnitude:F6} N, tol {fTol:F4})");
        Assert.True((tFix - t0).Magnitude <= tTol,
            $"moment po rebase z poprawką ma być jak w bazie: {tFix} vs {t0} (diff {(tFix - t0).Magnitude:F6}, tol {tTol:F4})");

        // Wariant sprzed poprawki (regresja dokumentująca błąd): kotwica zostaje w starym świecie.
        var stale = ParkedOnLegs();
        stale.TrailerBody.Position += offset;
        stale.Combo.Step(0.01, stale.Body.State, stale.TrailerBody.State, brake, stale.Ground);
        Vec3 fStale = stale.Combo.Trailer.TotalForce;
        Assert.True((fStale - f0).Magnitude > 100,
            $"bez poprawki offset wchodzi do sprężyny stycznej (tarcie graniczne): diff {(fStale - f0).Magnitude:F1} N");

        _log.WriteLine($"baza: F={f0} T={t0} LandingGearLoad={baseline.Combo.Trailer.LandingGearLoad:F1} N");
        _log.WriteLine($"z poprawką: diffF={(fFix - f0).Magnitude:F6} N, diffT={(tFix - t0).Magnitude:F6} N.m (tol {fTol:F4} N / {tTol:F4} N.m)");
        _log.WriteLine($"bez poprawki: diffF={(fStale - f0).Magnitude:F1} N (tarcie graniczne na podporach)");
    }
}
