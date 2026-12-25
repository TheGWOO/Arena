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
$folder = (New-Item -ItemType Directory (Join-Path $RepoRoot "build/exploration-check-$([guid]::NewGuid())")).FullName
$profileDir = (New-Item -ItemType Directory (Join-Path $folder 'profile')).FullName

# Match the selected start and attribution against the catalogue for this build.
$starts = (Get-Content -Raw -LiteralPath (Join-Path $GameDir 'content/exploration.json') | ConvertFrom-Json).trials
$controls = (Get-Content -Raw -LiteralPath (Join-Path $GameDir 'content/controls.json') | ConvertFrom-Json).trials

function Test-ExplorationStart([string] $Sample, [string] $Hero, [string] $Play, [string[]] $Expect,
		[int] $Fight = 1, [string] $Case = '') {
	if ($Fight -gt 1) { $Case += "-$Fight" }
	$log = Join-Path $folder "$Sample-$Hero$Case.log"
	$options = @('--sample', $Sample, '--trace')
	if ($Fight -gt 1) { $options += @('--tableau', "$Fight") }
	if ($Play) {
		$options += @('--hero', $Hero, '--play', "wait:0.6;$Play;quit")
		$start = ($starts + $controls) | Where-Object id -eq $Sample
		$seed = if ($Hero -eq 'rodeur' -and $start.rodeur_seed) { $start.rodeur_seed } else { $start.seed }
		$Expect += @("run: seed $seed\b", 'step quit:')
	} else {
		$options += '--smoke'
		$Expect += @('content: 0 problems', 'art: 0 missing')
	}
	$engine = @('--fixed-fps', '60', '--quit-after', '2400', '--log-file', $log)
	Invoke-ArenaHeadless $Exe $profileDir ($engine + $project + '--' + $options) | Out-Null
	$trace = Get-Content -Raw -LiteralPath $log
	Assert-ArenaLog $trace
	foreach ($pattern in $Expect + "trial: $Sample") {
		if ($trace -notmatch $pattern) { throw "Missing $pattern in $log" }
	}
	Write-Host "$Sample · $Hero$Case OK"
}

foreach ($id in $starts.id) {
	Test-ExplorationStart $id 'smoke' '' @()
}

# The two optional card fixtures reproduce ordinary free draws. The menu takes a fresh seed.
$firstDoor = 'idle;wait:1;keyname:Space;idle;wait:1;key:1;idle;wait:1'
Test-ExplorationStart draft bretteur "auto;idle;wait:1;key:3;$firstDoor;cell:1,5;idle;key:4;hovercell:3,5;wait:0.6;cell:3,5;idle" @(
	'counter Reward: .*cards \[moulinet harpon etau\]', 'aim etau:', 'resolved etau:'
)
Test-ExplorationStart draft rodeur "auto;idle;wait:1;key:1;$firstDoor;key:4;hovercell:4,5;wait:0.6;cell:4,5;idle" @(
	'counter Reward: .*cards \[appat glas poussee\]', 'aim appat: landing \(4,5\)', 'resolved appat:', 'step quit: .*hero \(4,5\)'
)

# Play both openers to victory. The same Pétard from D7 lands on C5 after either door.
$shop = 'auto;idle;wait:1;keyname:Space;wait:1;key:2;wait:0.9;keyname:Space;wait:0.9'
foreach ($door in 1,2) {
	$loss, $total = if ($door -eq 1) { 10,40 } else { 0,140 }
	Test-ExplorationStart convoy rodeur "$shop;key:$door;idle;wait:0.85;key:4;cell:2,4;idle;wait:0.6" @(
		'counter Shop: .*cards \[\w+ petard ', 'resolved petard:',
		"step quit: fight 2, turn 1, .*AP 4, .*standing loss $loss, .*total $total\b"
	) -Case "-door$door"
}
# Both targets take two throws. Only dropping the scout stops both shots at D7.
foreach ($target in '3,0','5,2') {
	$hp = if ($target -eq '3,0') { 60 } else { 52 }
	$volley = "cell:3,5;idle;key:3;cell:$target;idle;key:3;cell:$target;idle;cell:3,6;idle;keyname:Space;idle"
	Test-ExplorationStart convoy bretteur $volley @(
		"step quit: fight 1, turn 2, Playing, run Fighting, HP $hp,"
	) -Case "-shot$hp"
}

# Pick a fifth relic after Coque. Pass on subsequent offers and purchases.
$coque = 'auto;idle;wait:1'
$deal = 'counter Reward: .*cards \[fauve mise_a_nu trophee\]'
$pass = 'auto;idle;wait:0.9;keyname:Space;wait:0.8;keyname:Space;wait:0.8'
$goulet = "wait:0.9;keyname:Space;idle;wait:1;$pass"
$pull = 'key:2;idle;wait:1;key:2;cell:3,1;idle;key:6;hovercell:3,3;wait:0.25;cell:3,3;idle;wait:0.8'
Test-ExplorationStart last rodeur "$coque;key:1;$goulet;$pull" @(
	'step auto: fight 3,', $deal, 'aim hallali: .*blasts \[\(3,3\) \(2,3\) \(1,3\) \(1,2\)\]',
	'chain hallali: .*Meute → Corbeau / Fauve ardent · Explosion .*4 explosions de Proie au total',
	'step quit: fight 5, turn 1, Won, run Reward, .*AP 1,'
) -Case '-pack'
$duel = 'cell:2,6;idle;key:2;cell:2,3;idle;cell:3,5;idle;key:4;cell:2,5;idle;key:6;cell:2,5;idle;wait:0.8'
Test-ExplorationStart last rodeur "$coque;key:2;$goulet;key:2;idle;wait:1;$pass;idle;wait:1;$duel" @(
	$deal, 'chain bourrade: Mise à nu · De dos .*Colosse', 'step quit: fight 6, turn 1, Won, run Reward, .*AP 0,'
) -Case '-duel'
$refund = 'cell:3,4;idle;key:2;cell:1,4;idle;cell:4,3;idle;key:6;cell:2,4;idle;key:4;cell:3,3;idle;key:3;cell:5,4;idle;wait:0.8'
Test-ExplorationStart last rodeur "$coque;key:3;$goulet;key:1;idle;wait:1;$refund" @(
	$deal, 'chain bourrade: .*Meute → Chien / Trophée \+2 PA', 'step quit: fight 5, turn 1, Won, run Reward, .*AP 3,'
) -Case '-refund'
Test-ExplorationStart last bretteur $coque @(
	'step quit: fight 3, .*Won, run Reward', $deal
)

if ($project.Count) {
	$relics = (Get-Content -Raw -LiteralPath (Join-Path $GameDir 'content/builds.relics.json') | ConvertFrom-Json).relics
	foreach ($id in $controls.id) {
		Test-ExplorationStart $id 'smoke' '' @()
	}
	# The very same two throws at the leader stop the Brutes, but both Chiens still bite.
	$leader = 'key:3;cell:3,3;idle;key:3;cell:3,3;idle;keyname:Space;idle'
	Test-ExplorationStart pack bretteur $leader @('step quit: fight 1, turn 2, Playing, run Fighting, HP 60,')
	Test-ExplorationStart pack bretteur $leader @('step quit: fight 2, turn 2, Playing, run Fighting, HP 40,') 2
	Test-ExplorationStart pack rodeur 'key:3;cell:1,4;idle;key:3;cell:1,4;idle;keyname:Space;idle' @(
		'step quit: fight 2, turn 2, Playing, run Fighting, HP 40,'
	) 2
	Test-ExplorationStart bounce bretteur 'key:4;cell:3,1;idle;key:3;hovercell:3,1;wait:0.2;cell:3,1;idle;cell:2,5;idle;key:1;cell:2,3;idle' @(
		'path: cross False, bounce \(2,4\)', 'step quit: .*hero \(2,3\), AP 0, .*trait False, .*total 64'
	)
	Test-ExplorationStart rings bretteur 'cell:4,4;idle;key:3;hovercell:4,5;wait:0.25;cell:4,5;idle' @(
		'path: .*first 12 x 2, hint Par les anneaux', 'step quit: .*hero \(4,4\), AP 3, .*MP 0, .*total 24'
	)
	$firstPick = 'auto;idle;wait:0.9;key:1;wait:0.85'
	Test-ExplorationStart full bretteur $firstPick @('counter Reward: .*cards \[grappin ', 'offer Reward: .*pending 1,')
	Test-ExplorationStart room bretteur "$firstPick;keyname:Space;wait:0.9;key:1;idle;wait:0.8;cell:1,6;idle;key:7;cell:1,3;idle" @(
		'resolved grappin:', 'step quit: fight 2, .*hero \(1,6\), AP 4,'
	)
	# A click on the last card must never confirm the previous sacrifice.
	Test-ExplorationStart room bretteur "$firstPick;key:1;wait:0.7;key:2;wait:0.65;click:393,264;wait:0.6;click:393,264;wait:0.75" @(
		'(?s)offer Shop: gold 6, pending 1, slot 2,.*offer Shop: gold 6, pending 1, slot 7,.*offer Shop: gold 2, pending 0,'
	) -Case '-swap'
	# Skip the first counter. Élan in relic slot six pulls the boss into melee range.
	$sixth = 'auto;idle;wait:0.9;keyname:Space;wait:0.85;keyname:Space;wait:0.8;key:2;idle;wait:0.6;auto;idle;wait:0.85;key:2;wait:0.9'
	Test-ExplorationStart room rodeur "$sixth;keyname:Space;idle;wait:1;key:2;cell:3,2;idle;key:1;cell:3,5;idle" @(
		'counter Reward: .*cards \[\w+ elan ', 'resolved harpon:', 'resolved entaille:', 'step quit: fight 3, .*hero \(3,6\), AP 2,'
	)
	$pair = 'key:4;cell:3,1;idle;cell:3,4;idle;key:2;hovercell:2,4;wait:0.25;cell:2,4;idle;cell:4,4;idle;key:3;cell:2,4;idle'
	$mark = [regex]::Escape(($relics | Where-Object id -eq 'belier').name)
	$blast = [regex]::Escape(($relics | Where-Object id -eq 'fauve').name)
	Test-ExplorationStart builds bretteur $pair @(
		"path: .*hint $mark · Proie →", "chain bourrade: $mark · Proie", "chain javelot: .* $blast · Explosion"
		'step quit: fight 1, turn 1, Won, run Reward'
	)
	$earn = 'auto;idle;wait:0.8;keyname:Space;wait:0.9;keyname:Space;wait:0.7;key:2;idle;wait:0.6;auto;idle;wait:0.8'
	foreach ($hero in 'bretteur','rodeur') {
		Test-ExplorationStart discovery $hero $earn @(
			'step quit: fight 2, .*Won, run Reward'
			'step quit: (?s:.*?)counter Reward: .*cards \[[^\]]*\bfauve\b'
		)
	}
	Test-ExplorationStart tactics bretteur 'cell:3,0;idle;keyname:Backspace;idle;cell:3,0;key:1;cell:3,1;idle' @(
		'next 1: target \(3,1\).*locked True', 'resolved entaille: .*cause De dos', 'step quit: .*hero \(3,0\), .*MP 0,'
	)
	Test-ExplorationStart tactics rodeur 'cell:2,0;idle;key:2;cell:2,4;idle;key:3;cell:2,2;idle' @(
		'chain javelot: .*Ricochet', 'step quit: fight 1, turn 1, Won, run Reward, .*hero \(2,0\)'
	)
	# Force only the wins to compare the forecast across both outcomes of the fork.
	$fork = 'win;wait:0.85;keyname:Space;wait:0.9;keyname:Space;wait:0.8'
	$forge = 'idle;win;wait:0.9;keyname:Space;wait:0.85;keyname:Space;idle'
	# The escort stays on the first path. Intercepting it on the second path lowers the forecast.
	foreach ($hero in 'bretteur','rodeur') {
		$door = if ($hero -eq 'bretteur') { 1 } else { 2 }
		Test-ExplorationStart route $hero "$fork;key:$door;$forge" @('step quit: fight 3, .*run Fighting')
		$trace = Get-Content -Raw -LiteralPath (Join-Path $folder "route-$hero.log")
		$before, $after = $trace -split "step key:$($door): fight 2,", 2
		if (!$after -or $before -notmatch 'counter Shop: .*cards \[[^\]]*\bpoussee\b') {
			throw "Missing first shop or door for $hero"
		}
		$initial = [regex]::Match($before, 'offer Shop: .*boss (\d+)')
		$final = [regex]::Match($after, 'offer Shop: .*boss (\d+)')
		if (!$initial.Success -or !$final.Success) { throw "Missing boss forecast for $hero" }
		$startHp = [int]$initial.Groups[1].Value
		$bossHp = [int]$final.Groups[1].Value
		if (($door -eq 1 -and $bossHp -ne $startHp) -or ($door -eq 2 -and $bossHp -ge $startHp)) {
			throw "Wrong boss forecast for $hero ($startHp to $bossHp)"
		}
	}
	Test-ExplorationStart reference rodeur 'key:3;cell:3,1;idle' @(
		'chain javelot: .*Ricochet', 'step quit: .*hero \(3,6\), .*trait False, mult 2,'
	)
} else {
	# Both entry points must refuse the archived trials, even ones whose assets are reused.
	foreach ($selector in '--sample','--trial') {
		foreach ($id in $controls.id) {
			$log = Join-Path $folder "refused$selector-$id.log"
			Invoke-ArenaHeadless $Exe $profileDir @('--quit-after','600','--log-file',$log,'--','--smoke',$selector,$id) -ExpectedExit 1 | Out-Null
			if ((Get-Content -Raw -LiteralPath $log) -notmatch 'Expected a single --trial or --sample') {
				throw "Wrong rejection for $selector $id"
			}
		}
	}
	Write-Host 'Archived controls unavailable in the export.'
}
$saves = Get-ChildItem -LiteralPath $profileDir -Recurse -File | Where-Object Name -Match '^(run|playtest-\d+|exploration-v6)\.cfg$'
if ($saves) { throw "A trial saved progression in $profileDir." }
Write-Host "Exploration checks passed. Traces in $folder"
