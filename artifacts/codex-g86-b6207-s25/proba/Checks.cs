using Game.Gameplay;
using System;
using static Game.Gameplay.GelatoStops;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes in simulation minutes.
    public partial class Probe
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;


        public void MidnightWaitAndExactClosing()
        {
            var route = new[] { new Stop("Z", 8, 1445, 1450, 5), new Stop("A", 4, 1440, 1456, 2) };
            var r = Evaluate(1430, route, Both);
            Equal(Outcome.Feasible, r.Status);
            Equal(2, r.Visits.Count);
            Equal(1438L, r.Visits[0].Arrival);
            Equal(7L, r.Visits[0].WaitMinutes);
            Equal(1445L, r.Visits[0].ServiceStart);
            Equal(1450L, r.Visits[0].Finish);
            Equal(1454L, r.Visits[1].Arrival);
            Equal(0L, r.Visits[1].WaitMinutes);
            Equal(1456L, r.Visits[1].Finish);
            Equal(null, r.FirstLateId);
            Equal(0L, r.LateMinutes);
        }


        public void FirstOverrunInRouteOrderIsRepeatable()
        {
            var route = new[] { new Stop("B", 0, 0, 4, 4), new Stop("Z", 2, 0, 8, 3),
                new Stop("A", 1, 0, 8, 2) };
            var copy = (Stop[])route.Clone();
            var r = Evaluate(0, route, Both);
            Equal(Outcome.Late, r.Status);
            Equal("Z", r.FirstLateId);
            Equal(1L, r.LateMinutes);
            Equal(12L, r.Visits[2].Finish);
            var repeat = Evaluate(0, route, Both);
            Equal(r.Status, repeat.Status);
            Equal(r.FirstLateId, repeat.FirstLateId);
            Equal(r.LateMinutes, repeat.LateMinutes);
            for (int i = 0; i < route.Length; i++)
            {
                Equal(copy[i], route[i]);
                Equal(r.Visits[i], repeat.Visits[i]);
            }
        }


        public void ArrivalAtClosingIsLate()
        {
            var r = Evaluate(5, new[] { new Stop("S", 0, 0, 5, 2) }, Both);
            Equal(Outcome.Late, r.Status);
            Equal(2L, r.LateMinutes);
        }


        public void CargoGatePrecedesRouteValidation()
        {
            var route = new[] { new Stop("S", 0, 0, 1, 1) };
            Equal(Outcome.Unknown, Evaluate(-1, null, null).Status);
            Equal(Outcome.Unknown, Evaluate(0, route, (CargoFit.Feature)8).Status);
            Equal(0, Evaluate(0, route, null).Visits.Count);
            foreach (var feature in new[] { CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration,
                CargoFit.Feature.None })
            {
                Equal(Outcome.Incompatible, Evaluate(-1, null, feature).Status);
                Equal(0, Evaluate(0, route, feature).Visits.Count);
            }
            Equal(Outcome.Feasible, Evaluate(0, route, Both).Status);
        }


        public void RejectsInvalidInputsEvenAfterLateStop()
        {
            var s = new Stop("S", 0, 0, 1, 2);
            Equal(Outcome.InvalidData, Evaluate(-1, new[] { s }, Both).Status);
            Equal(Outcome.InvalidData, Evaluate(0, null, Both).Status);
            Equal(Outcome.InvalidData, Evaluate(0, new Stop[0], Both).Status);
            foreach (var bad in new[] { s, new Stop(null, 0, 0, 1, 1), new Stop(" ", 0, 0, 1, 1),
                new Stop(" x", 0, 0, 1, 1), new Stop("x", -1, 0, 1, 1), new Stop("x", 0, -1, 1, 1),
                new Stop("x", 0, 1, 1, 1), new Stop("x", 0, 2, 1, 1), new Stop("x", 0, 0, 1, 0),
                new Stop("x", 0, 0, 1, -1) })
            {
                var r = Evaluate(0, new[] { s, bad }, Both);
                Equal(Outcome.InvalidData, r.Status);
                Equal(0, r.Visits.Count);
            }
            Equal(Outcome.Late, Evaluate(0, new[] { s, new Stop("s", 0, 0, 4, 1) }, Both).Status);
        }


        public void ChecksBothAdditionsAtLongLimit()
        {
            var route = new[] { new Stop("S", 1, 0, long.MaxValue, 1) };
            Equal(Outcome.Feasible, Evaluate(long.MaxValue - 2, route, Both).Status);
            Equal(Outcome.InvalidData, Evaluate(long.MaxValue - 1, route, Both).Status);
            Equal(Outcome.InvalidData, Evaluate(long.MaxValue, route, Both).Status);
        }
    }
}
