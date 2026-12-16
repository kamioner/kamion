using System;
using Game.Gameplay;
using NUnit.Framework;
using Signal = Game.Gameplay.DeliveryFlow.Event;
using Stage = Game.Gameplay.DeliveryFlow.Stage;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic Bialystok dock keys, sequences and payment in PLN.
    public sealed class B908Tests
    {
        const string Client = "bialystok/klient";
        const string Old = Client + "/A", Pickup = Client + "/B", Destination = Client + "/C";

        [TestCase(false)]
        [TestCase(true)]
        public void SameClientInOneSession(bool enterFirst)
        {
            Assert.IsTrue(Replay(enterFirst, line => TestContext.WriteLine(line)));
        }

        public static bool Replay(bool enterFirst, Action<string> log)
        {
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            var flow = new DeliveryFlow(first, Client, Pickup, Old);
            int payouts = 0;
            decimal balance = 0;
            bool ok = true;

            void Check(string input, Stage stage, int count)
            {
                log($"{input} phase={flow.Current} payouts={payouts} PLN={balance}");
                ok &= flow.Current == stage && payouts == count && balance == count * 100m;
            }

            void Send(Guid id, long seq, string dock, Signal signal, Stage stage, int count, bool expected = false)
            {
                bool changed = flow.TryApply(id, seq, signal, dock);
                if (changed && signal == Signal.UnloadConfirmed)
                {
                    payouts++;
                    balance += 100m;
                }
                ok &= changed == expected;
                Check($"trip={(id == first ? 1 : 2)} seq={seq} {dock} {signal} changed={changed}", stage, count);
            }

            Check("accept 1", Stage.AwaitingCoupling, 0);
            Send(first, 0, Pickup, Signal.Coupled, Stage.Driving, 0, true);
            Send(first, 1, Old, Signal.DockReached, Stage.AtDock, 0, true);
            Send(first, 2, Old, Signal.UnloadConfirmed, Stage.Unloaded, 1, true);
            flow = new DeliveryFlow(second, Client, Pickup, Destination);
            Check("accept 2 inside A", Stage.AwaitingCoupling, 1);

            void Delayed(Stage stage)
            {
                void Enter() => Send(first, 4, Old, Signal.DockReached, stage, 1);
                void Exit() => Send(first, 3, Old, Signal.Detached, stage, 1);
                if (enterFirst) { Enter(); Exit(); }
                else { Exit(); Enter(); }
            }

            Delayed(Stage.AwaitingCoupling);
            Send(first, 5, Pickup, Signal.Coupled, Stage.AwaitingCoupling, 1);
            Send(second, 0, Old, Signal.Coupled, Stage.AwaitingCoupling, 1);
            Send(second, 1, Pickup, Signal.Coupled, Stage.Driving, 1, true);
            Delayed(Stage.Driving);
            Send(second, 2, Old, Signal.DockReached, Stage.Driving, 1);
            Send(second, 3, Old, Signal.UnloadConfirmed, Stage.Driving, 1);
            Send(second, 4, Destination, Signal.DockReached, Stage.AtDock, 1, true);
            Delayed(Stage.AtDock);
            Send(first, 6, Destination, Signal.UnloadConfirmed, Stage.AtDock, 1);
            Send(second, 5, Old, Signal.UnloadConfirmed, Stage.AtDock, 1);
            Send(second, 6, Destination, Signal.UnloadConfirmed, Stage.Unloaded, 2, true);
            Send(second, 6, Destination, Signal.UnloadConfirmed, Stage.Unloaded, 2);
            Send(second, 7, Destination, Signal.UnloadConfirmed, Stage.Unloaded, 2);
            return ok;
        }
    }
}
