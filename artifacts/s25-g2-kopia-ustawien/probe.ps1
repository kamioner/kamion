param([switch]$Before)
$ErrorActionPreference='Stop'
if (![Environment]::Is64BitProcess -or !$IsWindows) {throw 'Requires Windows x64 PowerShell 7'}
$dir='game/Assets/_Project/Core/Settings'
$src=Get-Content "$dir/PcSettingsStore.cs" -Raw
if($Before){$src=(git show "49e99845a490cd856d6cfcef67fd4998707821a0:$dir/PcSettingsStore.cs") -join "`n"}
$src=$src.Replace('w.Write(json);','Probe.Step("tmp"); w.Write(json); Probe.Step("write");').Replace('w.Flush();','w.Flush(); Probe.Step("writerFlush");')
# Instrument only the compiled in-memory copy. Inject refusal and stop after each mutation.
$src=$src.Replace('File.Replace(', 'Probe.Replace(').Replace('File.Move(', 'Probe.Move(').Replace('File.Delete(', 'Probe.Delete(').Replace('fs.Flush(true);','fs.Flush(true); Probe.Step("flush");')
foreach($file in 'UserJson','PcSettingsData'){
 $src+="`n"+(Get-Content "$dir/$file.cs" -Raw)
}
$usings=[regex]::Matches($src,'(?m)^using [\w.]+;').Value | Sort-Object -Unique
$src=($usings -join "`n")+"`n"+($src -replace '(?m)^using [\w.]+;','')
Add-Type -TypeDefinition ($src+@"
namespace UnityEngine {
 public static class Mathf {
 public static bool Approximately(float a,float b)=>a==b;
 public static float Round(float a)=>MathF.Round(a);
 public static float Clamp(float a,float b,float c)=>Math.Clamp(a,b,c);
 public static int Clamp(int a,int b,int c)=>Math.Clamp(a,b,c);
 }
 public static class PlayerPrefs {
 public static bool HasKey(string k)=>false;
 public static int GetInt(string k,int v)=>v;
 public static string GetString(string k,string v)=>v;
 public static float GetFloat(string k,float v)=>v;
 }
 public static class JsonUtility {
 static System.Text.Json.JsonSerializerOptions opts=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
 public static string ToJson(object o,bool pretty)=>System.Text.Json.JsonSerializer.Serialize(o,opts);
 public static void FromJsonOverwrite(string s,Game.Core.Settings.PcSettingsData d){
 var parsed=System.Text.Json.JsonSerializer.Deserialize<Game.Core.Settings.PcSettingsData>(s,opts);
 foreach(var f in d.GetType().GetFields(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance)) f.SetValue(d,f.GetValue(parsed));
 }}
}
public static class Probe {
 public static int stop;
 public static string trace;
 public static void Step(string s){trace+=" "+s;if(--stop==0) throw new Exception("STOP");}
 public static void Replace(string a,string b,string c,bool d){Step("refuseReplace");throw new IOException();}
 public static bool denyFinal;
 public static void Move(string a,string b){
  if(denyFinal && a.EndsWith(".tmp")){trace+=" denyFinal";throw new IOException("STOP");}
  File.Move(a,b);Step("move"+Path.GetExtension(b));
 }
 public static void Delete(string a){File.Delete(a);Step("delete"+Path.GetExtension(a));}
}
"@)
$fail=0
foreach($i in 0..15){
 [Probe]::denyFinal=$i -eq 0
 $p=Join-Path $PSScriptRoot ([guid]::NewGuid().ToString('N'))
 [IO.Directory]::CreateDirectory($p)|Out-Null
 try {
 $store=[Game.Core.Settings.PcSettingsStore]::new($p,$null)
 [IO.File]::WriteAllText($store.FilePath,'{broken')
 [IO.File]::WriteAllText($store.BackupPath,'{"schemaVersion":9,"fpsCap":75,"future":123}')
 [IO.File]::WriteAllText($store.CorruptPath,'old')
 $d=[Game.Core.Settings.PcSettingsData]::Defaults()
 $d.fpsCap=120
 [Probe]::stop=$i
 [Probe]::trace=''
 $ok=$true
 try {$store.Save($d)}catch {if($_.Exception.GetBaseException().Message -ne 'STOP'){throw};$ok=$false}
 $trace=[Probe]::trace
 [Probe]::stop=-1
 $r=$null
 $v=[Game.Core.Settings.PcSettingsStore]::new($p,$null).Load([ref]$r)
 $path=if($r.Source -eq 'Backup'){$store.BackupPath}else{$store.FilePath}
 $future=[IO.File]::Exists($path) -and ([IO.File]::ReadAllText($path) | ConvertFrom-Json).future -eq 123
 $bad=[IO.File]::ReadAllText($store.CorruptPath) -eq '{broken'
 "save=$ok trace=$trace restart=$($r.Source) fps=$($v.fpsCap) schema=$($r.FileSchemaVersion) future=$future bad=$bad"
 if(!$bad -or !$future -or $r.FileSchemaVersion -ne 9 -or $v.fpsCap -notin 75,120 -or ($ok -and $v.fpsCap -ne 120)){$fail++}
 if($ok){
  if(!$trace.Contains('refuseReplace') -or !$trace.Contains('move.json')){throw 'Missing fallback'}
  break
 }
 } finally { [IO.Directory]::Delete($p,$true) }
}
if(!$ok){throw 'No successful save'}
"fail=$fail"
exit $fail
