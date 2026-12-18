using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingStacks
    {
        public readonly struct Layer
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly long LimitAboveG;

            public Layer(string id, long massG, long limitAboveG)
            {
                Id = id;
                MassG = massG;
                LimitAboveG = limitAboveG;
            }
        }

        public enum Outcome { InvalidData, Safe, Overloaded }

        public readonly struct Result
        {
            public readonly Outcome State;
            public readonly string LayerId;
            public readonly long ExcessG;

            internal Result(Outcome state, string layerId = null, long excessG = 0)
            {
                State = state;
                LayerId = layerId;
                ExcessG = excessG;
            }
        }

        public static (CargoFit.Verdict Status, Result? Stack) Check(
            IReadOnlyList<Layer> topToBottom, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (topToBottom == null || topToBottom.Count == 0)
                return (status, new Result(Outcome.InvalidData));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var result = new Result(Outcome.Safe);
            long above = 0;
            foreach (var layer in topToBottom)
            {
                if (string.IsNullOrWhiteSpace(layer.Id) || !ids.Add(layer.Id) ||
                    layer.MassG <= 0 || layer.LimitAboveG < 0 || layer.MassG > long.MaxValue - above)
                    return (status, new Result(Outcome.InvalidData));

                // Keep the first overload, but validate the rest of the stack too.
                if (result.State == Outcome.Safe && above > layer.LimitAboveG)
                    result = new Result(Outcome.Overloaded, layer.Id, above - layer.LimitAboveG);

                above += layer.MassG;
            }

            return (status, result);
        }
    }
}
