using System;
using System.Collections.Generic;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Q10ForestTests
    {
        [TestCase("109-078")]
        [TestCase("121-090")]
        public void RecordsSurviveReloadWithoutRoadOrDuplicate(string tile)
        {
            string dir = Environment.GetEnvironmentVariable("KTL_INPUT")
                ?? Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("KTL_INPUT required");
            var catalog = new KtlCatalog(dir);
            string id = "podlaskie-" + tile;
            List<string> first = null;
            for (int pass = 0; pass < 2; pass++)
            {
                var go = WorldStreamer.KtlRootFactory(id, catalog.Read(id, KtlCatalog.Hash(KtlCatalog.Library), default));
                try
                {
                    var owner = go.GetComponent("KtlRoot");
                    var rows = (List<string>)owner.GetType().GetField("Q10ForestRecords").GetValue(owner);
                    Assert.Greater(rows.Count, 0, id);
                    var keys = new HashSet<string>();
                    int canopy = 0, shrubs = 0, tufts = 0;
                    foreach (string row in rows)
                    {
                        var f = row.Split(',');
                        Assert.IsTrue(keys.Add(f[0]), "duplicate " + f[0]);
                        if (f[0].EndsWith(":canopy")) canopy++;
                        if (f[0].EndsWith(":shrub")) shrubs++;
                        if (f[0].EndsWith(":tuft")) tufts++;
                        float x = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture);
                        float z = float.Parse(f[4], System.Globalization.CultureInfo.InvariantCulture);
                        Assert.LessOrEqual(Mathf.Abs(x), 1024f);
                        Assert.LessOrEqual(Mathf.Abs(z), 1024f);
                    }
                    Assert.Greater(canopy, 0, id + " canopy");
                    Assert.Greater(shrubs + tufts, 0, id + " second layer");
                    var blocked = owner.GetType().GetMethod("Q10ForestBlocked",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    Assert.NotNull(blocked);
                    var mathType = owner.GetType().Assembly.GetType("TileLab.Q10ForestMath");
                    Assert.NotNull(mathType);
                    float shrubPad = (float)mathType.GetField("ShrubRoadPadM").GetRawConstantValue();
                    float tuftPad = (float)mathType.GetField("TuftRoadPadM").GetRawConstantValue();
                    foreach (string row in rows)
                    {
                        var f = row.Split(',');
                        if (f[0].EndsWith(":canopy")) continue;
                        float x = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture);
                        float z = float.Parse(f[4], System.Globalization.CultureInfo.InvariantCulture);
                        float radius = f[0].EndsWith(":shrub") ? shrubPad
                            : f[0].EndsWith(":tuft") ? tuftPad : 0.2f;
                        Assert.IsFalse((bool)blocked.Invoke(owner, new object[] { x, z, radius }), "road or water " + row);
                    }
                    var instances = go.GetComponent<WorldInstances>();
                    Assert.IsTrue(instances && instances.set && instances.set.matrices.Length > 0);
                    if (first == null) first = new List<string>(rows);
                    else CollectionAssert.AreEqual(first, rows, id + " reload");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }
    }
}
