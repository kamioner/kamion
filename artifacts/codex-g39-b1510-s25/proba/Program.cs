using System;
using Game.Gameplay;
using Bay = (double Length, double Width);

Bay[] empty = Array.Empty<Bay>();
Bay[] small = { (11, 2.99) };
Bay[] fit = { (9, 3), (11, 3) };
Bay[][] route = { empty, small, null, small, empty, fit, empty, small, empty };
Console.WriteLine("WORKING_VALUE m: truck 10 x 2, margin 1; E=[], S=[11x2.99], ?=null, F=[9x3,11x3]");
Console.WriteLine("route: E S ? S E F E S E");
foreach (var stop in route)
    Console.Write(stop == null ? "? " : Array.Exists(stop, b =>
        TruckBayFit.Fits(b.Length, b.Width, 10, 2, 1)) ? "yes " : "no ");
Console.WriteLine();
