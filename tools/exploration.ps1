# Replay the menu starts in the editor build or a packaged Windows build.
# Keep traces outside the player's profile, including when a check fails.
param([string] $Exe)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$project = @()
if ($Exe) {
	$Exe = (Resolve-Path -LiteralPath $Exe).Path
} else {
	$Exe = Get-Godot
	$project = @('--path', $GameDir)
}
$folder = (New-Item -ItemType Directory -Force (Join-Path $RepoRoot "build/exploration-check-$PID")).FullName
$profileDir = (New-Item -ItemType Directory -Force (Join-Path $folder 'profile')).FullName

function Test-ExplorationStart([string] $Sample, [string] $Hero, [string] $Play, [string[]] $Expect) {
	$log = Join-Path $folder "$Sample-$Hero.log"
	$options = @('--sample', $Sample, '--trace')
	if ($Play) {
		$options += @('--hero', $Hero, '--play', "wait:0.6;$Play;quit")
		$Expect += 'step quit:'
	} else {
		$options += '--smoke'
		$Expect += @('content: 0 problems', 'art: 0 missing')
	}
	& $Exe --headless --audio-driver Dummy --fixed-fps 60 --quit-after 2400 --log-file $log @project '--' @options 2>&1 | Out-Null
	$trace = Get-Content -Raw -LiteralPath $log
	if ($LASTEXITCODE -ne 0 -or $trace -match '(?m)^\s*(?:SCRIPT |SHADER )?ERROR:|--kit:') {
		throw "Engine failure. See $log"
	}
	foreach ($pattern in $Expect + "trial: $Sample") {
		if ($trace -notmatch $pattern) { throw "Missing $pattern in $log" }
	}
	Write-Host "$Sample · $Hero OK"
}

$old = $env:APPDATA, $env:LOCALAPPDATA
try {
	$env:APPDATA = $env:LOCALAPPDATA = $profileDir
	foreach ($id in 'builds','discovery','tactics','route','reference') {
		Test-ExplorationStart $id 'smoke' '' @()
	}
	$pair = 'key:4;cell:3,1;idle;cell:3,4;idle;key:2;hovercell:2,4;wait:0.25;cell:2,4;idle;cell:4,4;idle;key:3;cell:2,4;idle'
	Test-ExplorationStart builds bretteur $pair @('hint Fer rouge', 'chain javelot: .*Fauve ardent', 'step quit: .*Won, run Reward, HP 60, .*total 146')
	$earn = 'auto;idle;wait:0.8;keyname:Space;wait:0.9;keyname:Space;wait:0.7;key:2;idle;wait:0.6;auto;idle;wait:0.8'
	foreach ($hero in 'bretteur','rodeur') {
		Test-ExplorationStart discovery $hero $earn @('run: seed 22', 'counter Reward: .*cards \[fauve ')
	}
	Test-ExplorationStart tactics bretteur 'cell:3,0;idle;keyname:Backspace;idle;cell:3,0;key:1;cell:3,1;idle' @(
		'next 1: target \(3,1\).*locked True', 'step quit: .*hero \(3,0\), AP 4, .*MP 0, .*total 16'
	)
	Test-ExplorationStart tactics rodeur 'cell:2,0;idle;key:2;cell:2,4;idle;key:3;cell:2,2;idle' @('total 92', 'Won')
	# Force only the wins to compare the forecast across both outcomes of the fork.
	$fork = 'win;wait:0.85;keyname:Space;wait:0.9;keyname:Space;wait:0.8'
	$forge = 'idle;win;wait:0.9;keyname:Space;wait:0.85;keyname:Space;idle'
	Test-ExplorationStart route bretteur "$fork;key:1;$forge" @('run: seed 2', 'counter Shop: .*cards \[poussee ', 'offer Shop: .*boss 277', 'step quit: fight 3')
	Test-ExplorationStart route rodeur "$fork;key:2;$forge" @('run: seed 5', 'counter Shop: .*cards \[\w+ poussee ', 'offer Shop: .*boss 242', 'step quit: fight 3')
	Test-ExplorationStart reference rodeur 'key:3;cell:3,1;idle' @('step quit: .*AP 3, .*total 24')
	if (Test-Path -LiteralPath (Join-Path $profileDir 'Arena-Exploration/run.cfg')) { throw 'A trial saved progression.' }
	Write-Host "Exploration checks passed. Traces in $folder"
} finally {
	$env:APPDATA, $env:LOCALAPPDATA = $old
}
