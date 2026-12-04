using System.Globalization;
using System.Text.Json;
using Game.World.Streaming;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var input = JsonSerializer.Deserialize<Input>(File.ReadAllText(args.Single()),
    new JsonSerializerOptions { IncludeFields = true });
var graph = new TileGraph(input.Graph);
var settings = new StreamingSettings
{
    highContent = true,
    memoryBudgetMB = StreamingSettings.BudgetForTier("High", desktop: true),
};
int[] group = new[] { 16, 17, 18 }.Select(n => graph.IndexOf($"s8-zambrow-{n}")).ToArray();
Console.WriteLine("direction,scenario,t_s,station_m,speed_ms,current,t16,t17,t18,seam_in,seam_out,ready_all," +
                  "action,commands,budget_blocked,over_budget,resident_mb");
foreach (var route in input.Routes)
{
    Run(route, "nominal", delayed: false, guarded: false);
    Run(route, "delayed_baseline", delayed: true, guarded: false);
    Run(route, "delayed_guard", delayed: true, guarded: true);
}

void Run(Route route, string scenario, bool delayed, bool guarded)
{
    // Tick from WorldStreamer. Reaction, deceleration, reserve and fault delay are WORKING_VALUE.
    const double tick = 0.25, reaction = 1, brake = 3, reserve = 5, extraActivation = 12;
    double cruise = settings.maxSpeedMs;
    int start = graph.IndexOf(route.Approach);
    int target = graph.IndexOf(route.Departure);
    int middle = group[1];
    var policy = new StreamingPolicy(graph, settings);
    policy.InitResident(start);
    policy.SetPinned(start);
    var commands = new StreamCommand[graph.Count];
    var loadStart = new Dictionary<int, double>();
    var unloads = new List<int>();
    double s = route.Axis[0].S, v = cruise;
    double brakeAt = double.PositiveInfinity;
    bool resumed = false, waited = false, missedDeadline = false;
    double trigger = route.Limit - (cruise * (reaction + tick) + cruise * cruise / (2 * brake) + reserve);
    for (double t = 0; t <= 240; t += tick)
    {
        foreach (int i in unloads) policy.SetState(i, TileState.Unloaded);
        unloads.Clear();
        foreach (var (i, since) in loadStart)
        {
            double elapsed = t - since;
            double extra = delayed && i == target ? extraActivation : 0;
            if (policy.StateOf(i) == TileState.Loading && elapsed >= settings.loadTimeS)
                policy.SetState(i, TileState.Activating);
            if (policy.StateOf(i) == TileState.Activating && elapsed >= settings.LookAheadS + extra)
                policy.SetState(i, TileState.Ready);
        }

        bool AllReady() => group.All(i => policy.StateOf(i) == TileState.Ready);
        if (guarded && double.IsPositiveInfinity(brakeAt) && s >= trigger && !AllReady())
            brakeAt = t + reaction;
        if (guarded && v == 0 && !resumed)
        {
            waited = true;
            Require(s <= route.Limit - reserve + 1e-6, "Stop beyond the reserved margin");
            if (AllReady())
            {
                resumed = true;
                v = cruise; // Resume on the synthetic axis, with no simulation of vehicle dynamics.
            }
        }

        var (x, y, vx, vy) = Position(route.Axis, s, v);
        int count = policy.Decide(x, y, vx, vy, commands);
        foreach (var command in commands.AsSpan(0, count))
        {
            if (command.op == StreamOp.Load) loadStart[command.tile] = t;
            else unloads.Add(command.tile);
        }
        if (s >= route.Limit && s <= route.BridgeEnd && !AllReady())
        {
            missedDeadline = true;
            Require(!guarded, "Guarded drive entered before all three tiles were Ready");
        }
        bool Seam(int a, int b) => EdgeClosureRules.SeamReady(
            policy.StateOf(a), policy.StateOf(b), true, false);
        string action = resumed ? "resume" : v == 0 ? "hold" : t >= brakeAt ? "brake" :
            s >= trigger && !double.IsPositiveInfinity(brakeAt) ? "reaction" : "drive";
        string issued = string.Join('|', commands.Take(count).Select(c => $"{c.op}:{graph.Tiles[c.tile].id}"));
        Console.WriteLine($"{route.Name},{scenario},{t:F2},{s:F3},{v:F3},{graph.Tiles[policy.Current].id}," +
            $"{policy.StateOf(group[0])},{policy.StateOf(middle)},{policy.StateOf(group[2])}," +
            $"{Seam(start, middle)},{Seam(middle, target)},{AllReady()},{action},{issued}," +
            $"{policy.BudgetBlocked},{policy.OverBudget},{policy.ResidentMemoryMB():F1}");
        // Continue beyond the unload radius so the trace records the end of co-residency.
        if (s >= route.BridgeEnd + 1100)
        {
            Require(!delayed || (guarded ? waited && resumed : missedDeadline), $"Delay did not exercise {scenario}");
            return;
        }

        double deceleration = t >= brakeAt && !resumed ? brake : 0;
        double moving = deceleration > 0 ? Math.Min(tick, v / deceleration) : tick;
        s += moving * (v - deceleration * moving / 2);
        v = Math.Max(0, v - deceleration * moving);
    }
    throw new InvalidOperationException($"Pass did not finish: {route.Name}/{scenario}");
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static (double, double, float, float) Position(AxisPoint[] axis, double s, double speed)
{
    int i = Array.FindIndex(axis, 1, p => p.S >= s);
    if (i < 1) throw new ArgumentOutOfRangeException(nameof(s));
    var (s0, x0, y0) = axis[i - 1];
    var (s1, x1, y1) = axis[i];
    double u = (s - s0) / (s1 - s0), dx = x1 - x0, dy = y1 - y0;
    double length = Math.Sqrt(dx * dx + dy * dy);
    return (x0 + u * dx, y0 + u * dy, (float)(dx * speed / length), (float)(dy * speed / length));
}

record Input(TileGraphData Graph, Route[] Routes);
record Route(string Name, string Approach, string Departure, double Limit, double BridgeEnd, AxisPoint[] Axis);
record AxisPoint(double S, double X, double Y);
