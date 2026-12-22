using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class Wave25B622Tests
{
    // WORKING_VALUE: synthetic geometry, repetitions, deadline and tick budgets.
    const int Parts = 8, Cycles = 20;
    const double TimeoutSeconds = 15;
    enum Scenario { Empty, BeforeAttach, Partial, Unload }

    sealed class Generation
    {
        readonly object scheduler;
        readonly Type type = Type.GetType("TileLab.TileScheduler, TileLab", true);
        readonly FieldInfo pending;
        readonly List<Mesh> meshes = new();
        readonly List<GameObject> nodes = new();
        readonly GameObject root;
        readonly double deadline = Time.realtimeSinceStartupAsDouble + TimeoutSeconds;

        public Generation(GameObject root)
        {
            this.root = root;
            scheduler = Activator.CreateInstance(type, new object[] { root.transform });
            pending = type.GetField("pending", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        bool Flag(string name) => (bool)type.GetProperty(name).GetValue(scheduler);
        void Call(string name, params object[] args) => type.GetMethod(name).Invoke(scheduler, args);

        void Tick(double budget)
        {
            if (Time.realtimeSinceStartupAsDouble >= deadline)
                Assert.Fail("TileScheduler timeout before Tick");
            Call("Tick", budget);
            if (Time.realtimeSinceStartupAsDouble >= deadline)
                Assert.Fail("TileScheduler timeout after Tick");
        }

        public void Run(Scenario phase, Material material)
        {
            if (phase == Scenario.Empty) return;
            for (int i = 0; i < Parts; ++i)
            {
                var origin = Vector3.right * (2 * i);
                Call("Enqueue", new List<Vector3> { origin, origin + Vector3.forward, origin + Vector3.right },
                    new List<int> { 0, 1, 2 }, material, true, null, null, null);
            }
            Call("Seal");
            // First atomic operation creates a mesh even with a tiny budget.
            Tick(1e-9);
            if (phase == Scenario.Partial)
            {
                while (Flag("Busy") && root.transform.childCount < 2) Tick(1e-9);
            }
            if (phase == Scenario.Unload)
                while (Flag("Busy")) Tick(3);

            // Keep native handles across deferred Destroy, including unattached meshes.
            foreach (Transform child in root.transform)
            {
                nodes.Add(child.gameObject);
                meshes.Add(child.GetComponent<MeshFilter>().sharedMesh);
            }
            foreach (object part in (IEnumerable)pending.GetValue(scheduler))
            {
                var mesh = (Mesh)part.GetType().GetField("Mesh").GetValue(part);
                if (mesh && !meshes.Contains(mesh)) meshes.Add(mesh);
            }
            Assert.That(meshes, Is.Not.Empty);
            Assert.That(Flag("Ready"), Is.EqualTo(phase == Scenario.Unload));
            if (phase == Scenario.BeforeAttach) Assert.That(nodes.Count, Is.Zero);
            if (phase == Scenario.Partial) Assert.That(nodes.Count, Is.InRange(2, Parts - 1));
            if (phase == Scenario.Unload) Assert.That(nodes.Count, Is.EqualTo(Parts));
            Call("Cancel");
            while (Flag("Busy")) Tick(3);
            Assert.That(Flag("Cancelled"), Is.True);
            Assert.That(Flag("Ready"), Is.False);
        }

        public int LiveMeshes => meshes.FindAll(m => m != null).Count;
        public int LiveNodes => Math.Max(root.transform.childCount, nodes.FindAll(n => n != null).Count);

        public void Cleanup()
        {
            try
            {
                if (Flag("Busy") || Flag("Ready"))
                {
                    Call("Cancel");
                    while (Flag("Busy") && Time.realtimeSinceStartupAsDouble < deadline) Tick(3);
                }
            }
            finally
            {
                foreach (object part in (IEnumerable)pending.GetValue(scheduler))
                {
                    var orphan = (Mesh)part.GetType().GetField("Mesh").GetValue(part);
                    if (orphan && !meshes.Contains(orphan)) Object.Destroy(orphan);
                }
                foreach (var mesh in meshes) if (mesh) Object.Destroy(mesh);
                foreach (var node in nodes) if (node) Object.Destroy(node);
                Object.Destroy(root);
            }
        }
    }

    [UnityTest]
    public IEnumerator RepeatedTurnaroundsReleaseGeometry()
    {
        var folder = Environment.GetEnvironmentVariable("B622_OUTPUT") ??
            Path.Combine(Application.temporaryCachePath, "B622");
        Directory.CreateDirectory(folder);
        string mode = Application.isEditor ? "editor" : "player";
        string path = Path.Combine(folder, mode + ".csv");
        Debug.Log("B-622 WORKING_VALUE " + path);
        using var csv = new StreamWriter(path, false) { AutoFlush = true };
        csv.WriteLine("mode,cycle,phase,allocated_bytes,reserved_bytes,meshes,objects");
        var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
        try
        {
            // Warm up every path, then measure separate series for per-phase slopes.
            for (int pass = 0; pass < 2; ++pass)
            foreach (Scenario phase in Enum.GetValues(typeof(Scenario)))
            for (int cycle = pass; cycle <= pass * Cycles; ++cycle)
            {
                var root = new GameObject("B622");
                Generation generation = null;
                try
                {
                    generation = new Generation(root);
                    generation.Run(phase, material);
                    yield return null;
                    yield return null;
                    int meshes = generation.LiveMeshes, nodes = generation.LiveNodes;
                    long allocated = Profiler.GetTotalAllocatedMemoryLong();
                    long reserved = Profiler.GetTotalReservedMemoryLong();
                    csv.WriteLine($"{mode},{cycle},{phase},{allocated},{reserved},{meshes},{nodes}");
                    Assert.That(meshes, Is.Zero, $"{phase} cycle {cycle}");
                    Assert.That(nodes, Is.Zero, $"{phase} cycle {cycle}");
                }
                finally
                {
                    if (generation != null) generation.Cleanup();
                    else Object.Destroy(root);
                }
                yield return null;
            }
        }
        finally { Object.Destroy(material); }
    }
}
