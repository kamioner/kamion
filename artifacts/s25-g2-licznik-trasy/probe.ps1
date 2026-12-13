$code = Get-Content game/Assets/_Project/UI/CabDisplays/CabDisplaySource.cs
$lines = ($code | Where-Object { $_ -match '^\s*(double dt = double.IsNaN|m_LastTime = time|double dKm =|OdometerKm \+=|if \(Math.Abs\(model.SpeedForward\) >)' }) -join "`n"
Add-Type @"
using System;
public class TripProbe {
 public double OdometerKm=184327, TripKm, DrivingSeconds, SpeedForward;
 double m_LastTime=double.NaN;
 public void Sample(double time, double speed) {
 var model=this; SpeedForward=speed;
 $lines
 }
}
"@
foreach ($step in 0.125,1) {
 $p=[TripProbe]::new()
 $p.Sample(0,20)
 for ($i=$step;$i -le 72;$i+=$step) {
   $v=if ($i -le 60){20}elseif ($i -le 68){0}else{-5}
   $p.Sample($i,$v)
 }
 "step=$step ref=1.22km,64s trip=$($p.TripKm.ToString('R')) odoDelta=$(($p.OdometerKm-184327).ToString('R')) seconds=$($p.DrivingSeconds)"
}
$p=[TripProbe]::new()
foreach ($i in 10,13,13,11,11.5) {
 $p.Sample($i,20)
 "t=$i km=$($p.TripKm) seconds=$($p.DrivingSeconds)"
}
