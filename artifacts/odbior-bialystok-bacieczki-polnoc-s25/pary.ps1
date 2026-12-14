$ErrorActionPreference='Stop'
$ids='lodowa-east-seam','route-s0173','lodowa-osowicze','route-s0518','route-s0864','osowicze-east-seam','kleeberga-szyszkowa','spacerowa-west-seam','lence-north-seam','edge-east','edge-west','edge-north','edge-south'
$refs='01','03','04','06','07','10','21','29','30'
$files=@()
foreach($id in $ids){
    $i=$ids.IndexOf($id)
    $imgs=@("$PSScriptRoot/o/clear/$id.png","$PSScriptRoot/o/overcast/$id.png")
    $files+=$imgs
    if($i -lt $refs.Count){
        $ref="$PSScriptRoot/../../Data/raw/refs/refs-bialystok-bacieczki-polnoc/O$($refs[$i]).jpg"
        magick montage $ref @imgs -tile 3x1 -geometry '900x410+2+2' -background '#222222' "$PSScriptRoot/$id.jpg"
        if($LASTEXITCODE){throw $id}
    }
}
magick montage @files -tile 2x -geometry '800x370+2+2' -background '#222222' "$PSScriptRoot/high.jpg"
if($LASTEXITCODE){throw 'high.jpg'}
