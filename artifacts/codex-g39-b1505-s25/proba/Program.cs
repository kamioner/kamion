using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;

var dock = new F(0,0,0,4,10);
var far = new F(20,0,0,4,10);
Console.WriteLine("WORKING_VALUE (x,z,yaw,width,length) m/rad: Z=A=(0,0,0,4,10), B=(20,0,0,4,10); assigned Z");
foreach (double x in new[]{1.25,1.26,20})
{
    var trailer = new F(x,0,0,2,8);
    Console.WriteLine($"({x},0,0,2,8) tol=0.25 Fits Z,B,A: {DockEnvelope.Fits(dock,trailer,.25)}, {DockEnvelope.Fits(far,trailer,.25)}, {DockEnvelope.Fits(dock,trailer,.25)}");
}
var checks = new Game.Tests.EditMode.B1505Tests();
checks.EdgeOverlapPreservesOrderAndDoesNotConfirm();
checks.AssignmentAndGeometryAreIndependent();
checks.RejectsInvalidDataEvenOutsideMatchingDocks();
Console.WriteLine("PASS all");
