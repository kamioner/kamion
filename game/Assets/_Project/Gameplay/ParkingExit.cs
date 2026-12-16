using Game.Core.Navigation;
using UnityEngine;

namespace Game.Gameplay
{
    public sealed class ParkingExit
    {
        public enum Result { WrongDirection, TruckRestricted, NoRoute, Ok }

        readonly RoutePlanner planner;
        readonly RoutePath candidate;

        public ParkingExit(RouteGraph graph)
        {
            planner = new RoutePlanner(graph) { StrictCargo = true, CargoGoalIsDelivery = false };
            candidate = RoutePath.For(graph);
        }

        // Each directed ID describes travel from a parking gate towards the road.
        // On refusal the output is empty, even when reusing a previous successful route.
        public Result Plan(Vector2 parking, int[] gates, TruckLimits truck, Vector2 goal, RoutePath path)
        {
            path.Clear();
            planner.Truck = truck;
            var g = planner.Graph;
            var result = Result.WrongDirection;
            float best = float.PositiveInfinity;
            foreach (int d in gates)
            {
                int e = RouteGraph.EdgeOf(d);
                if (g.IsOneway(e) && RouteGraph.Reversed(d)) continue;
                if (result == Result.WrongDirection) result = Result.TruckRestricted;
                if ((g.EdgeFlags[e] & (RouteGraph.FlagNoTruck | RouteGraph.FlagHgvDestination)) != 0 ||
                    truck.Exceeded(g, e) != LimitKind.None) continue;

                if (result == Result.TruckRestricted) result = Result.NoRoute;
                var start = g.NodePos[g.StartNode(d)];
                float distance = (parking - start).sqrMagnitude;
                if (distance >= best) continue;
                var forward = g.DirectionAt(d, 0f, 1f);
                float heading = Mathf.Atan2(forward.x, forward.y) * Mathf.Rad2Deg;
                // Snap can select a neighbouring road at a shared node.
                if (planner.Plan(start, heading, goal, candidate) != PlanStatus.Ok ||
                    candidate.DirectedCount == 0 || candidate.Directed[0] != d) continue;

                path.CopyFrom(candidate);
                best = distance;
                result = Result.Ok;
            }
            return result;
        }
    }
}
