using System;
using System.Collections.Generic;
using Game.Core.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public sealed class TrafficFixture
    {
        public enum Layout { Straight, Junction, Roundabout, Bay, TilePair }

        public Scene Scene { get; }
        public GameObject Root { get; }
        public int Seed { get; }
        public long Tick { get; private set; }
        public double StepSeconds { get; }
        public double Seconds => Tick * StepSeconds;
        public bool Paused { get; set; }
        public IReadOnlyList<RouteGraph> Tiles { get; }
        public RouteGraph Graph => Tiles[0];

        // Non-owning registry. Parent Unity objects under Root for scene teardown.
        readonly Dictionary<Type, object> modules = new Dictionary<Type, object>();
        AsyncOperation closing;

        public TrafficFixture(Layout layout, int seed)
        {
            Seed = seed;
            StepSeconds = Time.fixedDeltaTime;
            Tiles = Build(layout);
            Scene = SceneManager.CreateScene($"TrafficFixture-{layout}");
            Root = new GameObject(Scene.name);
            SceneManager.MoveGameObjectToScene(Root, Scene);
        }

        public void Step()
        {
            EnsureOpen();
            if (!Paused) Tick++;
        }

        public void Register<T>(T module) where T : class
        {
            EnsureOpen();
            modules.Add(typeof(T), module ?? throw new ArgumentNullException(nameof(module)));
        }

        public bool TryGet<T>(out T module) where T : class
        {
            bool found = modules.TryGetValue(typeof(T), out var value);
            module = (T)value;
            return found;
        }

        void EnsureOpen()
        {
            if (closing != null) throw new ObjectDisposedException(nameof(TrafficFixture));
        }

        // Yield this operation before opening the next scene.
        public AsyncOperation Close()
        {
            modules.Clear();
            return closing ??= SceneManager.UnloadSceneAsync(Scene);
        }

        // WORKING_VALUE: synthetic coordinates in metres (east, north).
        static RouteGraph[] Build(Layout layout)
        {
            const byte ring = RouteGraph.FlagOneway | RouteGraph.FlagRoundabout;
            const byte one = RouteGraph.FlagOneway;
            Vector2 P(float x, float z) => new Vector2(x, z);
            switch (layout)
            {
                case Layout.Straight:
                    return new[] { Road(new[] { P(0,0), P(400,0) }, (0,1,0)) };
                case Layout.Junction:
                    var cross = Road(new[] { P(-80,0), P(0,0), P(80,0), P(0,80), P(0,-80) },
                        (0,1,0), (1,2,0), (1,3,0), (1,4,0));
                    cross.BuildLaneIndex(new byte[][] {
                        new byte[] { RouteGraph.LaneLeft, RouteGraph.LaneThrough | RouteGraph.LaneRight },
                        new byte[1], new byte[1], new byte[1] },
                        new[] { new byte[1], new byte[1], new byte[1], new byte[1] });
                    return new[] { cross };
                case Layout.Roundabout:
                    return new[] { Road(new[] { P(20,0), P(0,20), P(-20,0), P(0,-20),
                        P(80,0), P(0,80), P(-80,0), P(0,-80) },
                        (0,1,ring), (1,2,ring), (2,3,ring), (3,0,ring),
                        (4,0,0), (5,1,0), (6,2,0), (7,3,0)) };
                case Layout.Bay:
                    return new[] { Road(new[] { P(0,0), P(80,0), P(160,0), P(240,0), P(100,-5), P(140,-5) },
                        (0,1,0), (1,2,0), (2,3,0), (1,4,one), (4,5,one), (5,2,one)) };
                case Layout.TilePair:
                    var west = Road(new[] { P(-100,0), P(0,0) }, (0,1,0));
                    var east = Road(new[] { P(0,0), P(100,0) }, (0,1,0));
                    west.NodeFlags[1] = east.NodeFlags[0] = RouteGraph.FlagNodeBoundary;
                    return new[] { west, east };
                default:
                    throw new ArgumentOutOfRangeException(nameof(layout));
            }
        }

        static RouteGraph Road(Vector2[] nodes, params (int from, int to, byte flags)[] edges)
        {
            int n = edges.Length;
            var g = new RouteGraph {
                Version = 2, Names = new[] { "" }, NodePos = nodes, NodeFlags = new byte[nodes.Length],
                Min = nodes[0], Max = nodes[0], EdgeFrom = new int[n], EdgeTo = new int[n],
                EdgeFlags = new byte[n], EdgeClass = new byte[n], EdgeLength = new float[n],
                EdgeName = new ushort[n], EdgeMaxSpeed = new byte[n], EdgeMaxSpeedOsm = new bool[n],
                EdgeStart = new int[n + 1], Points = new Vector2[2 * n]
            };
            foreach (var p in nodes)
            {
                g.Min = Vector2.Min(g.Min, p);
                g.Max = Vector2.Max(g.Max, p);
            }
            var forward = new byte[n][];
            var backward = new byte[n][];
            for (int i = 0; i < n; i++)
            {
                var edge = edges[i];
                g.EdgeFrom[i] = edge.from;
                g.EdgeTo[i] = edge.to;
                g.EdgeFlags[i] = edge.flags;
                g.EdgeStart[i + 1] = 2 * (i + 1);
                g.Points[2 * i] = nodes[edge.from];
                g.Points[2 * i + 1] = nodes[edge.to];
                g.EdgeLength[i] = Vector2.Distance(nodes[edge.from], nodes[edge.to]);
                forward[i] = new byte[1];
                if (!g.IsOneway(i)) backward[i] = new byte[1];
            }
            g.BuildLaneIndex(forward, backward);
            g.BuildAdjacency();
            return g;
        }
    }
}
