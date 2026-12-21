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
	# Every tooltip on each screen against its placement rule (docs/design/flow.md, "Tooltips").
	foreach ($screen in 'fight', 'loot', 'shop', 'doors', 'pack') {
		$where = if ($screen -eq 'fight') { @() } else { @('--screen', $screen) }
		$output = & $godot --headless --path $GameDir --quit-after 20000 '--' --seed 7 --kit couronne,bombe @where --play 'wait:0.5;tips' 2>&1 | Out-String
		if ($LASTEXITCODE -ne 0 -or $output -notmatch 'tips: \d+ shown, 0 problems') {
			Write-Host $output
			throw "Tooltips break their rule on the $screen screen."
		}
	}
}

Write-Host 'All checks passed.' -ForegroundColor Green
