# Full verification: build everything, run the tests, then import and boot the Godot game headlessly.
# Run before every commit. Exits non-zero on the first failure.

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$solution = Join-Path $RepoRoot 'Arena.sln'
$godot = Get-Godot

Invoke-Step 'Build' { dotnet build $solution --nologo -v quiet }
Invoke-Step 'Test' { dotnet test $solution --nologo --no-build -v quiet }
Invoke-Step 'Godot import' { & $godot --headless --path $GameDir --import 2>&1 | Out-Null }

Invoke-Step 'Godot boot' {
	# --quit-after is a safety net so a broken scene can never hang the check; --smoke validates the content and quits.
	$output = & $godot --headless --path $GameDir --quit-after 600 '--' --smoke 2>&1 | Out-String
	if ($LASTEXITCODE -ne 0 -or $output -notmatch 'Arena\.Core' -or $output -notmatch 'content: 0 problems' -or $output -notmatch 'art: 0 missing') {
		Write-Host $output
		throw 'The game did not boot cleanly: no Arena.Core banner, content problems or missing art.'
	}
}

Invoke-Step 'Tooltips' {
	# Every tooltip on each screen against its placement rule (docs/design/flow.md, "Tooltips"): the fight, the fight
	# with ten relics (the most a run may hold, two abreast), the opener's loot, shop, doors and pack, the forge and the relics' shop.
	# Pin the hero as well as the seed. The player's last hero changes the spells, the trait and the bot's fight.
	$small = @('--hero', 'bretteur', '--seed', '7', '--kit', 'couronne,bombe')
	$cases = [ordered]@{
		fight = $small
		full  = @('--hero', 'rodeur', '--seed', '7', '--kit', 'dague,voile,curee,frenesie,crescendo,runes,tir_tendu,vampire,fievre,couronne')
		loot  = $small + @('--screen', 'loot')
		shop  = $small + @('--screen', 'shop')
		doors = $small + @('--screen', 'doors')
		pack  = $small + @('--screen', 'pack')
		forge  = $small + @('--screen', 'forge')
		relics = $small + @('--screen', 'relics')
	}
	foreach ($case in $cases.GetEnumerator()) {
		$output = & $godot --headless --path $GameDir --quit-after 20000 '--' @($case.Value) --play 'wait:0.5;tips' 2>&1 | Out-String
		if ($LASTEXITCODE -ne 0 -or $output -notmatch 'tips: [1-9]\d* shown, 0 problems') {
			Write-Host $output
			throw "Tooltips break their rule on the $($case.Key) screen."
		}
		# A failed pack opening, a skipped reward or a lost fight can still produce perfectly placed tips.
		$expected = switch ($case.Key) {
			'fight' { 'Fighting' }
			'full'  { 'Fighting' }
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
