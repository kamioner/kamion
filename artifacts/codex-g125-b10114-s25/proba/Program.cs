using System;
using System.Collections.Generic;
using Game.Gameplay;
using E = Game.Gameplay.HandballGoalieBond.EventKind;
using K = Game.Gameplay.HandballGoalieBond.KitEvent;
using M = Game.Gameplay.HandballGoalieBond.ManifestEntry;
using O = Game.Gameplay.HandballGoalieBond.Outcome;
using S = Game.Gameplay.HandballGoalieBond.KitSettlement;
using HB = Game.Gameplay.HandballGoalieBond;

// Offline probe mirroring Game.Tests.EditMode.B10114Tests (fictional scenario data, WORKING_VALUE).
internal static class Program
{
    private static int _assertions;

    private static void Eq<T>(T expected, T actual, string what)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("FAIL " + what + ": expected " + expected + ", got " + actual);
    }

    private static void True(bool condition, string what)
    {
        _assertions++;
        if (!condition)
            throw new Exception("FAIL " + what);
    }

    private static void Null(object value, string what)
    {
        _assertions++;
        if (value != null)
            throw new Exception("FAIL " + what + ": expected null");
    }

    private static M[] Manifest() => new[]
    {
        new M("KOM-BRAM-UNI", 40000L),
        new M("KOM-BRAM-PRO", 75000L),
        new M("KOM-BRAM-JUN", 25000L)
    };

    private static K Issue(string id, string kitId, string modelId, long minute) =>
        new K(E.Issue, id, kitId, modelId, minute, 0L);

    private static K Return(string id, string kitId, long minute, long damageGrosze) =>
        new K(E.Return, id, kitId, null, minute, damageGrosze);

    private static K[] TypicalEvents() => new[]
    {
        Issue("w3", "KB-003", "KOM-BRAM-PRO", 20L),
        Return("z1", "KB-001", 90L, 8000L),
        Issue("w1", "KB-001", "KOM-BRAM-PRO", 10L),
        Return("z2", "KB-002", 180L, 0L),
        Issue("w2", "KB-002", "KOM-BRAM-UNI", 15L),
        Issue("w4", "KB-004", "KOM-BRAM-JUN", 200L),
        Return("z3", "KB-003", 200L, 12000L)
    };

    private static int Main()
    {
        const CargoFit.Feature pallets = CargoFit.Feature.Pallets;

        // 1. Typical scenario, exact result (WORKING_VALUE).
        {
            var r = HB.Evaluate(pallets, 180L, Manifest(), TypicalEvents());
            Eq(CargoFit.Verdict.Compatible, r.FitStatus, "typical.fit");
            Eq(O.Settled, r.Status, "typical.status");
            Null(r.Error, "typical.error");
            True(r.Output != null, "typical.output");
            var rep = r.Output;
            Eq(180L, rep.SettleMinute, "typical.settle");
            Eq(3, rep.Kits.Count, "typical.kits");
            Eq(3L, rep.TotalIssued, "typical.issued");
            Eq(2L, rep.TotalReturned, "typical.returned");
            Eq(190000L, rep.TotalDepositGrosze, "typical.deposit");
            Eq(107000L, rep.TotalReleasedGrosze, "typical.released");
            Eq(75000L, rep.TotalRetainedGrosze, "typical.retained");
            Eq(8000L, rep.TotalWithheldGrosze, "typical.withheld");
            True(rep.SumConserved, "typical.sum");
            Eq(5L, rep.EventsApplied, "typical.applied");
            Eq(2L, rep.EventsIgnored, "typical.ignored");

            S kb1 = rep.Kits[0];
            Eq("KB-001", kb1.KitId, "kb1.id");
            Eq("KOM-BRAM-PRO", kb1.ModelId, "kb1.model");
            Eq(75000L, kb1.DepositGrosze, "kb1.deposit");
            True(kb1.Returned, "kb1.returned");
            Eq(90L, kb1.ReturnMinute.Value, "kb1.retMin");
            Eq("z1", kb1.ReturnEventId, "kb1.retEvent");
            Eq(8000L, kb1.DamageGrosze, "kb1.damage");
            Eq(8000L, kb1.WithheldGrosze, "kb1.withheld");
            Eq(67000L, kb1.ReleasedGrosze, "kb1.released");
            Eq(0L, kb1.RetainedGrosze, "kb1.retained");

            S kb2 = rep.Kits[1];
            Eq("KB-002", kb2.KitId, "kb2.id");
            Eq(40000L, kb2.DepositGrosze, "kb2.deposit");
            True(kb2.Returned, "kb2.returned");
            Eq(180L, kb2.ReturnMinute.Value, "kb2.retMin");
            Eq("z2", kb2.ReturnEventId, "kb2.retEvent");
            Eq(0L, kb2.WithheldGrosze, "kb2.withheld");
            Eq(40000L, kb2.ReleasedGrosze, "kb2.released");
            Eq(0L, kb2.RetainedGrosze, "kb2.retained");

            S kb3 = rep.Kits[2];
            Eq("KB-003", kb3.KitId, "kb3.id");
            Eq(75000L, kb3.DepositGrosze, "kb3.deposit");
            True(!kb3.Returned, "kb3.notReturned");
            Null(kb3.ReturnMinute, "kb3.retMin");
            Null(kb3.ReturnEventId, "kb3.retEvent");
            Eq(0L, kb3.WithheldGrosze, "kb3.withheld");
            Eq(0L, kb3.ReleasedGrosze, "kb3.released");
            Eq(75000L, kb3.RetainedGrosze, "kb3.retained");
        }

        // 2. Boundary: damage cost exceeds a single kit's deposit — withholding clamped (WORKING_VALUE).
        {
            var manifest = new[] { new M("KOM-UNI", 50000L), new M("KOM-BRAM", 60000L) };
            var events = new[]
            {
                Issue("w1", "KB-1", "KOM-UNI", 5L),
                Issue("w2", "KB-2", "KOM-BRAM", 6L),
                Return("z1", "KB-1", 100L, 120000L),
                Return("z2", "KB-2", 100L, long.MaxValue)
            };
            var r = HB.Evaluate(pallets, 100L, manifest, events);
            Eq(O.Settled, r.Status, "edge.status");
            var rep = r.Output;
            Eq(2, rep.Kits.Count, "edge.kits");
            Eq(120000L, rep.Kits[0].DamageGrosze, "edge.kb1.damage");
            Eq(50000L, rep.Kits[0].WithheldGrosze, "edge.kb1.withheld");
            Eq(0L, rep.Kits[0].ReleasedGrosze, "edge.kb1.released");
            Eq(0L, rep.Kits[0].RetainedGrosze, "edge.kb1.retained");
            Eq(60000L, rep.Kits[1].WithheldGrosze, "edge.kb2.withheld");
            Eq(0L, rep.Kits[1].ReleasedGrosze, "edge.kb2.released");
            Eq(110000L, rep.TotalDepositGrosze, "edge.deposit");
            Eq(0L, rep.TotalReleasedGrosze, "edge.released");
            Eq(0L, rep.TotalRetainedGrosze, "edge.retained");
            Eq(110000L, rep.TotalWithheldGrosze, "edge.withheld");
            True(rep.SumConserved, "edge.sum");
        }

        // 3. Settlement window is inclusive of the settle minute; later events ignored.
        {
            var manifest = new[] { new M("KOM-BRAM-UNI", 30000L) };
            var events = new[]
            {
                Return("z-late", "KB-1", 61L, 7000L),
                Issue("w2", "KB-2", "KOM-BRAM-UNI", 61L),
                Issue("w1", "KB-1", "KOM-BRAM-UNI", 60L),
                Return("z1", "KB-1", 60L, 1000L)
            };
            var r = HB.Evaluate(pallets, 60L, manifest, events);
            Eq(O.Settled, r.Status, "window.status");
            var rep = r.Output;
            Eq(1, rep.Kits.Count, "window.kits");
            Eq(1L, rep.TotalIssued, "window.issued");
            Eq(1L, rep.TotalReturned, "window.returned");
            Eq(30000L, rep.TotalDepositGrosze, "window.deposit");
            Eq(1000L, rep.TotalWithheldGrosze, "window.withheld");
            Eq(29000L, rep.TotalReleasedGrosze, "window.released");
            Eq(0L, rep.TotalRetainedGrosze, "window.retained");
            True(rep.SumConserved, "window.sum");
            Eq(2L, rep.EventsApplied, "window.applied");
            Eq(2L, rep.EventsIgnored, "window.ignored");
            Eq(60L, rep.Kits[0].ReturnMinute.Value, "window.retMin");
        }

        // 4. Three CargoFit verdicts run before data validation.
        {
            var unknownNull = HB.Evaluate(null, 10L, null, null);
            Eq(CargoFit.Verdict.Unknown, unknownNull.FitStatus, "fit.null.fit");
            Eq(O.FitBlocked, unknownNull.Status, "fit.null.status");
            Eq(0, unknownNull.MissingFeatures.Count, "fit.null.missing");
            Null(unknownNull.Output, "fit.null.output");

            var unknownFlag = HB.Evaluate((CargoFit.Feature)8, 10L, null, null);
            Eq(CargoFit.Verdict.Unknown, unknownFlag.FitStatus, "fit.flag8.fit");
            Eq(O.FitBlocked, unknownFlag.Status, "fit.flag8.status");
            Null(unknownFlag.Output, "fit.flag8.output");

            var none = HB.Evaluate(CargoFit.Feature.None, 10L, null, null);
            Eq(CargoFit.Verdict.Incompatible, none.FitStatus, "fit.none.fit");
            Eq(O.FitBlocked, none.Status, "fit.none.status");
            Eq(1, none.MissingFeatures.Count, "fit.none.missingCount");
            Eq(CargoFit.Feature.Pallets, none.MissingFeatures[0], "fit.none.missing");
            Null(none.Output, "fit.none.output");

            var refrigeration = HB.Evaluate(CargoFit.Feature.Refrigeration, 10L, null, null);
            Eq(CargoFit.Verdict.Incompatible, refrigeration.FitStatus, "fit.fridge.fit");
            Eq(O.FitBlocked, refrigeration.Status, "fit.fridge.status");
            Eq(CargoFit.Feature.Pallets, refrigeration.MissingFeatures[0], "fit.fridge.missing");
            Null(refrigeration.Output, "fit.fridge.output");

            var compatible = HB.Evaluate(pallets | CargoFit.Feature.Refrigeration, 10L,
                new M[0], new K[0]);
            Eq(CargoFit.Verdict.Compatible, compatible.FitStatus, "fit.ok.fit");
            Eq(O.Settled, compatible.Status, "fit.ok.status");
            True(compatible.Output != null, "fit.ok.output");
            Eq(0, compatible.Output.Kits.Count, "fit.ok.kits");
            Eq(0L, compatible.Output.TotalDepositGrosze, "fit.ok.deposit");
            True(compatible.Output.SumConserved, "fit.ok.sum");
        }

        // 5. Invalid data: IDs, references, ranges, duplicates, overflow (WORKING_VALUE).
        {
            var manifest = Manifest();
            var okEvents = new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L) };
            var invalidCases = new List<HB.Result>
            {
                HB.Evaluate(pallets, -1L, manifest, okEvents),
                HB.Evaluate(pallets, 10L, null, okEvents),
                HB.Evaluate(pallets, 10L, manifest, null),
                HB.Evaluate(pallets, 10L, new[] { new M(null, 100L) }, okEvents),
                HB.Evaluate(pallets, 10L, new[] { new M(" ", 100L) }, okEvents),
                HB.Evaluate(pallets, 10L, new[] { new M("KOM-X ", 100L) }, okEvents),
                HB.Evaluate(pallets, 10L, new[] { new M("KOM-BRAM-UNI", 100L), new M("KOM-BRAM-UNI", 200L) }, okEvents),
                HB.Evaluate(pallets, 10L, new[] { new M("KOM-ZERO", 0L) }, okEvents),
                HB.Evaluate(pallets, 10L, new[] { new M("KOM-NEG", -5L) }, okEvents),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("", "KB-1", "KOM-BRAM-PRO", 10L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("w1 ", "KB-1", "KOM-BRAM-PRO", 10L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { okEvents[0], okEvents[0] }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("w1", null, "KOM-BRAM-PRO", 10L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", -1L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { new K((E)99, "w1", "KB-1", "KOM-BRAM-PRO", 10L, 0L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAK", 10L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L), Issue("w2", "KB-1", "KOM-BRAM-UNI", 20L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Return("z1", "KB-999", 20L, 0L) }),
                HB.Evaluate(pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L), Return("z1", "KB-1", 20L, -1L) }),
                HB.Evaluate(pallets, 100L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 50L), Return("z1", "KB-1", 40L, 0L) }),
                HB.Evaluate(pallets, 100L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L), Return("z1", "KB-1", 20L, 0L), Return("z2", "KB-1", 30L, 0L) }),
                HB.Evaluate(pallets, 100L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 200L), Return("z1", "KB-1", 50L, 0L) }),
                HB.Evaluate(pallets, 10L, new[] { new M("A", long.MaxValue), new M("B", long.MaxValue) },
                    new[] { Issue("w1", "KB-1", "A", 1L), Issue("w2", "KB-2", "B", 2L) })
            };
            for (int i = 0; i < invalidCases.Count; i++)
            {
                var invalid = invalidCases[i];
                Eq(CargoFit.Verdict.Compatible, invalid.FitStatus, "invalid[" + i + "].fit");
                Eq(O.InvalidData, invalid.Status, "invalid[" + i + "].status");
                True(!string.IsNullOrEmpty(invalid.Error), "invalid[" + i + "].error");
                Null(invalid.Output, "invalid[" + i + "].output");
            }
        }

        // 6. Sum conserved per kit and in total (WORKING_VALUE).
        {
            var events = new[]
            {
                Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L),
                Issue("w2", "KB-2", "KOM-BRAM-UNI", 12L),
                Issue("w3", "KB-3", "KOM-BRAM-JUN", 14L),
                Return("z1", "KB-1", 80L, 5000L),
                Return("z2", "KB-2", 170L, 999999L)
            };
            var r = HB.Evaluate(pallets, 180L, Manifest(), events);
            Eq(O.Settled, r.Status, "sum.status");
            var rep = r.Output;
            long released = 0L, retained = 0L, withheld = 0L, deposit = 0L;
            foreach (S kit in rep.Kits)
            {
                Eq(kit.DepositGrosze, kit.ReleasedGrosze + kit.RetainedGrosze + kit.WithheldGrosze,
                    "sum.perKit." + kit.KitId);
                if (kit.Returned)
                {
                    True(kit.WithheldGrosze <= kit.DepositGrosze, "sum.clamp." + kit.KitId);
                    Eq(kit.DepositGrosze - kit.WithheldGrosze, kit.ReleasedGrosze, "sum.rel." + kit.KitId);
                }
                else
                {
                    Eq(kit.DepositGrosze, kit.RetainedGrosze, "sum.ret." + kit.KitId);
                }
                released += kit.ReleasedGrosze;
                retained += kit.RetainedGrosze;
                withheld += kit.WithheldGrosze;
                deposit += kit.DepositGrosze;
            }
            Eq(deposit, rep.TotalDepositGrosze, "sum.deposit");
            Eq(released, rep.TotalReleasedGrosze, "sum.released");
            Eq(retained, rep.TotalRetainedGrosze, "sum.retained");
            Eq(withheld, rep.TotalWithheldGrosze, "sum.withheld");
            Eq(rep.TotalDepositGrosze, rep.TotalReleasedGrosze + rep.TotalRetainedGrosze + rep.TotalWithheldGrosze, "sum.total");
            True(rep.SumConserved, "sum.flag");
        }

        // 7. Repeated calls deterministic; inputs not mutated (WORKING_VALUE).
        {
            var manifest = Manifest();
            var events = TypicalEvents();
            var originalManifest = (M[])manifest.Clone();
            var originalEvents = (K[])events.Clone();

            var first = HB.Evaluate(pallets, 180L, manifest, events);
            var second = HB.Evaluate(pallets, 180L, manifest, events);
            Eq(O.Settled, first.Status, "rep.status1");
            Eq(O.Settled, second.Status, "rep.status2");
            Eq(first.Output.Kits.Count, second.Output.Kits.Count, "rep.kits");
            for (int i = 0; i < first.Output.Kits.Count; i++)
            {
                Eq(first.Output.Kits[i].KitId, second.Output.Kits[i].KitId, "rep.kit[" + i + "].id");
                Eq(first.Output.Kits[i].ReleasedGrosze, second.Output.Kits[i].ReleasedGrosze, "rep.kit[" + i + "].rel");
                Eq(first.Output.Kits[i].RetainedGrosze, second.Output.Kits[i].RetainedGrosze, "rep.kit[" + i + "].ret");
                Eq(first.Output.Kits[i].WithheldGrosze, second.Output.Kits[i].WithheldGrosze, "rep.kit[" + i + "].wh");
            }
            Eq(first.Output.TotalDepositGrosze, second.Output.TotalDepositGrosze, "rep.deposit");
            Eq(first.Output.TotalReleasedGrosze, second.Output.TotalReleasedGrosze, "rep.released");
            Eq(first.Output.TotalRetainedGrosze, second.Output.TotalRetainedGrosze, "rep.retained");
            Eq(first.Output.TotalWithheldGrosze, second.Output.TotalWithheldGrosze, "rep.withheld");
            Eq(first.Output.SumConserved, second.Output.SumConserved, "rep.sum");
            Eq(first.Output.EventsApplied, second.Output.EventsApplied, "rep.applied");
            Eq(first.Output.EventsIgnored, second.Output.EventsIgnored, "rep.ignored");
            for (int i = 0; i < originalManifest.Length; i++)
            {
                Eq(originalManifest[i].ModelId, manifest[i].ModelId, "rep.manifest[" + i + "].id");
                Eq(originalManifest[i].DepositGrosze, manifest[i].DepositGrosze, "rep.manifest[" + i + "].dep");
            }
            for (int i = 0; i < originalEvents.Length; i++)
            {
                Eq(originalEvents[i].Id, events[i].Id, "rep.events[" + i + "].id");
                Eq(originalEvents[i].KitId, events[i].KitId, "rep.events[" + i + "].kit");
                Eq(originalEvents[i].Minute, events[i].Minute, "rep.events[" + i + "].min");
                Eq(originalEvents[i].DamageGrosze, events[i].DamageGrosze, "rep.events[" + i + "].dmg");
            }
        }

        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
