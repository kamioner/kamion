# Offline replay of production guard and StepChoices with a deterministic one-leg iterator.
$source = 'game/Assets/_Project/Gameplay/NavStreamFollower.cs'
foreach ($rev in 'ea15a09b9','working') {
    $cs = if ($rev -eq 'working') {Get-Content $source -Raw} else {(git show "${rev}:$source") -join "`n"}
    $body = $cs.Substring($cs.IndexOf('bool OfferPoseIsCurrent()'),$cs.IndexOf('/// <summary>Whether the session')-$cs.IndexOf('bool OfferPoseIsCurrent()'))
    $constants = ($cs -split "`n" | Where-Object {$_ -match 'const float Offer'}) -join "`n"
    Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Numerics;
public class Replay$rev {
    class Nav {
        public bool HasPosition=true,TripChoicesPlanning=true;
        public Vector2 Position;
        public float HeadingDeg=359.96f;
        public string regionId="A";
        public int limits;
        public Nav CurrentTruckLimits()=>this;
        public bool SameAs(int value)=>limits==value;
    }
    class Trip {public string Id,Label=""; }
    Nav nav=new Nav();
    Vector2 m_OfferStart=new Vector2(0,25);
    float m_OfferHeading=359.96f;
    string m_OfferRegion="A";
    int m_OfferLimits=0;
    List<string> m_ChoiceIds=new List<string>(),m_ChoiceLabels=new List<string>();
    Dictionary<string,Trip> m_OfferPlans=new Dictionary<string,Trip>();
    IEnumerator<Trip> m_OfferSearch;
    void SetOrdinaryChoices()=>m_ChoiceIds.Clear();
    void PublishChoices(){}
    static class Mathf {
        public static float Abs(float x)=>Math.Abs(x);
        public static float DeltaAngle(float a,float b){float d=b-a;d-=MathF.Floor(d/360)*360;return d>180?d-360:d;}
    }
    $constants
    $($body.Replace('.sqrMagnitude','.LengthSquared()'))
    int creates;
    IEnumerable<Trip> Offers(){foreach(var id in new[]{"scan-a","scan-b"}){creates++;yield return new Trip{Id=id};}}
    public string Run(string mode){
        nav.Position=m_OfferStart;
        m_OfferSearch=Offers().GetEnumerator();
        StepChoices();
        switch(mode){
        case "vibration":nav.Position+=new Vector2(.012f,-.009f);nav.HeadingDeg=.04f;break;
        case "departure":nav.Position.Y++;break;
        case "rotation":nav.HeadingDeg=1;break;
        case "tile":nav.regionId="B";break;
        case "limits":nav.limits++;break;
        }
        var delta=(nav.Position-m_OfferStart).Length();
        var angle=Mathf.DeltaAngle(m_OfferHeading,nav.HeadingDeg);
        bool reuse=OfferPoseIsCurrent();
        StepChoices();
        int steps=2;
        if(nav.TripChoicesPlanning){
            if(mode=="vibration"){nav.Position=m_OfferStart-new Vector2(.012f,-.009f);nav.HeadingDeg=359.9f;}
            StepChoices();steps++;
        }
        return mode+" m="+delta+" deg="+angle+" reuse="+reuse+" steps="+steps+" creates="+creates+" cache="+m_OfferPlans.Count+" ids="+string.Join(",",m_ChoiceIds);
    }
}
"@ -IgnoreWarnings -WarningAction SilentlyContinue
    $rev
    foreach($case in 'stationary','vibration','departure','rotation','tile','limits'){
        (New-Object "Replay$rev").Run($case)
    }
}
