param([string]$Source='game/Assets/_Project/UI/Navigation/NavTrip.cs')
$s=Get-Content $Source -Raw
$methods=$s.Substring($s.IndexOf('public int IndexOf('),$s.IndexOf('public void ReplanRemaining')-$s.IndexOf('public int IndexOf('))
Add-Type "public class Probe {
public class Leg { public string RegionId; }
public Leg[] Legs = System.Array.ConvertAll(new[]{`"A`",`"B`",`"C`",`"D`",`"B`",`"E`"}, id=>new Leg{RegionId=id});
public int Current {get;private set;}=-1;
public bool Strict;
$methods
}"
foreach($samples in 'ABCDBE','ABCCBBE','ABCXXBE','ABCDBXBE','ABCDBED','ABCBE'){
 $p=[Probe]::new()
 $p.Strict=$samples -eq 'ABCBE'
 "samples=$samples strict=$($p.Strict)"
 foreach($id in $samples.ToCharArray()){
  $p.SetCurrent([string]$id)
  $i=$p.Current
  $next=if($i -ge 0 -and $i+1 -lt $p.Legs.Length){$p.Legs[$i+1].RegionId}else{'-'}
  "$id $i $next"
 }
}
