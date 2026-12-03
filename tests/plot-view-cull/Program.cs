using System;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Editor.VisualQA;
using Game.World;
using UnityEngine;
using UnityEngine.Rendering;

// Exercise the linked production sources with an in-frustum mesh per renderer.
// Distance is to the edge of each synthetic bound, with cameras at the origin.
const float plotDistance = 60f;
int failures = 0;
var main = new Camera();
var mirror = new Camera { ExtraView = true };
Console.WriteLine("order\tphase\tcamera\texpected\trendered\testimated");

foreach (bool shortFirst in new[] { true, false })
{
    string order = shortFirst ? "short-long" : "long-short";
    var shortPlot = Plot(plotDistance);
    var longPlot = Plot(plotDistance);
    var shortFar = Plot(90f);
    var longFar = Plot(90f);
    var boundary = Plot(20f);
    var preHidden = Plot(90f);
    preHidden.forceRenderingOff = true;
    var shortRoot = new PlotViewCull { extraViewRangeM = 20f, renderers = new Renderer[] { shortPlot, shortFar, boundary } };
    var longRoot = new PlotViewCull { extraViewRangeM = 80f, renderers = new Renderer[] { longPlot, longFar, preHidden } };
    var first = shortFirst ? shortRoot : longRoot;
    var last = shortFirst ? longRoot : shortRoot;
    var meshes = new[] { shortPlot, longPlot, shortFar, longFar, boundary, preHidden };
    UnityEngine.Object.Meshes = meshes;
    Lifecycle(first, "OnEnable");
    Lifecycle(last, "OnEnable");

    CheckViews(order, "both", meshes, false, true, false, false, true, false);
    Lifecycle(last, "OnDisable");
    // Disabling the cull component leaves its renderer available to the estimator and to rendering.
    CheckViews(order, "last-disabled", meshes, !shortFirst, true, !shortFirst, shortFirst, true, false);
    Lifecycle(last, "OnEnable");
    CheckViews(order, "last-reenabled", meshes, false, true, false, false, true, false);
    PlotViewCull.Enabled = false;
    CheckViews(order, "switch-off", meshes, true, true, true, true, true, false);
    PlotViewCull.Enabled = true;
    Lifecycle(last, "OnDisable");
    Lifecycle(first, "OnDisable");
}

// WorldSceneBuilder assigns the renderers after AddComponent has invoked OnEnable.
var lateRoot = new PlotViewCull { extraViewRangeM = 20f };
Lifecycle(lateRoot, "OnEnable");
var latePlot = Plot(plotDistance);
lateRoot.renderers = new Renderer[] { latePlot };
UnityEngine.Object.Meshes = new[] { latePlot };
try
{
    var estimate = Count(mirror);
    RenderPipelineManager.Begin(mirror);
    Check(estimate == 0 && latePlot.forceRenderingOff, "late assignment: cull and estimate");
    Lifecycle(lateRoot, "OnDisable");
    Check(!latePlot.forceRenderingOff, "late assignment: restore on disable during render");
}
catch (Exception error)
{
    Check(false, "late assignment: " + error.GetType().Name);
    Lifecycle(lateRoot, "OnDisable");
}

Console.Error.WriteLine($"Failures: {failures}");
return failures == 0 ? 0 : 1;

static MeshRenderer Plot(float distance) => new() { bounds = new Bounds(distance) };

static void Lifecycle(PlotViewCull root, string method) =>
    typeof(PlotViewCull).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(root, null);

static int Count(Camera camera)
{
    string estimate = SceneStats.Estimate(camera, 1000f, 1, "probe");
    var match = Regex.Match(estimate, @"objects=(\d+) drawsEst=(\d+) shadowDrawsEst=(\d+) trisK=\d+ trisExact=(\d+)");
    if (!match.Success)
        throw new InvalidOperationException(estimate);
    int objects = int.Parse(match.Groups[1].Value);
    if (int.Parse(match.Groups[2].Value) != objects || int.Parse(match.Groups[3].Value) != objects ||
        int.Parse(match.Groups[4].Value) != 2 * objects)
        throw new InvalidOperationException(estimate);
    return objects;
}

void Check(bool ok, string description)
{
    if (ok) return;
    failures++;
    Console.Error.WriteLine("FAIL " + description);
}

void CheckViews(string order, string phase, MeshRenderer[] meshes, params bool[] mirrorVisible)
{
    CheckView(order, phase, "main", main, meshes, new[] { true, true, true, true, true, false });
    CheckView(order, phase, "mirror", mirror, meshes, mirrorVisible);
}

void CheckView(string order, string phase, string label, Camera camera, MeshRenderer[] meshes, bool[] expected)
{
    int estimate = Count(camera);
    var estimatedVisible = new bool[meshes.Length];
    for (int i = 0; i < meshes.Length; i++)
    {
        UnityEngine.Object.Meshes = new[] { meshes[i] };
        estimatedVisible[i] = Count(camera) == 1;
    }
    UnityEngine.Object.Meshes = meshes;
    int drawn = 0;
    int wanted = 0;
    bool matches = true;
    RenderPipelineManager.Begin(camera);
    for (int i = 0; i < meshes.Length; i++)
    {
        bool visible = !meshes[i].forceRenderingOff;
        if (visible) drawn++;
        if (expected[i]) wanted++;
        matches &= visible == estimatedVisible[i];
        Check(visible == expected[i], $"{order}/{phase}/{label}: renderer {i} visibility");
    }
    matches &= Count(camera) == drawn;
    RenderPipelineManager.End(camera);
    for (int i = 0; i < meshes.Length; i++)
        Check(meshes[i].forceRenderingOff == (i == meshes.Length - 1), $"{order}/{phase}/{label}: renderer {i} restore");
    Check(matches && drawn == estimate, $"{order}/{phase}/{label}: estimate {estimate}, drawn {drawn}");
    Console.WriteLine($"{order}\t{phase}\t{label}\t{wanted}\t{drawn}\t{estimate}");
}
