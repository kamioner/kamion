$r='bialystok-starosielce-zachod'
$ref="research/refs-$r"
$d="Data/Regions/$r"
$graph=Get-Content "$d/roads.graph.json" -Raw | ConvertFrom-Json -AsHashtable
$route=Get-Content "$d/route_start.json" -Raw | ConvertFrom-Json -AsHashtable
foreach($p in Import-Csv "$ref/manifest.csv" | Where-Object id -in 'O02','O06','O08'){
 $id=$p.id
 $draw=foreach($e in $graph.edges){
 $pts=foreach($xy in $e.geometry){'{0},{1}' -f [int](320+4*($xy[0]-[double]$p.E2180)),[int](320-4*($xy[1]-[double]$p.N2180))}
 if($pts -match '^\d{1,3},\d{1,3}$'){"polyline "+($pts -join ' ')}
 }
 $line=foreach($xy in $route.points_en){'{0},{1}' -f [int](320+4*($xy[0]+771851-[double]$p.E2180)),[int](320-4*($xy[1]+592127-[double]$p.N2180))}
 $src="$ref/$id.jpg"
 magick $src '(' $src -fill none -stroke cyan -strokewidth 2 -draw ($draw -join ' ') -stroke yellow -strokewidth 4 -draw ('polyline '+($line -join ' ')) ')' +append -resize 960x "$PSScriptRoot/$id.png"
}
