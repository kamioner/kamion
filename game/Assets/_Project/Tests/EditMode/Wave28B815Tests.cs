using System.Collections.Generic;
using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave28B815Tests
    {
        // WORKING_VALUE: synthetic clock in ms, group costs and frame budget.
        const int Budget = 4;

        [TestCase(2)]
        [TestCase(4)]
        public void UnderRigRoadTakesNextSlotWithoutLosingDetails(int urgentCost)
        {
            CollectionAssert.AreEqual(new[] { "Road:entry@0", "Detail:A@10", "Detail:B@20", "Detail:C@25" },
                Replay(false, urgentCost));
            CollectionAssert.AreEqual(new[] { "Road:entry@0", "Road:underRig@5", "Detail:A@20",
                "Detail:B@30", "Detail:C@35" }, Replay(true, urgentCost));
        }

        static List<string> Replay(bool urgent, int urgentCost)
        {
            var queue = new ActivationQueue(Budget);
            var trace = new List<string>();
            int now = 0;

            void Add(string id, bool road, int cost)
            {
                int added = now;
                queue.Enqueue(new ActivationQueue.Group(id, cost, road, () =>
                {
                    string kind = road ? "Road" : "Detail";
                    trace.Add($"{kind}:{id}@{now - added}");
                    TestContext.WriteLine($"B815 WORKING_VALUE urgent={urgent} {kind} {id} cost={cost} " +
                        $"addedMs={added} runMs={now} waitMs={now - added}");
                }));
            }

            Add("A", false, Budget);
            Add("entry", true, Budget);
            Add("B", false, Budget);
            queue.RunFrame(0);
            now = 5;
            if (urgent) Add("underRig", true, urgentCost);
            Add("C", false, Budget);
            queue.RunFrame(0);
            Assert.AreEqual(1, trace.Count);
            Assert.AreEqual(Budget, queue.FrameCost);

            for (int frame = 1; frame <= 4; frame++)
            {
                now = frame * 10;
                queue.RunFrame(frame);
                Assert.LessOrEqual(queue.FrameCost, (long)Budget);
            }
            Assert.Zero(queue.Pending);
            return trace;
        }

        [Test]
        public void EmptyQueueConsumesNoBudget()
        {
            var queue = new ActivationQueue(Budget);
            queue.RunFrame(0);
            Assert.Zero(queue.FrameCost);
            Assert.Zero(queue.Pending);
            TestContext.WriteLine($"B815 empty pending={queue.Pending} cost={queue.FrameCost}");
        }
    }
}
