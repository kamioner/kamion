$ErrorActionPreference='Stop'
$m='game/Assets/_Project/UI/Navigation/FullMapView.cs'
$src=Get-Content $m -Raw
$cycle=[regex]::Match($src,'(?s)public void CycleTrip\(\).*?\n        }').Value
$show=[regex]::Match($src,'(?s)bool trips = .*?;').Value
Add-Type @"
using System;
public class Probe {
 public Probe m_Nav, Trip;
 public string Id="cargo", requested="none";
 public string[] TripIds;
 public Action<string> RequestTrip;
 public int m_StateKey; public bool m_Dirty, Strict=true;
 public bool Visible(){ $show return trips; }
 $cycle
 public static string Run(string[] ids){
 var p=new Probe{TripIds=ids}; p.m_Nav=p.Trip=p; p.RequestTrip=id=>p.requested=id??"clear";
 p.CycleTrip(); return "cargo ["+string.Join(",",ids)+"] visible="+p.Visible()+" requested="+p.requested;
 }
}
"@
[Probe]::Run(@()); [Probe]::Run(@("ordinary")); [Probe]::Run(@("cargo","ordinary"))
