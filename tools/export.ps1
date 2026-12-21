# Exports the game for Windows (release build) into a folder, and zips it when -Zip is given.
# Needs Godot's export templates for the installed version (editor: Editor > Manage Export Templates).
param(
	[Parameter(Mandatory)][string]$OutDir,
	[string]$Zip
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$godot = Get-Godot
$out = (New-Item -ItemType Directory -Force $OutDir).FullName
& $godot --headless --path $GameDir --export-release 'Windows Desktop' (Join-Path $out 'Arena.exe')
if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $out 'Arena.exe'))) { throw 'Export failed.' }
if ($Zip) { Compress-Archive -Path (Join-Path $out '*') -DestinationPath $Zip -Force }
