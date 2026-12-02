function Get-BaseText([string]$Revision, [string]$Path) {
    $content = git -C $sourceRoot show "${Revision}:$Path"
    if ($LASTEXITCODE) { throw "Brak $Path w $Revision." }
    $content -join "`n"
}

function Get-RegionGeometry([string]$Revision, [string]$Tile) {
    $yaml = Get-BaseText $Revision "Data/Regions/$Tile/region.yaml"
    $sections = @{}
    foreach ($section in 'bbox', 'origin') {
        $match = [regex]::Match($yaml, "(?m)^${section}:\s*\n(?<body>(?:^ +[^\n]*\n?)+)")
        if (!$match.Success) { throw "Brak sekcji $section w region.yaml kafla $Tile." }
        $sections[$section] = @{}
        foreach ($field in [regex]::Matches($match.Groups['body'].Value, '(?m)^  (\w+):[ \t]*(-?\d+(?:\.\d+)?)[ \t]*(?:#.*)?$')) {
            $sections[$section][$field.Groups[1].Value] = [double]::Parse($field.Groups[2].Value, [cultureinfo]::InvariantCulture)
        }
    }
    $box = $sections.bbox
    $origin = $sections.origin
    if ($box.Count -lt 4 -or (@('xmin','xmax','ymin','ymax') | Where-Object { !$box.ContainsKey($_) }) -or
        $box.xmin -ge $box.xmax -or $box.ymin -ge $box.ymax -or
        !$origin.ContainsKey('x') -or !$origin.ContainsKey('y') -or
        $origin.x -lt $box.xmin -or $origin.x -gt $box.xmax -or
        $origin.y -lt $box.ymin -or $origin.y -gt $box.ymax) {
        throw "Nieprawidłowy bbox lub origin kafla $Tile."
    }
    @{ xmin=$box.xmin; xmax=$box.xmax; ymin=$box.ymin; ymax=$box.ymax; x=$origin.x; y=$origin.y }
}

function Test-RingIntersects($Center, $Box, [double]$Radius) {
    $Box.xmin -le ($Center.x + $Radius) -and $Box.xmax -ge ($Center.x - $Radius) -and
    $Box.ymin -le ($Center.y + $Radius) -and $Box.ymax -ge ($Center.y - $Radius)
}

function New-RedoPlan([string]$Revision) {
    $entries = @(Import-Csv -LiteralPath $Queue)
    if (!$entries.Count) { throw "Pusta kolejka: $Queue" }
    $ids = @{}
    $orders = @{}
    foreach ($entry in $entries) {
        if ($entry.tile -cnotmatch '^[a-z0-9]+(?:-[a-z0-9]+)*$' -or
            $entry.order -notmatch '^[1-9]\d{0,7}$' -or
            $entry.estimate_seconds -notmatch '^[1-9]\d{0,7}$' -or
            $ids.ContainsKey($entry.tile) -or $orders.ContainsKey([int]$entry.order)) {
            throw "Nieprawidłowy lub powtórzony wpis w $Queue. Wpis: $entry"
        }
        $ids[$entry.tile] = $true
        $orders[[int]$entry.order] = $true
    }
    if (!$ids.ContainsKey('monki')) { throw 'Brak wymaganej kotwicy monki.' }
    if ($Tiles) {
        $selected = @($Tiles -split ',' | ForEach-Object { $_.Trim() } | Select-Object -Unique)
        foreach ($id in $selected) { if (!$ids.ContainsKey($id)) { throw "Brak kafla $id w kolejce." } }
        $entries = @($entries | Where-Object { $_.tile -in $selected -or $_.tile -ceq 'monki' })
    }
    $entries = @($entries | Sort-Object @{Expression={ $_.tile -cne 'monki' }}, @{Expression={ [int]$_.order }})
    $laneCount = [math]::Min($entries.Count, $Lanes)
    $source = Get-BaseText $Revision 'tools/worldgen/streetscape/far_field.py'
    $ring = [regex]::Match($source, '(?m)^RING_MAX_M = (\d+(?:\.\d+)?)\b')
    $clearance = [regex]::Match($source, '(?m)^STREAMING_ROUTE_CLEARANCE_M = (\d+(?:\.\d+)?)\b')
    if (!$ring.Success -or !$clearance.Success) { throw 'Nie udało się odczytać zasięgu far_field z rewizji bazowej.' }
    $radius = [double]::Parse($ring.Groups[1].Value, [cultureinfo]::InvariantCulture) +
        [double]::Parse($clearance.Groups[1].Value, [cultureinfo]::InvariantCulture) / [math]::Cos([math]::PI / 64)

    $geometry = @{}
    foreach ($entry in $entries) { $geometry[$entry.tile] = Get-RegionGeometry $Revision $entry.tile }

    $rows = [Collections.Generic.List[object]]::new()
    $available = [long[]]::new($laneCount)
    foreach ($entry in $entries) {
        $id = $entry.tile
        $box = $geometry[$id]
        $neighbors = @($rows | Where-Object {
            $prior = $geometry[$_.tile]
            (Test-RingIntersects $box $prior $radius) -or (Test-RingIntersects $prior $box $radius) -or
                ($box.xmin -le $prior.xmax -and $box.xmax -ge $prior.xmin -and
                 $box.ymin -le $prior.ymax -and $box.ymax -ge $prior.ymin)
        })
        $deps = @($rows | Where-Object { $_.tile -ceq 'monki' -or $_.tile -in $neighbors.tile })
        $ready = [long]($deps | Measure-Object end_seconds -Maximum).Maximum
        $choice = 0..($laneCount - 1) | Sort-Object @{Expression={ [math]::Max($available[$_], $ready) }},
            @{Expression={ $available[$_] }}, @{Expression={ $_ }} | Select-Object -First 1
        $start = [math]::Max($available[$choice], $ready)
        $end = $start + [int]$entry.estimate_seconds
        $available[$choice] = $end
        $rows.Add([pscustomobject][ordered]@{
            order=[int]$entry.order; phase=$entry.phase; tile=$id; lane=$choice + 1
            estimate_seconds=[int]$entry.estimate_seconds; start_seconds=$start; end_seconds=$end
            wait_for=@($deps | ForEach-Object { $_.tile }); context=@($neighbors | ForEach-Object { $_.tile })
        })
    }
    [pscustomobject][ordered]@{
        version=1; run_id=$RunId; revision=$Revision; lanes=$laneCount
        reserve_c_bytes=$ReserveCGiB * 1GB; reserve_e_bytes=$ReserveEGiB * 1GB
        growth_per_lane_bytes=$GrowthPerLaneGiB * 1GB; context_m=$radius; rows=$rows.ToArray()
    }
}
