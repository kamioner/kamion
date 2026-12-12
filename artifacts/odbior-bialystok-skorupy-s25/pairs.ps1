$d=$PSScriptRoot
$refs='research/refs-bialystok-skorupy'
$routes=@('Data/Regions/bialystok-skorupy/route_start.json',"$d/route_start.json")
foreach($o in Import-Csv "$refs/orto.csv" | Where-Object plik -Match 'O(05|06|11)'){
 $argsDraw=@()
 foreach($i in 0,1){
  $pts=foreach($p in (Get-Content $routes[$i] -Raw|ConvertFrom-Json).points_en){
   $x=200+4*($p[0]+782091-[double]$o.E)
   $y=200-4*($p[1]+592127-[double]$o.N)
   if($x -gt -10 -and $x -lt 410 -and $y -gt -10 -and $y -lt 410){"$x,$y"}
  }
  $argsDraw+=@('-stroke',@('#111111','#ffda1a')[$i],'-strokewidth',@(6,3)[$i],'-draw',"polyline $($pts -join ' ')")
 }
 $name=$o.plik.Substring(0,3)
 magick "$refs/$name.jpg" -crop 400x400+0+0 +repage '(' +clone -fill none @argsDraw ')' +append "$d/$name.png"
}
