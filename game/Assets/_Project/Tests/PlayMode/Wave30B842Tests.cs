using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Navigation;
using Game.UI.Navigation;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave30B842Tests
    {
        // WORKING_VALUE: B-819 geometry, named detour and goal, speed, lanes and silent clip timing.
        static RouteGraph Town()
        {
            var g = new RouteGraph
            {
                Version = 2,
                NodePos = new[] { new Vector2(0, 0), new Vector2(200, 0), new Vector2(600, 0),
                    new Vector2(400, 300), new Vector2(400, -50), new Vector2(800, 0) },
                NodeFlags = new byte[6],
                EdgeFrom = new[] { 0, 1, 1, 3, 1, 4, 2 },
                EdgeTo = new[]   { 1, 2, 3, 2, 4, 2, 5 },
                EdgeMaxHeightCm = new ushort[] { 0, 0, 0, 0, 300, 0, 0 },
                Names = new[] { "", "Kombatantów", "Baza Wschód" }
            };
            int n = g.EdgeFrom.Length;
            g.EdgeClass = Enumerable.Repeat((byte)1, n).ToArray();
            g.EdgeFlags = new byte[n];
            g.EdgeName = new ushort[] { 0, 0, 1, 1, 0, 0, 2 };
            g.EdgeMaxSpeed = new byte[n];
            g.EdgeMaxSpeedOsm = new bool[n];
            g.EdgeMaxWeightC = new ushort[n];
            g.EdgeMaxAxleLoadC = new ushort[n];
            g.EdgeMaxLengthCm = new ushort[n];
            g.EdgeLength = new float[n];
            g.EdgeStart = new int[n + 1];
            g.Points = new Vector2[2 * n];
            for (int i = 0; i < n; i++)
            {
                g.EdgeStart[i + 1] = 2 * (i + 1);
                var a = g.Points[2 * i] = g.NodePos[g.EdgeFrom[i]];
                var b = g.Points[2 * i + 1] = g.NodePos[g.EdgeTo[i]];
                g.EdgeLength[i] = Vector2.Distance(a, b);
            }
            g.BuildAdjacency();
            return g;
        }

                [UnityTest]
        public IEnumerator DetourKeepsGoalAndPhraseAcrossBothSkinChanges()
        {
            string original = SkinCatalog.Current.Info.id;
            bool gps = AudioMixLevels.GpsVoice;
            float duck = AudioMixLevels.VoiceDuck01;
            var control = new List<string>();
            var switched = new List<string>();
            try
            {

                SkinCatalog.Select("dysp", false);
                yield return Run(false, control);
                yield return Run(true, switched);
                CollectionAssert.AreEqual(control, switched);
            }
            finally
            {
                SkinCatalog.Select(original, false);
                AudioMixLevels.SetGpsVoice(gps);
                AudioMixLevels.SetVoiceDuck(duck);
            }
        }

        static IEnumerator Run(bool change, List<string> trace)
        {
            var host = new GameObject("B842");
            var bank = ScriptableObject.CreateInstance<NavVoiceBank>();
            System.IDisposable journey = null;
            try
            {
                var nav = host.AddComponent<NavigationService>();
                nav.enabled = false;
                var graph = Town();
                nav.SetGraphForTest(graph);
                var start = new Vector2(100, 0);
                var goal = new Vector2(700, 0);
                Assert.IsTrue(nav.SetPin(goal));
                var planner = new RoutePlanner(graph) { StrictCargo = true };
                Assert.AreEqual(PlanStatus.Ok, planner.Plan(start, 90, goal, nav.Path, null, null, e => e != 1));
                CollectionAssert.AreEqual(new[] { 0, 2, 3, 6 },
                    nav.Path.Directed.Take(nav.Path.DirectedCount).Select(d => d >> 1));
                nav.SetPoseForTest(start, 90, 10);
                var guidance = nav.Guidance;
                guidance.NextLaneCount = 2;
                guidance.NextLanesRec = 1;
                var phrase = new VoiceClip[NavVoiceClipQueue.Capacity];
                int count = NavVoice.Plan(graph, nav.Path, ref guidance, 10, phrase);
                Assert.GreaterOrEqual(count, 3);
                bank.blocks = phrase.Take(count).Select(c => c.Block).ToArray();
                bank.indices = phrase.Take(count).Select(c => c.Index).ToArray();
                bank.clips = phrase.Take(count).Select(c => AudioClip.Create(c.ToString(), 800, 1, 8000, false)).ToArray();
                bank.Build();
                var player = NavVoicePlayer.Install(host, nav.Voice, bank);
                player.enabled = false; // Advance gaps explicitly, let the audio source finish naturally.
                // Journey is internal to Game.UI. Exercise its real Changed subscription and label.
                var type = typeof(SkinCatalog).Assembly.GetType("Game.UI.Skins.Journey", true);
                journey = (System.IDisposable)System.Activator.CreateInstance(type, nav, host.transform);
                var tick = type.GetMethod("Tick");
                var root = host.GetComponentInChildren<UIDocument>().rootVisualElement;
                TestContext.WriteLine($"B842 gps={AudioMixLevels.GpsVoice} muted={player.Muted} busy={player.Speaking}");
                AudioMixLevels.SetGpsVoice(true);
                player.Enqueue(phrase, count);
                Assert.AreEqual(count, player.Queue.Count, $"missing={player.Missing}");
                int announcement = -1;
                for (int i = 0; i < count; i++)
                {
                    if (i > 0)
                    {
                        player.Step(0);
                        Assert.AreSame(bank.clips[i], player.Pending);
                        if (change && i <= 2)
                        {
                            var old = root.Q<Label>("goal");
                            SkinCatalog.Select(i == 1 ? "list" : "dysp", false);
                            Assert.AreNotSame(old, root.Q<Label>("goal"));
                        }
                        Assert.AreSame(bank.clips[i], player.Pending);
                        Assert.AreEqual(announcement, player.Queue.PlayingAnnouncement);
                    }
                    tick.Invoke(journey, new object[] { true });
                    string label = root.Q<Label>("goal").text;
                    Assert.AreEqual("Baza Wschód", label);
                    Assert.AreEqual(goal, nav.Path.Destination);
                    Assert.AreEqual(goal, nav.PinOnRoad);
                    Assert.AreEqual(change && i == 1 ? "list" : "dysp", SkinCatalog.Current.Info.id);
                    player.Step(NavVoicePlayer.ClipGapS);
                    if (i == 0) announcement = player.Queue.PlayingAnnouncement;
                    Assert.GreaterOrEqual(announcement, 0, $"busy={player.Speaking} queue={player.Queue.Count} gps={AudioMixLevels.GpsVoice}");
                    Assert.AreEqual(announcement, player.Queue.PlayingAnnouncement);
                    Assert.AreEqual(i + 1, player.Played);
                    Assert.AreSame(bank.clips[i], player.Source.clip);
                    string row = $"{label} {nav.Path.Destination} PlayingAnnouncement={announcement} played={player.Played} clip={player.Source.clip.name}";
                    trace.Add(row);
                    TestContext.WriteLine($"B842 change={change} skin={SkinCatalog.Current.Info.id} {row}");
                    float deadline = Time.realtimeSinceStartup + 5;
                    while (player.Speaking && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.IsFalse(player.Speaking);
                }
                player.Step(NavVoicePlayer.AnnouncementGapS);
                Assert.AreEqual(count, player.Played);
                Assert.AreEqual(0, player.Queue.Count);
                Assert.AreEqual(0, player.Queue.Dropped + player.Missing);
                Assert.IsNull(player.Pending);
            }
            finally
            {
                journey?.Dispose();
                Object.Destroy(host);
                foreach (var clip in bank.clips) Object.Destroy(clip);
                Object.Destroy(bank);
            }
            yield return null;
        }
    }
}

