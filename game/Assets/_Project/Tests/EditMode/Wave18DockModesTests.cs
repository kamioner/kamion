using NUnit.Framework;
using static Game.Gameplay.DockModes;

namespace Game.Tests.EditMode
{
    public sealed class Wave18DockModesTests
    {
        // WORKING_VALUE: synthetic plant, place IDs and undefined enum values.
        [Test, Combinatorial]
        public void OnlyMatchingDeliveriesReturnPlaceAndPlantDirection(
            [Values(Operation.Receive, Operation.Dispatch, Operation.Unknown, (Operation)99)] Operation operation,
            [Values(Cargo.TankerMilk, Cargo.ChilledPallets, Cargo.Unknown, (Cargo)99)] Cargo cargo,
            [Values(Dock.Yard, Dock.Ramp, Dock.Unknown, (Dock)99)] Dock dock)
        {
            var accepted = TryResolve(operation, cargo, dock, out var id, out var flow);
            if (operation == Operation.Receive && cargo == Cargo.TankerMilk && dock == Dock.Yard)
            {
                Assert.IsTrue(accepted);
                Assert.AreEqual("zambrow.dairy.milk-yard", id);
                Assert.AreEqual(Flow.Inbound, flow);
            }
            else if (operation == Operation.Dispatch && cargo == Cargo.ChilledPallets && dock == Dock.Ramp)
            {
                Assert.IsTrue(accepted);
                Assert.AreEqual("zambrow.dairy.chilled-ramp", id);
                Assert.AreEqual(Flow.Outbound, flow);
            }
            else
            {
                Assert.IsFalse(accepted);
                Assert.IsNull(id);
                Assert.AreEqual(Flow.None, flow);
            }
        }
    }
}
