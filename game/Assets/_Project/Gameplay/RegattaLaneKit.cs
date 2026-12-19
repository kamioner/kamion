using System;

namespace Game.Gameplay
{
    public static class RegattaLaneKit
    {
        public readonly struct Parts
        {
            public readonly int Buoys;
            public readonly int Lines;
            public readonly int Anchors;

            public Parts(int buoys, int lines, int anchors)
            {
                Buoys = buoys;
                Lines = lines;
                Anchors = anchors;
            }
        }

        public readonly struct Result
        {
            public readonly int CompleteLanes;
            public readonly (long Buoys, long Lines, long Anchors) Missing;

            internal Result(int completeLanes, long buoys, long lines, long anchors)
            {
                CompleteLanes = completeLanes;
                Missing = (buoys, lines, anchors);
            }
        }

        // Zero complete lanes is a valid result. Only a blocked shipment has no result.
        public static (CargoFit.Verdict Verdict, Result? Plan) Calculate(
            CargoFit.Feature? declared, int orderedLanes, Parts perLane, Parts stock)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (orderedLanes <= 0)
                throw new ArgumentOutOfRangeException(nameof(orderedLanes));
            if (perLane.Buoys <= 0 || perLane.Lines <= 0 || perLane.Anchors <= 0)
                throw new ArgumentOutOfRangeException(nameof(perLane));
            if (stock.Buoys < 0 || stock.Lines < 0 || stock.Anchors < 0)
                throw new ArgumentOutOfRangeException(nameof(stock));

            int lanes = Math.Min(orderedLanes, stock.Buoys / perLane.Buoys);
            lanes = Math.Min(lanes, stock.Lines / perLane.Lines);
            lanes = Math.Min(lanes, stock.Anchors / perLane.Anchors);

            // Widen before multiplication so even two Int32 maxima fit.
            long Missing(int required, int available) =>
                Math.Max(0L, (long)orderedLanes * required - available);

            return (verdict, new Result(lanes,
                Missing(perLane.Buoys, stock.Buoys),
                Missing(perLane.Lines, stock.Lines),
                Missing(perLane.Anchors, stock.Anchors)));
        }
    }
}
