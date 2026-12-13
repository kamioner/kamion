#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$id = 'bialystok-bacieczki-polnoc'
$ev = (Resolve-Path "artifacts/$id").Path
$dest = "C:/Users/matma/Documents/Claude/kamion/artifacts/$id"
New-Item -ItemType Directory -Force $dest | Out-Null

function Copy-Evidence([string]$Source, [string]$Target, [string[]]$Filters) {
    if (!(Test-Path -LiteralPath $Source -PathType Container)) { return }
    robocopy $Source $Target @Filters /E /XJ /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) { throw "Nie udalo sie skopiowac $Source ($LASTEXITCODE)." }
}

robocopy $ev $dest '*.md' '*.png' '*.jpg' '*.log' '*.json' '*.csv' '*.txt' '*.ps1' '*.py' /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
if ($LASTEXITCODE -ge 8) { throw "Nie udalo sie skopiowac raportow ($LASTEXITCODE)." }
foreach ($folder in 'junctions','wejscia') {
    Copy-Evidence "$ev/$folder" "$dest/$folder" @('*')
}
foreach ($folder in "Data/raw/derived/$id","Data/Regions/$id") {
    Copy-Evidence "$ev/offline/$folder" "$dest/offline/$folder" @('*')
}
$nav = 'game/Assets/_Project/UI/Resources/CabDisplay/Nav'
Copy-Evidence "$ev/offline/$nav" "$dest/offline/$nav" @("$id*")
if (Test-Path -LiteralPath "$dest/sha256-produktow.csv") {
    foreach ($row in Import-Csv -LiteralPath "$dest/sha256-produktow.csv") {
        $file = "$dest/offline/$($row.path)"
        if ((Get-Item -LiteralPath $file).Length -ne [long]$row.bytes -or
            (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $row.sha256) {
            throw "Niepoprawna kopia: $($row.path)"
        }
    }
}
exit 0
