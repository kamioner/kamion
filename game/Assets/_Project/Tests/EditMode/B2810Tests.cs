using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.NurseryUncover.Outcome;

namespace Game.Tests.EditMode
{
    public class B2810Tests
    {
        static void Check(string name, Feature? declared, (string, string)[] input, Outcome expected, params string[] ids)
        {
            var result = NurseryUncover.Plan(declared, "X", input);
            Assert.That(result.Status, Is.EqualTo(expected), name);
            Assert.That(result.RemoveInOrder, Is.EqualTo(ids), name);
        }

        [Test]
        public void PreservesRemovalOrderAndStopsAtLastDelivery()
        {
            // WORKING_VALUE
            var stack = new[] { ("Z", "Y"), ("P", "X"), ("A", "x"), ("Q", "X"), ("B", "Y") };
            Check("Order", Feature.Pallets, stack, Outcome.Success, "Z", "A");
            Check("BelowLast", Feature.Pallets, new[] { ("P", "X"), ("B", "Y") }, Outcome.Success);
        }

        [Test]
        public void SeparatesMissingDeliveryFromInvalidInput()
        {
            Check("Absent", Feature.Pallets, new[] { ("P", "x") }, Outcome.NoSolution);
            Check("Duplicate", Feature.Pallets, new[] { ("P", "X"), ("P", "Y") }, Outcome.InvalidInput);
            Check("Blank", Feature.Pallets, new[] { (" ", "X") }, Outcome.InvalidInput);
            Check("Missing", Feature.Pallets, null, Outcome.InvalidInput);
        }

        [Test]
        public void ChecksDeclarationBeforeReadingStack()
        {
            Check("Unknown", null, null, Outcome.Unknown);
            Check("None", Feature.None, null, Outcome.Incompatible);
        }
    }
}
