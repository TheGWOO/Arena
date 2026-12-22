# Full verification: build everything, run the tests, then import and boot the Godot game headlessly.
# Run before every commit. Exits non-zero on the first failure.

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$solution = Join-Path $RepoRoot 'Arena.sln'
$godot = Get-Godot

Invoke-Step 'Build' { dotnet build $solution --nologo -v quiet }
Invoke-Step 'Test' { dotnet test $solution --nologo --no-build -v quiet }
Invoke-Step 'Sound and score' { dotnet run --project (Join-Path $RepoRoot 'tools/sound') -c Release -- --verify }
# Godot may catch a C# exception, log it and still return success at the scripted quit.
function Assert-ArenaLog([string] $OutputText) {
	if ($OutputText -match '(?m)^\s*(?:SCRIPT |SHADER )?ERROR:') {
		Write-Host $OutputText
		throw 'Godot reported an error.'
	}
}

Invoke-Step 'Godot import' {
	$output = & $godot --headless --path $GameDir --import 2>&1 | Out-String
	Assert-ArenaLog $output
}

Invoke-Step 'Godot boot' {
	# --quit-after is a safety net so a broken scene can never hang the check; --smoke validates the content and quits.
	$output = & $godot --headless --path $GameDir --quit-after 600 '--' --smoke 2>&1 | Out-String
	Assert-ArenaLog $output
	if ($LASTEXITCODE -ne 0 -or $output -notmatch 'Arena\.Core' -or $output -notmatch 'content: 0 problems' -or $output -notmatch 'art: 0 missing' -or $output -notmatch 'Picking on projected floor: 441 matches') {
		Write-Host $output
		throw 'The game did not boot cleanly: no Arena.Core banner, content problems or missing art.'
	}
}

Invoke-Step 'Combat previews, input and shop decisions' {
	# Check the game's projection of the rules, through the same input path as the player.
	function Test-ArenaScript([string] $Steps, [string[]] $Patterns, [string[]] $Options = @(), [string] $Hero = 'bretteur') {
		$output = & $godot --headless --path $GameDir --fixed-fps 60 --quit-after 750 '--' --hero $Hero --seed 1 --unlock 0 --trace @Options --play "wait:0.6;$Steps;quit" 2>&1 | Out-String
		Assert-ArenaLog $output
		foreach ($pattern in $Patterns + 'step quit:') {
			if ($LASTEXITCODE -ne 0 -or $output -notmatch $pattern) {
				Write-Host $output
				throw "Missing game trace or failed script (Godot exit $LASTEXITCODE): $pattern"
			}
		}
	}

	# Both aims on the same enemy, then two back hits with one buffered while the first plays.
	Test-ArenaScript 'cell:2,5;idle;key:1;hovercell:2,4;wait:0.15;hovercell:2,3;wait:0.2;cell:2,3;idle;key:1;cell:2,4;key:1;cell:2,4;idle' @(
		'path: cross False, .*hint Frappe sur place'
		'aim entaille: landing \(2,3\) loss 20'
		'path: cross True, .*hint Frappe et traverse'
		'step quit: .*hero \(2,3\), AP 0, .*MP 1, trait False, mult 3, total 48'
	)
	# The mark applies to one hit. The bounce into the second enemy's back raises the rest of the turn.
	Test-ArenaScript 'key:2;cell:3,1;idle;key:3;hovercell:3,3;wait:0.2;cell:3,3;idle' @(
		'path: cross False, bounce \(2,4\), self 0, first 12 x 2'
		'resolved javelot: .*cause De dos \+1'
		'step quit: .*AP 1, .*MP 4, trait False, mult 2, total 52'
	) @() 'rodeur'
	# Roll the barrel to the side barrels, then push the boss into the bird.
	Test-ArenaScript 'cell:2,6;idle;key:3;hovercell:3,5;wait:0.2;cell:3,5;idle;key:3;cell:3,2;idle' @(
		'aim javelot: .*blasts \[\(3,3\) \(2,3\) \(4,3\)\]'
		'step quit: .*HP 80, .*AP 0, .*mult 5,'
	) @('--tableau', '6', '--kit', 'recul,elan') 'rodeur'

	# At range, moving to the shared lane exposes both initiative sources without a duplicate tooltip.
	Test-ArenaScript 'hovercell:3,5;wait:0.4' @(
		'threat \(3,5\): loss 20, orders \[1 2\], tip False'
	)
	Test-ArenaScript 'cell:3,5;idle;key:4;hovercell:3,1;wait:0.3;cell:3,1;idle;keyname:Space;idle;wait:0.3' @(
		'aim echange: landing \(3,1\) loss 8,'
		'turn 2, .*HP 52, busy False, hero \(3,1\)'
	) @('--kit', 'echange')
	Test-ArenaScript 'key:4;hovercell:3,5;wait:0.3;hovercell:3,2;wait:0.3;cell:3,2;idle;keyname:Space;idle;wait:0.3' @(
		'aim echange: landing \(3,5\) loss 0,'
		'aim echange: landing \(3,2\) loss 10,'
		'turn 2, .*HP 80, busy False, hero \(3,2\)'
	) @('--tableau', '6', '--kit', 'echange')
	Test-ArenaScript 'key:4;hovercell:2,5;wait:0.4;key:1;hovercell:3,5;wait:0.4;key:2;hovercell:3,5;wait:0.4;idle' @(
		'aim bombe: .*area 8, figure -'
		'aim entaille: .*blasts \[\(3,5\)\], area 8, figure -'
		'aim bourrade: .*blasts \[\(3,4\) \(2,3\) \(4,3\)\], area 15, figure Explosion \+1, values False'
	) @('--tableau', '6', '--kit', 'bombe')
	Test-ArenaScript 'key:3;hovercell:3,1;wait:0.15;cell:3,1;key:3;cell:3,1;idle;wait:0.5' @(
		'aim javelot: .*values True'
		'step cell:3,1: .*busy True, .*AP 3, .*standing loss 20'
		'turn 1, .*busy False, .*AP 0,'
	)
	# Don't promise a hit when Onde only pushes two barrels away.
	Test-ArenaScript 'key:4;hovercell:3,4;wait:0.3' @(
		'aim onde: .*figure -, values False'
	) @('--tableau', '9', '--kit', 'onde')
	# Reading Partie must leave the pick intact. Repeat with an affordable shop purchase and a reroll.
	Test-ArenaScript 'win;wait:0.8;keyname:Tab;wait:0.3;key:2;keyname:Tab;wait:0.3;key:1;wait:0.9;keyname:Tab;wait:0.3;key:2;keyname:R;keyname:Tab;wait:0.3' @(
		'step key:1: .*run Reward, .*gold 6,'
		'step quit: .*run Shop, .*gold 6,'
	)
	# A hurried space protects the reward. A paid pack asks again even after the deal has settled.
	Test-ArenaScript 'win;wait:0.1;keyname:Space;wait:0.6;key:2;wait:0.7;pack;wait:0.7;keyname:Space;wait:0.3;key:1;wait:0.4' @(
		'offer Reward: gold 6, .*confirm skip True'
		'offer Pack: gold 3, .*confirm skip True'
		'offer Shop: gold 3, .*confirm skip False'
	)
	# Five relics. Slot six is invalid, R must keep the original offer, only a second press spends the gold.
	Test-ArenaScript 'key:2;wait:0.7;key:6;keyname:R;key:1;wait:0.3;key:1;wait:0.4' @(
		'offer Shop: gold 6, pending 2, slot 1'
		'offer Shop: gold 0, pending 0, slot 0'
	) @('--screen', 'relics', '--kit', 'elan,dague,voile,quilles,crescendo')
	Test-ArenaScript 'win;wait:0.6;key:1;wait:0.8;key:6;wait:0.5;keyname:Escape;wait:0.3' @(
		'offer Reward: gold 6, pending 1, slot 6'
		'step quit: .*\r?\noffer Reward: gold 6, pending 0, slot 0'
	) @('--kit', 'grappin,bombe,feinte')
}

Invoke-Step 'Tooltips' {
	# Every tooltip on each screen against its placement rule (docs/design/flow.md, "Tooltips"): the fight, the fight
	# with ten test relics (two abreast), the opener's loot, shop, doors and pack, the forge and the relics' shop.
	# Pin the hero as well as the seed. The player's last hero changes the spells, the trait and the bot's fight.
	$small = @('--hero', 'bretteur', '--seed', '7', '--kit', 'couronne,bombe')
	$cases = [ordered]@{
		fight = $small
		full  = @('--hero', 'rodeur', '--seed', '7', '--kit', 'dague,voile,curee,frenesie,crescendo,runes,tir_tendu,vampire,fievre,couronne')
		final = @('--hero', 'rodeur', '--seed', '4440', '--tableau', '9', '--kit', 'onde,echange,bombe,runes')
		prints = @('--hero', 'bretteur', '--seed', '4440', '--screen', 'loot')
		trait  = @('--hero', 'rodeur', '--seed', '4440', '--screen', 'loot')
		loot  = $small + @('--screen', 'loot')
		shop  = $small + @('--screen', 'shop')
		doors = $small + @('--screen', 'doors')
		pack  = $small + @('--screen', 'pack')
		forge  = $small + @('--screen', 'forge')
		relics = $small + @('--screen', 'relics')
	}
	foreach ($case in $cases.GetEnumerator()) {
		$output = & $godot --headless --path $GameDir --quit-after 20000 '--' @($case.Value) --play 'wait:0.5;tips' 2>&1 | Out-String
		Assert-ArenaLog $output
		if ($LASTEXITCODE -ne 0 -or $output -notmatch 'tips: [1-9]\d* shown, 0 problems') {
			Write-Host $output
			throw "Tooltips break their rule on the $($case.Key) screen."
		}
		# A failed pack opening, a skipped reward or a lost fight can still produce perfectly placed tips.
		$expected = switch ($case.Key) {
			'fight' { 'Fighting' }
			'full'  { 'Fighting' }
			'final' { 'Fighting' }
			'prints' { 'Reward' }
			'trait' { 'Reward' }
			'loot'  { 'Reward' }
			'doors' { 'Doors' }
			'pack'  { 'Pack' }
			default { 'Shop' }
		}
		if ($output -notmatch "tips: .*\($expected,") {
			Write-Host $output
			throw "The script did not reach the $($case.Key) screen (expected $expected)."
		}
	}
}

Write-Host 'All checks passed.' -ForegroundColor Green
