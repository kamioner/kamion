using System.Collections.Generic;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave30B846Tests
    {
        [Test]
        public void ReversingWithDetailBurstKeepsEveryMirrorDueAndDrainsDetails()
        {
            CollectionAssert.AreEqual(Replay(false), Replay(true));
        }

        // WORKING_VALUE: reversing is moving (standing=false), six visible mirrors,
        // four bursts of three full-budget details followed by a quiet tail.
        static List<string> Replay(bool load)
        {
            const int high = 2, budget = 4;
            int[] classes = { 2, 2, 4, 4, 5, 6 };
            var mirrors = new MirrorRefreshSchedule.Entry[classes.Length];
            for (int i = 0; i < mirrors.Length; i++)
                mirrors[i] = new MirrorRefreshSchedule.Entry
                {
                    candidate = true, phase = i, fill = classes[i] <= 4,
                    interval = VehicleCameraBudget.MirrorIntervalFor(high, classes[i], false)
                };

            var queue = new ActivationQueue(budget);
            var expected = new List<string>();
            var activated = new List<string>();
            var trace = new List<string>();
            for (int frame = 0; frame < 16; frame++)
            {
                if (load && frame >= 1 && frame <= 4)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        string id = $"{frame}-{j}";
                        expected.Add(id);
                        queue.Enqueue(new ActivationQueue.Group(id, budget, false, () => activated.Add(id)));
                    }
                }

                queue.RunFrame(frame);
                MirrorRefreshSchedule.StepDue(mirrors, mirrors.Length,
                    VehicleCameraBudget.MirrorsPerFrameFor(high), VehicleCameraBudget.FillSpare(high, false, false));

                string selected = "";
                for (int i = 0; i < mirrors.Length; i++)
                    if (mirrors[i].selected) selected += i;
                int due = 1 - frame % 2;
                TestContext.WriteLine($"B846 WORKING_VALUE load={load} frame={frame} due={due} " +
                    $"selected={selected} done={activated.Count} pending={queue.Pending}");
                // High moving cadence, independent of the scheduler's debt calculation.
                for (int i = 0; i < mirrors.Length; i++)
                    Assert.AreEqual((frame + 1 + i) % (i < 2 ? 2 : 4) == 0,
                        mirrors[i].selected, $"frame={frame} mirror={i} load={load}");
                trace.Add(selected);
                Assert.AreEqual(load ? System.Math.Min(frame, 12) : 0, activated.Count);
                Assert.AreEqual(expected.Count - activated.Count, queue.Pending);
                Assert.LessOrEqual(queue.FrameCost, (long)budget);
            }
            Assert.Zero(queue.Pending);
            CollectionAssert.AreEqual(expected, activated);
            return trace;
        }
    }
}
