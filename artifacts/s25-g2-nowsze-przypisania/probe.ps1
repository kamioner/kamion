param($stage)
$ErrorActionPreference='Stop'
$p='game/Assets/_Project'
$stub='namespace Game.Controls { public class PadKeyboardFeel { public float stickDeadZone=.1f, stickExponent=2; public static PadKeyboardFeel Defaults()=>new PadKeyboardFeel(); } }'
Add-Type -TypeDefinition ((Get-Content "$p/Input/InputBindingsStore.cs" -Raw)+$stub+"namespace Game.Core.Settings {"+((Get-Content "$p/Core/Settings/UserJson.cs" -Raw) -replace "namespace Game.Core.Settings\s*\{",""))
$legacy='{"bindings":[{"id":"demo","action":"Drive/Turn"}]}'
$doc=[Game.Controls.InputBindingsStore]::FromJson($legacy,$null)
$doc.ToJson() | Set-Content "$PSScriptRoot/$stage-legacy.json"
$json=$doc.ToJson().Replace('"schema":1','"schema":42,"extra":{"id":9007199254740993},"items":[true,null,{"x":2}],"label":"a\"},b"')
$path="$PSScriptRoot/$stage-0.json"
$json | Set-Content $path
foreach($i in 1,2){
 $doc=[Game.Controls.InputBindingsStore]::LoadFromFile($path,$null)
 $t=$doc.Tuning
 $t.KeySteerScale=1+$i/4
 $doc.Tuning=$t
 $doc.SaveToFile($path)
 Copy-Item $path "$PSScriptRoot/$stage-$i.json"
 $read=[Game.Controls.InputBindingsStore]::LoadFromFile($path,$null)
 "$stage $i schema=$($read.Schema) scale=$($read.Tuning.KeySteerScale) overrides=$($read.OverridesJson -ceq $legacy)"
}
$json | Set-Content $path
