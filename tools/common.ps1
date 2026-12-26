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

# A source copy without its own .git must not inherit the enclosing worktree's revision.
function Get-ArenaRevision {
	if ((Test-Path -LiteralPath "$RepoRoot/.git") -and (Get-Command git -ErrorAction SilentlyContinue)) {
		$head = git -C $RepoRoot rev-parse --short HEAD 2>$null
		if ($LASTEXITCODE -eq 0) {
			$changes = git -C $RepoRoot --no-optional-locks status --porcelain 2>$null
			if ($LASTEXITCODE -eq 0) { return "$head$(if ($changes) { ' + local changes' })" }
		}
	}
	return 'unknown'
}

# Keep diagnostic files local. Shorten paths in arguments, exceptions and engine output.
function Format-ArenaDiagnostic([string] $Text) {
	foreach ($pair in @(@($RepoRoot, '.'), @($HOME, '~'))) {
		if ($pair[0]) {
			$Text = $Text.Replace($pair[0], $pair[1], 'OrdinalIgnoreCase')
			$Text = $Text.Replace($pair[0].Replace('\','/'), $pair[1], 'OrdinalIgnoreCase')
		}
	}
	return $Text
}

# Godot may log an exception or a rejected script command and still exit successfully.
function Assert-ArenaLog([string] $OutputText) {
	if ($OutputText -match '(?m)^\s*((SCRIPT |SHADER )?ERROR:|Unhandled exception|[\w.]*Exception:|--kit:|--play: unknown|pack: no pack|win: no fight)') {
		Write-Host $OutputText
		throw 'Godot reported an error.'
	}
}

# Resolve Godot before redirecting its Windows data and cache directories.
function Invoke-ArenaHeadless([string] $Executable, [string] $ProfileDir, [string[]] $Options, [int] $ExpectedExit = 0,
		[switch] $FirstImport) {
	$old = $env:APPDATA, $env:LOCALAPPDATA
	$arguments = @('--headless', '--audio-driver', 'Dummy') + $Options
	$output = $actual = $hex = $null
	try {
		try {
			$env:APPDATA = $env:LOCALAPPDATA = $ProfileDir
			$output = & $Executable @arguments 2>&1 | Out-String
			$actual = $LASTEXITCODE
		} finally {
			$env:APPDATA, $env:LOCALAPPDATA = $old
		}
		$hex = '0x{0:X8}' -f $actual
		if ($actual -ne $ExpectedExit) {
			Write-Host $output
			throw "Expected exit $ExpectedExit from $Executable, got $actual ($hex)."
		}
		if ($FirstImport -and $output -match "ERROR: Error loading custom project theme 'res://ui/theme.tres'") {
			# On a cold cache the editor opens the theme before generating its dependencies.
			# Keep the entire report and require a second, clean import. Other errors still fail here.
			$log = Join-Path $ProfileDir 'first-import.log'
			$output | Set-Content -LiteralPath $log
			Write-Warning "Theme requested before import. Checking again after import. First log: $log"
			$assets = Select-String -LiteralPath "$GameDir/ui/theme.tres" -Pattern '^\[ext_resource .*path="res://([^"]+)"'
			$paths = foreach ($asset in $assets) {
				$file = $asset.Matches[0].Groups[1].Value
				[regex]::Escape("res://$file")
				$remap = Select-String -LiteralPath "$GameDir/$file.import" -Pattern '^path="([^"]+)"'
				[regex]::Escape($remap.Matches[0].Groups[1].Value)
			}
			$theme = '(res://ui/theme\.tres|' + ($paths -join '|') + ')'
			$expected = "^ERROR: (Cannot open file|Unable to open file:|Failed loading resource:|Error loading custom project theme) '?$theme'?\.?$"
			$parse = "^ERROR: res://ui/theme\.tres:\d+ - Parse Error: \[ext_resource\] referenced non-existent resource at: $theme\.$"
			Assert-ArenaLog (($output -split '\r?\n' -notmatch $expected -notmatch $parse) -join [Environment]::NewLine)
		} else {
			Assert-ArenaLog $output
		}
		return $output
	} catch {
		# A final "step quit" trace can precede a native crash. Save both and never retry it away.
		$previousExit = $LASTEXITCODE
		try {
			$dir = New-Item -ItemType Directory -Force -Path "$RepoRoot/build/diagnostics"
			$path = Join-Path $dir.FullName "headless-$([guid]::NewGuid()).json"
			[ordered]@{
				utc = [datetime]::UtcNow
				revision = Get-ArenaRevision
				caller = Format-ArenaDiagnostic "$($MyInvocation.ScriptName):$($MyInvocation.ScriptLineNumber)"
				executable = Format-ArenaDiagnostic $Executable
				profile = Format-ArenaDiagnostic $ProfileDir
				arguments = @($arguments | ForEach-Object { Format-ArenaDiagnostic $_ })
				expectedExit = $ExpectedExit
				exitCode = $actual
				hex = $hex
				error = Format-ArenaDiagnostic $_.Exception.Message
				output = Format-ArenaDiagnostic $output
			} | ConvertTo-Json | Set-Content -LiteralPath $path -ErrorAction Stop
			Write-Warning "Headless failure saved in $path"
		} catch {
			Write-Warning "Could not save headless failure: $_"
		} finally {
			$global:LASTEXITCODE = $previousExit
		}
		throw
	}
}
