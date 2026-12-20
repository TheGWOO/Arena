# Runs Godot on the Arene project.
#   ./tools/godot.ps1                      open the editor
#   ./tools/godot.ps1 --headless --import  any other Godot arguments are passed through

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$godot = Get-Godot

if ($args.Count -eq 0) {
	# The editor uses the windowed executable so no console window stays open beside it.
	Start-Process ($godot -replace '_console\.exe$', '.exe') -ArgumentList '--editor', '--path', "`"$GameDir`""
	return
}

& $godot --path $GameDir @args
exit $LASTEXITCODE
