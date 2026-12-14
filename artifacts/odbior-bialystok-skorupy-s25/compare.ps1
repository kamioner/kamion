$d=$PSScriptRoot
foreach($x in 'O06,F05,roundabout-03-above','O05,F42,roundabout-04-above','O11,O11,edge-north'){
 $o,$f,$c=$x.Split(',')
 $ref="research/refs-bialystok-skorupy/$f.jpg"
 if($o -eq $f){$ref="$d/O11.png"}
 magick "$ref" -resize 550x310 -background '#222222' -gravity center -extent 550x310 '(' "$d/clear/$c.png" -resize 550x310 ')' '(' "$d/overcast/$c.png" -resize 550x310 ')' +append -quality 93 "$d/$o-High.jpg"
}
