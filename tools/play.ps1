# Plays the game (builds the C# first). Any extra arguments are passed to the game after "--"
# (the options are listed in game/scripts/Main.cs).
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$godot = Get-Godot
dotnet build (Join-Path $RepoRoot 'Arene.sln') --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
& $godot --path $GameDir '--' @args
