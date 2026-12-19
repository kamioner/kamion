using System;
using System.Collections.Generic;
using Game.Gameplay;
using Dock = Game.Gameplay.DairyHaulDock;
using Ramp = Game.Gameplay.DairyHaulDock.Ramp;
using Window = Game.Gameplay.DairyHaulDock.Window;
using Blockade = Game.Gameplay.DairyHaulDock.Blockade;
using Outcome = Game.Gameplay.DairyHaulDock.Outcome;
using Feature = Game.Gameplay.CargoFit.Feature;

// Offline probe mirroring Game.Tests.EditMode.B8705Tests (fictional scenario data, WORKING_VALUE).
internal static class Program
{
    private static int _assertions;

    private static void Eq<T>(T expected, T actual, string what)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("FAIL " + what + ": expected " + expected + ", got " + actual);
    }

    private static Ramp MkRamp(string id, long open, long close, params Blockade[] blocks)
        => new Ramp(id, new Window(open, close), blocks);

    private static int Main()
    {
        const Feature both = Feature.Pallets | Feature.Refrigeration;

        // 1. Typical: earliest window across ramps; overlapping blockades merged.
        var r1 = MkRamp("R1", 360, 720,
            new Blockade("B2", 420, 470),
            new Blockade("B1", 400, 430),
            new Blockade("B3", 600, 640));
        var r2 = MkRamp("R2", 300, 500);
        var typical = Dock.Find(both, 390, 40, new[] { r1, r2 });
        Eq(Outcome.Found, typical.Status, "typical status");
        Eq(true, typical.Slot.HasValue, "typical slot present");
        Eq("R2", typical.Slot.Value.RampId, "typical ramp");
        Eq(390L, typical.Slot.Value.Start, "typical start");
        Eq(430L, typical.Slot.Value.End, "typical end");
        var onlyR1 = Dock.Find(both, 390, 40, new[] { r1 });
        Eq(Outcome.Found, onlyR1.Status, "r1 status");
        Eq("R1", onlyR1.Slot.Value.RampId, "r1 ramp");
        Eq(470L, onlyR1.Slot.Value.Start, "r1 start after merged blockade");
        Eq(510L, onlyR1.Slot.Value.End, "r1 end");

        // 2. Boundary: service ends exactly at blockade start.
        var boundaryBlock = Dock.Find(both, 10, 40, new[] { MkRamp("A", 0, 100, new Blockade("B", 50, 80)) });
        Eq(Outcome.Found, boundaryBlock.Status, "boundary blockade status");
        Eq(10L, boundaryBlock.Slot.Value.Start, "boundary blockade start");
        Eq(50L, boundaryBlock.Slot.Value.End, "boundary blockade end == block start");

        // 3. Boundary: service ends exactly at window close.
        var boundaryClose = Dock.Find(both, 60, 40, new[] { MkRamp("A", 0, 100, new Blockade("B", 20, 50)) });
        Eq(Outcome.Found, boundaryClose.Status, "boundary close status");
        Eq(60L, boundaryClose.Slot.Value.Start, "boundary close start");
        Eq(100L, boundaryClose.Slot.Value.End, "boundary close end == window close");

        // 4. Ordinal tie break on equal start.
        var tie = Dock.Find(both, 10, 30, new[] { MkRamp("b", 0, 200), MkRamp("A", 0, 200) });
        Eq(Outcome.Found, tie.Status, "tie status");
        Eq("A", tie.Slot.Value.RampId, "tie ordinal winner");
        Eq(10L, tie.Slot.Value.Start, "tie start");
        Eq(40L, tie.Slot.Value.End, "tie end");

        // 5. CargoFit verdicts precede validation; no slot for Unknown/Incompatible.
        var unknownNull = Dock.Find(null, -1, -1, null);
        Eq(Outcome.Unknown, unknownNull.Status, "unknown null declared");
        Eq(false, unknownNull.Slot.HasValue, "unknown null no slot");
        Eq(Outcome.Unknown, Dock.Find((Feature)8, -1, -1, null).Status, "unknown bit 8");
        var incompatible = Dock.Find(Feature.None, -1, -1, null);
        Eq(Outcome.Incompatible, incompatible.Status, "incompatible none");
        Eq(false, incompatible.Slot.HasValue, "incompatible no slot");
        Eq(Outcome.Incompatible, Dock.Find(Feature.Pallets, -1, -1, null).Status, "incompatible pallets only");
        Eq(Outcome.InvalidData, Dock.Find(both, -1, -1, null).Status, "compatible reaches validation");

        // 6. Invalid data distinguished from infeasible.
        var ok = MkRamp("A", 0, 100);
        Eq(Outcome.InvalidData, Dock.Find(both, -1, 10, new[] { ok }).Status, "negative arrival");
        Eq(Outcome.InvalidData, Dock.Find(both, 0, 0, new[] { ok }).Status, "zero service");
        Eq(Outcome.InvalidData, Dock.Find(both, 0, -5, new[] { ok }).Status, "negative service");
        Eq(Outcome.InvalidData, Dock.Find(both, 0, 10, null).Status, "null ramps");
        Eq(Outcome.InvalidData, Dock.Find(both, 0, 10, new[] { new Ramp("C", new Window(0, 100), null) }).Status, "null blockades");
        var badRamps = new[]
        {
            MkRamp(" ", 0, 100),
            MkRamp("A", 0, 100),
            MkRamp("B", -1, 100),
            MkRamp("B", 100, 100),
            MkRamp("B", 200, 100),
            MkRamp("B", 0, 100, new Blockade("X", 10, 10)),
            MkRamp("B", 0, 100, new Blockade("X", -1, 10)),
            MkRamp("B", 0, 100, new Blockade(" ", 5, 10)),
            MkRamp("B", 0, 100, new Blockade("X", 5, 10), new Blockade("X", 20, 30)),
        };
        for (int i = 0; i < badRamps.Length; i++)
            Eq(Outcome.InvalidData, Dock.Find(both, 0, 10, new[] { ok, badRamps[i] }).Status, "bad ramp " + i);
        var blocked = Dock.Find(both, 0, 50, new[] { MkRamp("A", 0, 60, new Blockade("B", 0, 60)) });
        Eq(Outcome.NoSlot, blocked.Status, "fully blocked is NoSlot");
        Eq(false, blocked.Slot.HasValue, "NoSlot has no slot");
        Eq(Outcome.NoSlot, Dock.Find(both, 0, 101, new[] { MkRamp("A", 0, 100) }).Status, "service longer than window");
        Eq(Outcome.NoSlot, Dock.Find(both, 0, 10, new Ramp[0]).Status, "empty ramps is NoSlot");

        // 7. Overflow of slot end is infeasible, not invalid; edge fits exactly.
        var maxRamp = MkRamp("A", 0, long.MaxValue);
        var overflow = Dock.Find(both, long.MaxValue - 1, 2, new[] { maxRamp });
        Eq(Outcome.NoSlot, overflow.Status, "overflow is NoSlot");
        Eq(false, overflow.Slot.HasValue, "overflow no slot");
        var edge = Dock.Find(both, long.MaxValue - 1, 1, new[] { maxRamp });
        Eq(Outcome.Found, edge.Status, "edge found");
        Eq(long.MaxValue - 1L, edge.Slot.Value.Start, "edge start");
        Eq(long.MaxValue, edge.Slot.Value.End, "edge end");

        // 8. Repeatable, input not mutated.
        var blocks = new[] { new Blockade("B2", 420, 470), new Blockade("B1", 400, 430) };
        var ramps = new[] { MkRamp("R1", 360, 720, blocks), MkRamp("R2", 300, 500) };
        var first = Dock.Find(both, 390, 40, ramps);
        var second = Dock.Find(both, 390, 40, ramps);
        Eq(first.Status, second.Status, "repeat status");
        Eq(first.Slot, second.Slot, "repeat slot");
        Eq("B2", blocks[0].Id, "input block 0 id");
        Eq(420L, blocks[0].Start, "input block 0 start");
        Eq(470L, blocks[0].End, "input block 0 end");
        Eq("B1", blocks[1].Id, "input block 1 id");
        Eq("R1", ramps[0].Id, "input ramp id");
        Eq(360L, ramps[0].Hours.Open, "input ramp open");
        Eq(720L, ramps[0].Hours.Close, "input ramp close");

        // 9. CargoFit sanity (the read-only dependency itself).
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check(both, null).Status, "cargofit unknown");
        Eq(CargoFit.Verdict.Incompatible, CargoFit.Check(both, Feature.Pallets).Status, "cargofit incompatible");
        Eq(CargoFit.Verdict.Compatible, CargoFit.Check(both, both).Status, "cargofit compatible");

        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
