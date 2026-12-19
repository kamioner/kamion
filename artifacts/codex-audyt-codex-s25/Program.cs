using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
foreach(var s in new[]{@"{""version"":1}",@"{""version"":2,""version"":1}",@"{""version"":1,""version"":2}"})
    Console.WriteLine(s+" "+SaveVersionGate.Check(s,1));
var p=Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".bin");
var l=new DeliveryLedger(p);
var id=l.Accept("test",0m);
Console.WriteLine(l.ConfirmUnload(id,100m)+" "+l.ConfirmUnload(id,100m)+" saldo="+l.Read().Balance);
var b=File.ReadAllBytes(p);
b[b.Length-16]^=1;
File.WriteAllBytes(p,b);
Console.WriteLine("bitflip saldo="+l.Read().Balance);
var x=new float[256];
x[0]=float.NaN;
x[1]=float.PositiveInfinity;
new BusLimiter().Process(x,1,48000);
Console.WriteLine("nonfinite="+Array.FindAll(x,v=>!float.IsFinite(v)).Length);
