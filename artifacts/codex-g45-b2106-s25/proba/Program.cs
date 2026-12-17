using System;
using Game.Gameplay;

using F = Game.Gameplay.CargoFit.Feature;
using J = Game.Gameplay.DockTransferJoin;
using R = Game.Gameplay.DockTransferJoin.Receipt;
using S = Game.Gameplay.DockTransferJoin.State;

namespace Offline
{
    // WORKING_VALUE — wszystkie dane prób.
    public class Program
    {
        static int count;
        static void Equal(object expected, object actual)
        {
            if (!Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
            count++;
        }

        public static void Main()
        {
            DeclarationGatesEvaluation();
            ForeignIdAndRescanDoNotFillGaps();
            AllLatestFirstReceiptsCloseTogether();
            MinuteBoundsAreValid();
            InvalidInputProducesNoPartialResult();
            Console.WriteLine($"PASS {count} assertions");
        }
        private static void Check(F? declared, string[] ids, R[] scans, S expected,
            long? minute = null, string missing = "", string closing = "")
        {
            var result = J.Evaluate(declared, ids, scans);
            Console.WriteLine($"{declared?.ToString() ?? "null"}: {CargoFit.Check(F.Pallets, declared).Status} -> {result.Status} minute={result.CompletedAt} missing={string.Join(",", result.Missing)} closing={string.Join(",", result.Closing)}");
            Equal(expected, result.Status);
            Equal(minute, result.CompletedAt);
            Equal(missing, string.Join(",", result.Missing));
            Equal(closing, string.Join(",", result.Closing));
        }


        static void DeclarationGatesEvaluation()
        {
            Check(null, null, null, S.Unknown);
            Check(F.None, null, null, S.Incompatible);
            Check((F)128, null, null, S.Unknown);
        }


        static void ForeignIdAndRescanDoNotFillGaps()
        {
            Check(F.Pallets, new[] { "a", "B", "A", "B" },
                new[] { new R("X", 8), new R("A", 3), new R("A", 4) },
                S.Waiting, missing: "B,a");
        }


        static void AllLatestFirstReceiptsCloseTogether()
        {
            var ids = new[] { "C", "A", "B" };
            var scans = new[] { new R("C", 9), new R("A", 14), new R("B", 9),
                new R("A", 2), new R("X", 17) };
            Check(F.Pallets, ids, scans, S.Complete, 9, closing: "B,C");
            Equal("C,A,B", string.Join(",", ids));
            Equal(14L, scans[1].Minute);
            Array.Reverse(scans);
            Check(F.Pallets, ids, scans, S.Complete, 9, closing: "B,C");
        }


        static void MinuteBoundsAreValid()
        {
            foreach (long time in new[] { 0L, long.MaxValue })
                Check(F.Pallets, new[] { "A" }, new[] { new R("A", time) },
                    S.Complete, time, closing: "A");
        }


        static void InvalidInputProducesNoPartialResult()
        {
            var ids = new[] { "A" };
            var empty = Array.Empty<R>();
            Check(F.Pallets, null, empty, S.Invalid);
            Check(F.Pallets, ids, null, S.Invalid);
            Check(F.Pallets, Array.Empty<string>(), empty, S.Invalid);
            Check(F.Pallets, new[] { " " }, empty, S.Invalid);
            Check(F.Pallets, ids, new R[] { default }, S.Invalid);
            Check(F.Pallets, ids, new[] { new R("A", -1) }, S.Invalid);
            Check(F.Pallets, ids, empty, S.Waiting, missing: "A");
        }
    }
}
