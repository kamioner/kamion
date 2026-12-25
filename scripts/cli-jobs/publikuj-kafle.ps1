#requires -Version 7
<#
.SYNOPSIS
Sprawdza cały zestaw 27+4. Zapis wymaga -Go również przy odzyskiwaniu.
.DESCRIPTION
-Bundle zawiera manifest.json i trial/. -Replace kafel=katalog wymaga
jednego wiersza manifest.json tego samego formatu oraz trial/.
-Accept przyjmuje nazwy rozdzielone przecinkiem. -Reason opisuje decyzję.
-Journal wskazuje nowy katalog kopii. Przy -Resume lub -Rollback podaj
ten sam katalog i Root. Wznowienie korzysta z zapisanych decyzji i źródeł.
#>
[CmdletBinding(DefaultParameterSetName='Plan')]
param(
    [Parameter(Mandatory)][string]$Root,
    [Parameter(ParameterSetName='Plan',Mandatory)][string]$Bundle,
    [Parameter(ParameterSetName='Plan')][string[]]$Replace,
    [Parameter(ParameterSetName='Plan')][string[]]$Accept,
    [Parameter(ParameterSetName='Plan')][string]$Reason,
    [Parameter(ParameterSetName='Resume',Mandatory)][switch]$Resume,
    [Parameter(ParameterSetName='Rollback',Mandatory)][switch]$Rollback,
    [string]$Journal = "$Root/artifacts/publikacja-s25",
    [switch]$Go
)
$ErrorActionPreference='Stop'
$flags=@("--root=$Root","--journal=$Journal")
if($Bundle){$flags+="--bundle=$Bundle"}
foreach($pair in $Replace){$flags+="--replace=$pair"}
foreach($tile in $Accept){$flags+="--accept=$tile"}
if($Reason){$flags+="--reason=$Reason"}
if($Resume){$flags+='--resume'}
if($Rollback){$flags+='--rollback'}
if($Go){$flags+='--go'}
& uv run --no-project python -I -B "$PSScriptRoot/publikuj_kafle.py" @flags
if($LASTEXITCODE){throw "Publikacja zatrzymana (kod $LASTEXITCODE)"}
