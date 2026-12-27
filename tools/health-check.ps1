# Simulate the exit after a successful final trace without crashing a process or recording a real failure.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
$RepoRoot = (New-Item -ItemType Directory "$RepoRoot/build/health-check-$([guid]::NewGuid())").FullName
$isolated = (New-Item -ItemType Directory "$RepoRoot/profile").FullName
$stub = "$RepoRoot/stub.ps1"
@'
if ($args[0..2] -join ' ' -ne '--headless --audio-driver Dummy' -or
		$env:APPDATA -ne $env:LOCALAPPDATA -or $env:APPDATA -ne "$PSScriptRoot\profile") { exit 2 }
switch ($args[3]) {
	crash { 'step quit: Won'; exit -1073741819 }
	error { 'ERROR: broken scene'; exit 0 }
	reject { 'expected rejection'; exit 1 }
}
exit 0
'@ | Set-Content -LiteralPath $stub

$before = $env:APPDATA, $env:LOCALAPPDATA

# The inventory must still report independent defects when the toolchain or checkout is incomplete.
$game = (New-Item -ItemType Directory "$RepoRoot/game").FullName
$tools = (New-Item -ItemType Directory "$RepoRoot/tools").FullName
Copy-Item -LiteralPath "$PSScriptRoot/health.ps1","$PSScriptRoot/common.ps1" -Destination $tools
'run/main_scene="res://Scene.tscn"' | Set-Content -LiteralPath "$game/project.godot"
New-Item -ItemType File -Path "$game/scene.tscn","$game/icon.svg" | Out-Null
'uid://same' | Set-Content -LiteralPath "$game/A.cs.uid","$game/B.cs.uid"
'{' | Set-Content -LiteralPath "$game/broken.json"
$candidate = New-Item -ItemType Directory -Path "$RepoRoot/build/Arena-Exploration-v6-Test"
New-Item -ItemType File -Path "$candidate/Arena.exe" | Out-Null
try {
	$env:APPDATA = $env:LOCALAPPDATA = $isolated
	$inventory = & "$tools/health.ps1" -Json | ConvertFrom-Json
	if ($LASTEXITCODE -ne 1) { throw 'Broken checkout accepted.' }
} finally {
	$env:APPDATA, $env:LOCALAPPDATA = $before
}
$issues = ($inventory | Where-Object level -EQ error).detail
if (!($inventory.detail -like '*Arena-Exploration-v6-Test missing override.cfg')) {
	throw 'Missing candidate profile override went unnoticed.'
}
foreach ($needle in 'res://Scene.tscn','icon.svg.import','uid://same','broken.json') {
	if (!($issues -cmatch [regex]::Escape($needle))) { throw "Health report missed $needle." }
}

foreach ($test in 'crash', 'error') {
	$failure = $null
	try { Invoke-ArenaHeadless $stub $isolated @($test) 3>$null 6>$null }
	catch { $failure = $_ }
	if (!$failure -or $before[0] -ne $env:APPDATA -or $before[1] -ne $env:LOCALAPPDATA) {
		throw "Headless $test was swallowed or changed the caller's profile."
	}
}
Invoke-ArenaHeadless $stub $isolated @('reject') -ExpectedExit 1 | Out-Null
Invoke-ArenaHeadless $stub $isolated @('ok') | Out-Null
$records = Get-ChildItem -LiteralPath "$RepoRoot/build/diagnostics" -File | Get-Content -Raw | ConvertFrom-Json
$crash = $records | Where-Object hex -EQ '0xC0000005'
$errorLog = $records | Where-Object exitCode -EQ 0
if ($records.Count -ne 2 -or $crash.exitCode -ne -1073741819 -or $crash.output -notmatch 'step quit: Won' -or
		$crash.arguments[-1] -ne 'crash' -or $errorLog.output -notmatch 'broken scene') {
	throw "Wrong headless diagnostics in $RepoRoot."
}
