using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;

var days = CompanyDaySeries.Project(1, 0m, Array.Empty<CashReconciliation.CashEvent>(), TimeSpan.FromDays(5));
var observed = new Dictionary<int, decimal> { [3] = 0m };
Console.WriteLine("WORKING_VALUE: firstDay=1, opening=0 PLN, events=[], midnight=5, external[3]=0 PLN");
Console.WriteLine("Day.ObservedClosingPln: " + string.Join(", ", days.Select(d => $"{d.SimulationDay}={d.ObservedClosingPln?.ToString() ?? "null"}")));
