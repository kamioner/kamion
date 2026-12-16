using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic batches and declarations.
    public class B1404Tests
    {
        [Test]
        public void RepeatedCoolingAndUnknownBatchKeepOneGap()
        {
            Verify(new Feature?[] { Refrigeration, Refrigeration, null }, None,
                Unknown, Refrigeration, new[] { Refrigeration }, 2);
        }

        [Test]
        public void MissingFollowsFirstOccurrenceAndExcludesDeclaredFeatures()
        {
            Verify(new Feature?[] { LooseBulk, Pallets | Refrigeration, LooseBulk }, Refrigeration,
                Incompatible, LooseBulk | Pallets | Refrigeration, new[] { LooseBulk, Pallets });
        }

        [Test]
        public void InvalidMasksAndNullsKeepOriginalIndices()
        {
            Verify(new Feature?[] { null, Pallets, (Feature)8 | LooseBulk, null }, Pallets,
                Unknown, Pallets, Array.Empty<Feature>(), 0, 2, 3);
        }

        [Test]
        public void InvalidDeclarationPreservesKnownRequirements()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8 })
                Verify(new Feature?[] { None, Pallets }, declaration,
                    Unknown, Pallets, Array.Empty<Feature>(), 0, 1);
        }

        [Test]
        public void ExplicitEmptySetsDifferFromAbsentInput()
        {
            Verify(new Feature?[] { None }, None, Compatible, None, Array.Empty<Feature>());
            Verify(Array.Empty<Feature?>(), None, Compatible, None, Array.Empty<Feature>());
            Verify(null, None, Unknown, None, Array.Empty<Feature>());
        }

        static void Verify(Feature?[] input, Feature? declared, Verdict status, Feature required,
            Feature[] missing, params int[] unknown)
        {
            var before = (Feature?[])input?.Clone();
            var result = CargoBatchCheck.Check(input, declared);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(required, result.KnownRequired);
            CollectionAssert.AreEqual(missing, result.Missing);
            CollectionAssert.AreEqual(unknown, result.UnknownIndices);
            if (input != null) CollectionAssert.AreEqual(before, input);
        }
    }
}
