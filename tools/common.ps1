# Shared helpers for the scripts in tools/. Dot-source it: . "$PSScriptRoot/common.ps1"

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$GameDir = Join-Path $RepoRoot 'game'

# Path to the Godot .NET console executable: $env:GODOT, else the winget install location.
function Get-Godot {
	if ($env:GODOT -and (Test-Path $env:GODOT)) { return $env:GODOT }

	$found = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_*" `
		-Recurse -Filter 'Godot_v*_mono_win64_console.exe' -ErrorAction SilentlyContinue |
		Sort-Object FullName -Descending | Select-Object -First 1

	if (-not $found) { throw 'Godot .NET not found. Install it (winget install GodotEngine.GodotEngine.Mono) or set GODOT.' }
	return $found.FullName
}

# Runs a named step and stops the script if the native command it ran failed.
function Invoke-Step([string] $Name, [scriptblock] $Body) {
	Write-Host "==> $Name" -ForegroundColor Cyan
	& $Body
	if ($LASTEXITCODE -ne 0) { throw "$Name failed (exit code $LASTEXITCODE)." }
}
