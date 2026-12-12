$src=Get-Content game/Assets/_Project/UI/Settings/PcSettingsPanel.cs -Raw
$methods=$src.Substring($src.IndexOf('public static void WireNavigation')).Split('// ---',[StringSplitOptions]::None)[0]
Add-Type @"
using System;
using System.Linq;
using System.Collections.Generic;
namespace UnityEngine.UI {public struct Navigation {
public enum Mode { Explicit }
public Mode mode;
public Selectable selectOnLeft,selectOnRight,selectOnUp,selectOnDown;
}}
public class Selectable {
public UnityEngine.UI.Navigation navigation;
public bool enabled=true;
public bool IsInteractable()=>enabled;
public bool IsActive()=>true;
}
public static class Graph {
static class Mathf {
public static int RoundToInt(float x)=>(int)Math.Round(x);
public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
}
$methods
public static void Run(){
foreach(bool sync in new[]{false,true})
foreach(bool dirty in new[]{false,true}){
var rows=new[]{5,2,3,2,2,2,3}.Select(n=>Enumerable.Range(0,n).Select(_=>new Selectable()).ToArray()).ToArray();
foreach(var b in rows[4]) b.enabled=!sync;
rows[6][2].enabled=dirty;
WireNavigation(rows);
var seen=new List<Selectable>{rows[1][0]};
int invalid=0;
for(int i=0;i<seen.Count;i++){
var n=seen[i].navigation;
foreach(var b in new[]{n.selectOnUp,n.selectOnDown,n.selectOnLeft,n.selectOnRight}){
if(b==null) continue;
if(!b.enabled) invalid++;
else if(!seen.Contains(b)) seen.Add(b);
}}
int total=rows.SelectMany(r=>r).Count(b=>b.enabled);
Console.WriteLine($"VSync={sync} dirty={dirty} reachable={seen.Count}/{total} missed={total-seen.Count} disabledEdges={invalid}");
}}
}
"@
[Graph]::Run()
