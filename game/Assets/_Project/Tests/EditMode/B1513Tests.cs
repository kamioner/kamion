using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1513Tests
    {
        // WORKING_VALUE
        [TestCase("AABA", "211")]
        [TestCase("A?A", "111")]
        [TestCase("?!", "11")]
        [TestCase("", "")]
        [TestCase("AAA", "3")]
        [TestCase("ArAcAa", "111111")]
        public void PreservesOrderAndSplitsAtEveryMissingOrDifferentGate(string input, string lengths)
        {
            var directory = new CompanyDirectory(CompanyDirectory.Schema,
                new[] { ("R","C","A"), ("R","C","B"), ("r","C","A"), ("R","c","A"), ("R","C","a") }
                .Select(k => new CompanyDirectory.Gate(k.Item1, k.Item2, k.Item3, "", 0, 0, 0)));

            GateWaypoint Resolve(char code)
            {
                var key = code switch
                {
                    'r' => ("r","C","A"),
                    'c' => ("R","c","A"),
                    '!' => ("R","C"," "),
                    _ => ("R","C",code.ToString())
                };
                bool found = GateWaypoint.TryCreate(directory, key.Item1, key.Item2, key.Item3, out var point);
                Assert.That(found, Is.EqualTo(code != '?' && code != '!'));
                Assert.That(point != null, Is.EqualTo(found));
                return point;
            }

            var plan = input.Select(Resolve).ToArray();
            var original = plan.ToArray();
            var runs = GateStopRuns.Build(plan);

            Assert.That(plan, Is.EqualTo(original));
            Assert.That(runs.Count, Is.EqualTo(lengths.Length));
            int start = 0;
            for (int i = 0; i < runs.Count; i++)
            {
                var run = runs[i];
                Assert.That(run.StartIndex, Is.EqualTo(start));
                Assert.That(run.Count, Is.EqualTo(lengths[i] - '0'));
                Assert.That(run.IsResolved, Is.EqualTo(original[start] != null));
                Assert.That(run.Waypoint, Is.SameAs(original[start]));
                start += run.Count;
            }
            Assert.That(start, Is.EqualTo(input.Length));
        }

        [Test]
        public void RejectsNullPlan()
        {
            var error = Assert.Throws<ArgumentNullException>(() => GateStopRuns.Build(null));
            Assert.That(error.ParamName, Is.EqualTo("plan"));
        }
    }
}
