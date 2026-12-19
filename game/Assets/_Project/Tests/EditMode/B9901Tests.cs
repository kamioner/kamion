using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballStickPairs;

namespace Game.Tests.EditMode
{
    // B-9901: fictional floorball tournament scenario data, all lengths in mm (WORKING_VALUE).
    public sealed class B9901Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static StickLot[] TypicalLots() => new[]
        {
            new StickLot("L-1000-a", 1000, Side.Left, 5),
            new StickLot("R-960-a", 960, Side.Right, 7),
            new StickLot("L-960-a", 960, Side.Left, 6),
            new StickLot("R-1000-a", 1000, Side.Right, 4),
            new StickLot("L-920-a", 920, Side.Left, 4),
            new StickLot("R-920-a", 920, Side.Right, 4),
            new StickLot("R-1040-a", 1040, Side.Right, 2)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalLots());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleOther = Evaluate(CargoFit.Feature.Refrigeration, TypicalLots());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleOther.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleOther.Status);
            Assert.IsNull(incompatibleOther.Output);

            var compatibleCombined = Evaluate(Pallets | CargoFit.Feature.Refrigeration, TypicalLots());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleCombined.Fit);
            Assert.AreEqual(Outcome.Infeasible, compatibleCombined.Status);
            Assert.IsNotNull(compatibleCombined.Output);
        }

        [Test]
        public void PairsTypicalMultiLengthScenarioWithoutCrossLengthMixing()
        {
            var (fit, status, output) = Evaluate(Pallets, TypicalLots());
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.IsTrue(output.HasUnpaired);

            // 920: 4 pairs; 960: 6 pairs (1 right left); 1000: 4 pairs (1 left left); 1040: 0 pairs (2 right left).
            // Cross-length pairing between leftover 960 right and leftover 1000 left is forbidden.
            Assert.AreEqual(14L, output.TotalPairs);
            Assert.AreEqual(1L, output.TotalLeftRemaining);
            Assert.AreEqual(3L, output.TotalRightRemaining);
            Assert.AreEqual(4, output.ByLength.Count);

            Assert.AreEqual(920, output.ByLength[0].LengthMm);
            Assert.AreEqual(4L, output.ByLength[0].LeftTotal);
            Assert.AreEqual(4L, output.ByLength[0].RightTotal);
            Assert.AreEqual(4L, output.ByLength[0].Pairs);
            Assert.AreEqual(0L, output.ByLength[0].LeftRemaining);
            Assert.AreEqual(0L, output.ByLength[0].RightRemaining);

            Assert.AreEqual(960, output.ByLength[1].LengthMm);
            Assert.AreEqual(6L, output.ByLength[1].LeftTotal);
            Assert.AreEqual(7L, output.ByLength[1].RightTotal);
            Assert.AreEqual(6L, output.ByLength[1].Pairs);
            Assert.AreEqual(0L, output.ByLength[1].LeftRemaining);
            Assert.AreEqual(1L, output.ByLength[1].RightRemaining);

            Assert.AreEqual(1000, output.ByLength[2].LengthMm);
            Assert.AreEqual(5L, output.ByLength[2].LeftTotal);
            Assert.AreEqual(4L, output.ByLength[2].RightTotal);
            Assert.AreEqual(4L, output.ByLength[2].Pairs);
            Assert.AreEqual(1L, output.ByLength[2].LeftRemaining);
            Assert.AreEqual(0L, output.ByLength[2].RightRemaining);

            Assert.AreEqual(1040, output.ByLength[3].LengthMm);
            Assert.AreEqual(0L, output.ByLength[3].LeftTotal);
            Assert.AreEqual(2L, output.ByLength[3].RightTotal);
            Assert.AreEqual(0L, output.ByLength[3].Pairs);
            Assert.AreEqual(0L, output.ByLength[3].LeftRemaining);
            Assert.AreEqual(2L, output.ByLength[3].RightRemaining);

            // UnpairedLots preserves input event order: L-1000-a (idx 0), R-960-a (idx 1), R-1040-a (idx 6).
            Assert.AreEqual(3, output.UnpairedLots.Count);
            Assert.AreEqual("L-1000-a", output.UnpairedLots[0].LotId);
            Assert.AreEqual(1000, output.UnpairedLots[0].LengthMm);
            Assert.AreEqual(Side.Left, output.UnpairedLots[0].Side);
            Assert.AreEqual(1L, output.UnpairedLots[0].Quantity);

            Assert.AreEqual("R-960-a", output.UnpairedLots[1].LotId);
            Assert.AreEqual(960, output.UnpairedLots[1].LengthMm);
            Assert.AreEqual(Side.Right, output.UnpairedLots[1].Side);
            Assert.AreEqual(1L, output.UnpairedLots[1].Quantity);

            Assert.AreEqual("R-1040-a", output.UnpairedLots[2].LotId);
            Assert.AreEqual(1040, output.UnpairedLots[2].LengthMm);
            Assert.AreEqual(Side.Right, output.UnpairedLots[2].Side);
            Assert.AreEqual(2L, output.UnpairedLots[2].Quantity);
        }

        [Test]
        public void OddCountOnOneSideWithEvenCountOnOtherSide()
        {
            // Boundary case: odd left (5) vs even right (4) at 960 mm.
            var oddLeftLots = new[]
            {
                new StickLot("L-1", 960, Side.Left, 3),
                new StickLot("L-2", 960, Side.Left, 2),
                new StickLot("R-1", 960, Side.Right, 4)
            };
            var oddLeft = Evaluate(Pallets, oddLeftLots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, oddLeft.Fit);
            Assert.AreEqual(Outcome.Infeasible, oddLeft.Status);
            Assert.AreEqual(4L, oddLeft.Output.TotalPairs);
            Assert.AreEqual(1L, oddLeft.Output.TotalLeftRemaining);
            Assert.AreEqual(0L, oddLeft.Output.TotalRightRemaining);
            Assert.AreEqual(1, oddLeft.Output.UnpairedLots.Count);
            Assert.AreEqual("L-2", oddLeft.Output.UnpairedLots[0].LotId);
            Assert.AreEqual(1L, oddLeft.Output.UnpairedLots[0].Quantity);

            // Reverse: even left (6) vs odd right (3) at 1000 mm.
            var oddRightLots = new[]
            {
                new StickLot("L-even", 1000, Side.Left, 6),
                new StickLot("R-odd", 1000, Side.Right, 3)
            };
            var oddRight = Evaluate(Pallets, oddRightLots);
            Assert.AreEqual(Outcome.Infeasible, oddRight.Status);
            Assert.AreEqual(3L, oddRight.Output.TotalPairs);
            Assert.AreEqual(3L, oddRight.Output.TotalLeftRemaining);
            Assert.AreEqual(0L, oddRight.Output.TotalRightRemaining);

            // Odd left (3) vs zero (even) right (0) at 920 mm.
            var zeroRightLots = new[]
            {
                new StickLot("L-only", 920, Side.Left, 3),
                new StickLot("R-zero", 920, Side.Right, 0)
            };
            var zeroRight = Evaluate(Pallets, zeroRightLots);
            Assert.AreEqual(Outcome.Infeasible, zeroRight.Status);
            Assert.AreEqual(0L, zeroRight.Output.TotalPairs);
            Assert.AreEqual(3L, zeroRight.Output.TotalLeftRemaining);
            Assert.AreEqual(0L, zeroRight.Output.TotalRightRemaining);
            Assert.AreEqual(1, zeroRight.Output.UnpairedLots.Count);
            Assert.AreEqual("L-only", zeroRight.Output.UnpairedLots[0].LotId);
        }

        [Test]
        public void ExactBalancedAndEmptyScenariosReturnComplete()
        {
            var balanced = Evaluate(Pallets, new[]
            {
                new StickLot("L-1", 960, Side.Left, 2),
                new StickLot("L-2", 960, Side.Left, 3),
                new StickLot("R-1", 960, Side.Right, 5),
                new StickLot("L-z", 1020, Side.Left, 0)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, balanced.Fit);
            Assert.AreEqual(Outcome.Complete, balanced.Status);
            Assert.IsFalse(balanced.Output.HasUnpaired);
            Assert.AreEqual(5L, balanced.Output.TotalPairs);
            Assert.AreEqual(0L, balanced.Output.TotalLeftRemaining);
            Assert.AreEqual(0L, balanced.Output.TotalRightRemaining);
            Assert.AreEqual(0, balanced.Output.UnpairedLots.Count);
            Assert.AreEqual(2, balanced.Output.ByLength.Count);

            var empty = Evaluate(Pallets, Array.Empty<StickLot>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Complete, empty.Status);
            Assert.IsFalse(empty.Output.HasUnpaired);
            Assert.AreEqual(0L, empty.Output.TotalPairs);
            Assert.AreEqual(0, empty.Output.ByLength.Count);
            Assert.AreEqual(0, empty.Output.UnpairedLots.Count);
        }

        [Test]
        public void PreservesEventOrderForUnpairedLotsAndOrdinalIds()
        {
            var lots = new[]
            {
                new StickLot("Z-first", 980, Side.Left, 2),
                new StickLot("lot-A", 980, Side.Left, 3),
                new StickLot("lot-a", 980, Side.Left, 2),
                new StickLot("R-only", 980, Side.Right, 3)
            };

            var (fit, status, output) = Evaluate(Pallets, lots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.AreEqual(3L, output.TotalPairs);
            Assert.AreEqual(4L, output.TotalLeftRemaining);
            Assert.AreEqual(2, output.UnpairedLots.Count);

            // Z-first (2) and 1 from lot-A are paired first; 2 from lot-A and 2 from lot-a remain in order.
            Assert.AreEqual("lot-A", output.UnpairedLots[0].LotId);
            Assert.AreEqual(2L, output.UnpairedLots[0].Quantity);
            Assert.AreEqual("lot-a", output.UnpairedLots[1].LotId);
            Assert.AreEqual(2L, output.UnpairedLots[1].Quantity);
        }

        [Test]
        public void RejectsInvalidDataAndDetectsOverflow()
        {
            var invalidCases = new StickLot[][]
            {
                null,
                new[] { new StickLot(null, 960, Side.Left, 1) },
                new[] { new StickLot("", 960, Side.Left, 1) },
                new[] { new StickLot("   ", 960, Side.Left, 1) },
                new[] { new StickLot(" L-1", 960, Side.Left, 1) },
                new[] { new StickLot("L-1 ", 960, Side.Left, 1) },
                new[] { new StickLot("DUP", 960, Side.Left, 1), new StickLot("DUP", 1000, Side.Right, 1) },
                new[] { new StickLot("L-0", 0, Side.Left, 1) },
                new[] { new StickLot("L-neg", -960, Side.Left, 1) },
                new[] { new StickLot("L-side", 960, (Side)99, 1) },
                new[] { new StickLot("L-qty", 960, Side.Left, -1) },
                new[] { new StickLot("L-min", 960, Side.Left, long.MinValue) },
                // Left sum overflow on same length.
                new[] { new StickLot("L-1", 960, Side.Left, long.MaxValue), new StickLot("L-2", 960, Side.Left, 1) },
                // Right sum overflow on same length.
                new[] { new StickLot("R-1", 960, Side.Right, long.MaxValue), new StickLot("R-2", 960, Side.Right, 1) },
                // TotalPairs overflow across lengths.
                new[]
                {
                    new StickLot("L-1", 960, Side.Left, long.MaxValue),
                    new StickLot("R-1", 960, Side.Right, long.MaxValue),
                    new StickLot("L-2", 1000, Side.Left, 1),
                    new StickLot("R-2", 1000, Side.Right, 1)
                },
                // TotalLeftRemaining overflow across lengths.
                new[]
                {
                    new StickLot("L-1", 960, Side.Left, long.MaxValue),
                    new StickLot("L-2", 1000, Side.Left, 1)
                },
                // TotalRightRemaining overflow across lengths.
                new[]
                {
                    new StickLot("R-1", 960, Side.Right, long.MaxValue),
                    new StickLot("R-2", 1000, Side.Right, 1)
                }
            };

            for (int i = 0; i < invalidCases.Length; i++)
            {
                var res = Evaluate(Pallets, invalidCases[i]);
                Assert.AreEqual(CargoFit.Verdict.Compatible, res.Fit);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Boundary valid max-long without overflow.
            var maxValid = Evaluate(Pallets, new[]
            {
                new StickLot("L-max", 960, Side.Left, long.MaxValue),
                new StickLot("R-max", 960, Side.Right, long.MaxValue)
            });
            Assert.AreEqual(Outcome.Complete, maxValid.Status);
            Assert.AreEqual(long.MaxValue, maxValid.Output.TotalPairs);
            Assert.AreEqual(0L, maxValid.Output.TotalLeftRemaining);
            Assert.AreEqual(0L, maxValid.Output.TotalRightRemaining);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var input = TypicalLots();
            var snapshot = (StickLot[])input.Clone();

            var first = Evaluate(Pallets, input);
            var second = Evaluate(Pallets, input);

            for (int i = 0; i < snapshot.Length; i++)
            {
                Assert.AreEqual(snapshot[i].Id, input[i].Id);
                Assert.AreEqual(snapshot[i].LengthMm, input[i].LengthMm);
                Assert.AreEqual(snapshot[i].Side, input[i].Side);
                Assert.AreEqual(snapshot[i].Quantity, input[i].Quantity);
            }

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalPairs, second.Output.TotalPairs);
            Assert.AreEqual(first.Output.TotalLeftRemaining, second.Output.TotalLeftRemaining);
            Assert.AreEqual(first.Output.TotalRightRemaining, second.Output.TotalRightRemaining);
            Assert.AreEqual(first.Output.ByLength.Count, second.Output.ByLength.Count);
            Assert.AreEqual(first.Output.UnpairedLots.Count, second.Output.UnpairedLots.Count);
            Assert.IsTrue(((ICollection<LengthBalance>)first.Output.ByLength).IsReadOnly);
            Assert.IsTrue(((ICollection<UnpairedLot>)first.Output.UnpairedLots).IsReadOnly);
        }
    }
}
