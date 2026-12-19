using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryBowstringPairs;

namespace Game.Tests.EditMode
{
    // B-10202: fikcyjne dane scenariusza turnieju, długości w mm WORKING_VALUE.
    public sealed class B10202Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Bow[] TypicalBows() => new[]
        {
            new Bow("B1", 1626L, "loop"),
            new Bow("B2", 1626L, "loop"),
            new Bow("B3", 1727L, "loop"),
            new Bow("B4", 1524L, "serving")
        };

        static Bowstring[] TypicalStrings() => new[]
        {
            new Bowstring("S1", 1626L, "loop"),
            new Bowstring("S2", 1626L, "loop"),
            new Bowstring("S3", 1626L, "loop"),
            new Bowstring("S4", 1727L, "loop")
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalBows(), TypicalStrings());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            var compatible = Evaluate(Pallets, TypicalBows(), TypicalStrings());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreNotEqual(Outcome.FitBlocked, compatible.Status);
            Assert.IsNotNull(compatible.Output);
        }

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var (fit, status, output) = Evaluate(Pallets, TypicalBows(), TypicalStrings());
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);

            Assert.AreEqual(3L, output.TotalSets);
            Assert.AreEqual(1L, output.TotalLeftoverBows);
            Assert.AreEqual(1L, output.TotalLeftoverStrings);
            Assert.AreEqual(3, output.Kinds.Count);

            // Rodzaje po długości rosnąco, remis po typie ordinal: 1524/serving, 1626/loop, 1727/loop.
            var k0 = output.Kinds[0];
            Assert.AreEqual(1524L, k0.LengthMm);
            Assert.AreEqual("serving", k0.EndType);
            Assert.AreEqual(1L, k0.BowCount);
            Assert.AreEqual(0L, k0.StringCount);
            Assert.AreEqual(0L, k0.Sets);
            Assert.AreEqual(1L, k0.LeftoverBows);
            Assert.AreEqual(0L, k0.LeftoverStrings);
            Assert.AreEqual(0, k0.Pairs.Count);
            Assert.AreEqual(1, k0.UnmatchedBowIds.Count);
            Assert.AreEqual("B4", k0.UnmatchedBowIds[0]);
            Assert.AreEqual(0, k0.UnmatchedStringIds.Count);

            var k1 = output.Kinds[1];
            Assert.AreEqual(1626L, k1.LengthMm);
            Assert.AreEqual("loop", k1.EndType);
            Assert.AreEqual(2L, k1.BowCount);
            Assert.AreEqual(3L, k1.StringCount);
            Assert.AreEqual(2L, k1.Sets);
            Assert.AreEqual(0L, k1.LeftoverBows);
            Assert.AreEqual(1L, k1.LeftoverStrings);
            Assert.AreEqual(2, k1.Pairs.Count);
            // Parowanie w kolejności wejścia: B1-S1, B2-S2.
            Assert.AreEqual("B1", k1.Pairs[0].BowId);
            Assert.AreEqual("S1", k1.Pairs[0].StringId);
            Assert.AreEqual("B2", k1.Pairs[1].BowId);
            Assert.AreEqual("S2", k1.Pairs[1].StringId);
            Assert.AreEqual(0, k1.UnmatchedBowIds.Count);
            Assert.AreEqual(1, k1.UnmatchedStringIds.Count);
            Assert.AreEqual("S3", k1.UnmatchedStringIds[0]);

            var k2 = output.Kinds[2];
            Assert.AreEqual(1727L, k2.LengthMm);
            Assert.AreEqual("loop", k2.EndType);
            Assert.AreEqual(1L, k2.BowCount);
            Assert.AreEqual(1L, k2.StringCount);
            Assert.AreEqual(1L, k2.Sets);
            Assert.AreEqual(0L, k2.LeftoverBows);
            Assert.AreEqual(0L, k2.LeftoverStrings);
            Assert.AreEqual(1, k2.Pairs.Count);
            Assert.AreEqual("B3", k2.Pairs[0].BowId);
            Assert.AreEqual("S4", k2.Pairs[0].StringId);
        }

        [Test]
        public void BoundaryEqualLengthWithMismatchedEndTypeDoesNotPair()
        {
            var bows = new[]
            {
                new Bow("B-loop", 1600L, "loop"),
                new Bow("B-toggle", 1600L, "toggle")
            };
            var strings = new[]
            {
                new Bowstring("S-loop", 1600L, "loop"),
                new Bowstring("S-toggle", 1600L, "toggle")
            };

            var (fit, status, output) = Evaluate(Pallets, bows, strings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Complete, status);
            Assert.IsNotNull(output);
            Assert.AreEqual(2L, output.TotalSets);
            Assert.AreEqual(0L, output.TotalLeftoverBows);
            Assert.AreEqual(0L, output.TotalLeftoverStrings);
            Assert.AreEqual(2, output.Kinds.Count);

            // Równa długość, zgodny typ → para; niezgodny typ zakończenia mimo równej
            // długości NIE tworzy pary krzyżowej.
            var kLoop = output.Kinds[0];
            Assert.AreEqual("loop", kLoop.EndType);
            Assert.AreEqual(1L, kLoop.Sets);
            Assert.AreEqual("B-loop", kLoop.Pairs[0].BowId);
            Assert.AreEqual("S-loop", kLoop.Pairs[0].StringId);

            var kToggle = output.Kinds[1];
            Assert.AreEqual("toggle", kToggle.EndType);
            Assert.AreEqual(1L, kToggle.Sets);
            Assert.AreEqual("B-toggle", kToggle.Pairs[0].BowId);
            Assert.AreEqual("S-toggle", kToggle.Pairs[0].StringId);

            // Sama równa długość, ale tylko jeden rodzaj po każdej stronie: brak pary.
            var lonely = Evaluate(Pallets,
                new[] { new Bow("B1", 1600L, "loop") },
                new[] { new Bowstring("S1", 1600L, "toggle") });
            Assert.AreEqual(Outcome.Infeasible, lonely.Status);
            Assert.AreEqual(0L, lonely.Output.TotalSets);
            Assert.AreEqual(1L, lonely.Output.TotalLeftoverBows);
            Assert.AreEqual(1L, lonely.Output.TotalLeftoverStrings);
            Assert.AreEqual(2, lonely.Output.Kinds.Count);
        }

        [Test]
        public void ShortageOfOneStringNeverBorrowsFromAnotherKind()
        {
            var bows = new[]
            {
                new Bow("B1", 1626L, "loop"),
                new Bow("B2", 1524L, "loop")
            };
            var strings = new[] { new Bowstring("S1", 1626L, "loop") };

            var (_, status, output) = Evaluate(Pallets, bows, strings);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.AreEqual(1L, output.TotalSets);
            Assert.AreEqual(1L, output.TotalLeftoverBows);
            Assert.AreEqual(0L, output.TotalLeftoverStrings);

            // B2 (1524 mm) zostaje bez pary mimo że S1 w zupełności by pasowała długością
            // do innego łuku — rodzaje 1524 i 1626 się nie mieszają.
            Assert.AreEqual(2, output.Kinds.Count);
            Assert.AreEqual(1524L, output.Kinds[0].LengthMm);
            Assert.AreEqual(1, output.Kinds[0].UnmatchedBowIds.Count);
            Assert.AreEqual("B2", output.Kinds[0].UnmatchedBowIds[0]);
            Assert.AreEqual(1626L, output.Kinds[1].LengthMm);
            Assert.AreEqual("B1", output.Kinds[1].Pairs[0].BowId);
            Assert.AreEqual("S1", output.Kinds[1].Pairs[0].StringId);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var validBows = new[] { new Bow("B1", 1626L, "loop") };
            var validStrings = new[] { new Bowstring("S1", 1626L, "loop") };

            // Null kolekcje.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, validStrings).Status);
            Assert.IsNull(Evaluate(Pallets, null, validStrings).Output);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validBows, null).Status);

            // Błędne łuki: ID, długość, typ zakończenia, duplikaty.
            foreach (var bad in new[]
            {
                new Bow(null, 1626L, "loop"),
                new Bow("", 1626L, "loop"),
                new Bow(" ", 1626L, "loop"),
                new Bow(" B1", 1626L, "loop"),
                new Bow("B1 ", 1626L, "loop"),
                new Bow("B1", 0L, "loop"),
                new Bow("B1", -5L, "loop"),
                new Bow("B1", long.MinValue, "loop"),
                new Bow("B1", 1626L, null),
                new Bow("B1", 1626L, ""),
                new Bow("B1", 1626L, " loop")
            })
            {
                var res = Evaluate(Pallets, new[] { bad }, validStrings);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { validBows[0], validBows[0] }, validStrings).Status);

            // Błędne cięciwy.
            foreach (var bad in new[]
            {
                new Bowstring(null, 1626L, "loop"),
                new Bowstring("", 1626L, "loop"),
                new Bowstring("S1 ", 1626L, "loop"),
                new Bowstring("S1", 0L, "loop"),
                new Bowstring("S1", -1L, "loop"),
                new Bowstring("S1", 1626L, null),
                new Bowstring("S1", 1626L, " ")
            })
            {
                var res = Evaluate(Pallets, validBows, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validBows, new[] { validStrings[0], validStrings[0] }).Status);
        }

        [Test]
        public void HandlesExtremeLengthsAndEmptyInput()
        {
            // Maksymalna długość — tylko porównanie, bez przepełnienia.
            var maxBows = new[] { new Bow("B-max", long.MaxValue, "loop") };
            var maxStrings = new[] { new Bowstring("S-max", long.MaxValue, "loop") };
            var maxRes = Evaluate(Pallets, maxBows, maxStrings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, maxRes.Fit);
            Assert.AreEqual(Outcome.Complete, maxRes.Status);
            Assert.AreEqual(1L, maxRes.Output.TotalSets);
            Assert.AreEqual("B-max", maxRes.Output.Kinds[0].Pairs[0].BowId);
            Assert.AreEqual("S-max", maxRes.Output.Kinds[0].Pairs[0].StringId);

            // Puste listy to poprawny pusty wynik.
            var empty = Evaluate(Pallets, new Bow[0], new Bowstring[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Complete, empty.Status);
            Assert.AreEqual(0L, empty.Output.TotalSets);
            Assert.AreEqual(0L, empty.Output.TotalLeftoverBows);
            Assert.AreEqual(0L, empty.Output.TotalLeftoverStrings);
            Assert.AreEqual(0, empty.Output.Kinds.Count);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var bows = TypicalBows();
            var strings = TypicalStrings();
            var bowsCopy = (Bow[])bows.Clone();
            var stringsCopy = (Bowstring[])strings.Clone();

            var first = Evaluate(Pallets, bows, strings);
            var second = Evaluate(Pallets, bows, strings);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalSets, second.Output.TotalSets);
            Assert.AreEqual(first.Output.TotalLeftoverBows, second.Output.TotalLeftoverBows);
            Assert.AreEqual(first.Output.TotalLeftoverStrings, second.Output.TotalLeftoverStrings);
            Assert.AreEqual(first.Output.Kinds.Count, second.Output.Kinds.Count);
            for (int i = 0; i < first.Output.Kinds.Count; i++)
            {
                var a = first.Output.Kinds[i];
                var b = second.Output.Kinds[i];
                Assert.AreEqual(a.LengthMm, b.LengthMm);
                Assert.AreEqual(a.EndType, b.EndType);
                Assert.AreEqual(a.Sets, b.Sets);
                Assert.AreEqual(a.Pairs.Count, b.Pairs.Count);
                for (int j = 0; j < a.Pairs.Count; j++)
                {
                    Assert.AreEqual(a.Pairs[j].BowId, b.Pairs[j].BowId);
                    Assert.AreEqual(a.Pairs[j].StringId, b.Pairs[j].StringId);
                }
                CollectionAssert.AreEqual(a.UnmatchedBowIds, b.UnmatchedBowIds);
                CollectionAssert.AreEqual(a.UnmatchedStringIds, b.UnmatchedStringIds);
            }

            // Wejście niezmienione (kolejność zdarzeń zachowana).
            CollectionAssert.AreEqual(bowsCopy, bows);
            CollectionAssert.AreEqual(stringsCopy, strings);
            Assert.AreEqual("B1", bows[0].Id);
            Assert.AreEqual(1626L, bows[0].LengthMm);
            Assert.AreEqual("S1", strings[0].Id);
        }
    }
}
