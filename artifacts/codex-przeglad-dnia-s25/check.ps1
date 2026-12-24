$ErrorActionPreference='Stop'
$base=Get-Content tools/streaming-check/check-logic.ps1 -Raw
$shim=$base.Substring($base.IndexOf('$shim ='),$base.IndexOf('$code = $shim')-$base.IndexOf('$shim ='))
$shim=$shim.Substring($shim.IndexOf('using System;'))
$code=$shim.Substring(0,$shim.LastIndexOf('"@')).Replace('using Game.Gameplay;', 'using System.Reflection;')
foreach($name in 'TileGraph','AxleResidency','StreamingPolicy'){
 $code+="`n"+((Get-Content "game/Assets/_Project/World/Runtime/Streaming/$name.cs" -Raw) -replace '(?m)^using [^\n]+\n','')
}
$t=Get-Content game/Assets/_Project/Tests/EditMode/StreamingWorkSchedulingTests.cs -Raw
$t=$t.Substring($t.IndexOf('static StreamingPolicy Corner'))
$code+='public class Checks {'+$t.Substring(0,$t.IndexOf('public void PeriodicScreenshots')).TrimEnd().TrimEnd('[Test]'.ToCharArray())+'}'
Add-Type -TypeDefinition $code
$obj=[Checks]::new()
foreach($m in $obj.GetType().GetMethods()){
 if($m.DeclaringType -eq [Checks]){ $m.Invoke($obj,@()); "PASS $($m.Name)" }
}
