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

Write-Host 'All checks passed.' -ForegroundColor Green
