# Local, read-only inventory. No restore, editor, game or access to the contents of player profiles.
param([switch] $Json)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$findings = [Collections.Generic.List[object]]::new()
function Add-Finding([string] $Level, [string] $Area, [string] $Detail) {
	$findings.Add([pscustomobject]@{ level = $Level; area = $Area; detail = Format-ArenaDiagnostic $Detail })
}

# Report independent problems together, including on an incomplete checkout.
function Test-Section([string] $Area, [scriptblock] $Probe) {
	try { & $Probe }
	catch { Add-Finding error $Area $_.Exception.Message }
}

Test-Section 'Git' {
	$version = git --version
	$revision = Get-ArenaRevision
	if ($revision -eq 'unknown') { throw 'No readable Git checkout here.' }
	Add-Finding info Git "$version / $(Split-Path -Leaf $RepoRoot) / $revision"
}

# Only inspect build/* one level deep in each sibling. Never descend into archives or another worktree.
Test-Section 'Worktrees' {
	$trees = @($RepoRoot)
	if ((Test-Path -LiteralPath "$RepoRoot/.git") -and (Get-Command git -ErrorAction SilentlyContinue)) {
		$list = git -C $RepoRoot -c core.quotepath=false worktree list --porcelain
		if ($LASTEXITCODE) { throw 'git worktree list failed.' }
		$trees = foreach ($line in $list) {
			if ($line -match '^worktree (.*)$') { $folder = $Matches[1] }
			if ($line -match '^HEAD (.{7})') { $head = $Matches[1] }
			if ($line -match '^(branch refs/heads/|detached)(.*)$') {
				Add-Finding info Worktree "$(Split-Path -Leaf $folder) / $head $($Matches[2])"
				$folder
			}
		}
	}
	foreach ($tree in $trees) {
		$root = "$tree/build"
		if (!(Test-Path -LiteralPath $root -PathType Container)) { continue }
		$exports = foreach ($dir in Get-ChildItem -LiteralPath $root -Directory) {
			$data = "$dir/data_Arena_windows_x86_64"
			if (!(Test-Path -LiteralPath "$dir/Arena.exe") -and !(Test-Path -LiteralPath $data)) { continue }
			$required = "$dir/Arena.exe", "$data/Arena.dll", "$data/Arena.Core.dll", "$data/GodotSharp.dll"
			if ($dir.Name -like 'Arena-Lab*') { $required += "$dir/override.cfg" }
			if ($dir.Name -eq 'Arena-Exploration-v6-Test') {
				$required += "$dir/override.cfg", "$dir/Observation.cmd", "$dir/Synergies/results.json"
			}
			foreach ($file in $required) {
				if (!(Test-Path -LiteralPath $file -PathType Leaf)) {
					Add-Finding warning Build "$(Split-Path -Leaf $tree)/build/$($dir.Name) missing $(Split-Path -Leaf $file)"
				}
			}
			$dir.Name
		}
		if ($exports) { Add-Finding info Builds "$(Split-Path -Leaf $tree)/build/ $($exports -join ', ')" }
	}
	if (!($findings.area -contains 'Builds')) { Add-Finding info Builds 'No local Windows exports found.' }
}

Add-Finding info PowerShell "$($PSVersionTable.PSVersion)"
# Windows may expose only a Store alias. Inspect the executable without launching it.
$python = Get-Command python -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($python.Version -ge [version]'3.11') { Add-Finding info Python "$($python.FileVersionInfo.ProductVersion) / analysis and tests" }
else { Add-Finding warning Python 'Optional analysis and tests require Python 3.11+ on PATH.' }

Test-Section '.NET' {
	$pin = (Get-Content -Raw -LiteralPath "$RepoRoot/global.json" | ConvertFrom-Json).sdk
	Push-Location -LiteralPath $RepoRoot
	try {
		$version = dotnet --version 2>$null
		if ($LASTEXITCODE) { throw "Cannot resolve SDK $($pin.version) ($($pin.rollForward))." }
		Add-Finding info '.NET' "$version / global.json $($pin.version) ($($pin.rollForward))"
	} finally { Pop-Location }
}

Test-Section 'Godot' {
	$pin = ([xml](Get-Content -Raw -LiteralPath "$GameDir/Arena.csproj")).Project.Sdk.Split('/')[-1]
	$templates = "$env:APPDATA/Godot/export_templates/$pin.stable.mono"
	$missing = 'version.txt', 'windows_release_x86_64.exe', 'windows_release_x86_64_console.exe' |
		Where-Object { !(Test-Path -LiteralPath "$templates/$_" -PathType Leaf) }
	if ($missing) { Add-Finding warning Export "Install $pin.stable.mono templates. Missing $($missing -join ', ')" }
	else { Add-Finding info Export "$pin.stable.mono Windows x86_64 templates present" }

	$engine = Get-Item -LiteralPath (Get-Godot)
	$version = $engine.VersionInfo.ProductVersion
	if ($engine.VersionInfo.FileVersion -ne $pin -or $version -notmatch '\.mono\.') {
		throw "$($engine.Name) ($version) does not match Godot.NET.Sdk/$pin. Check GODOT."
	}
	Add-Finding info Godot "$version / $($engine.Name)"
}

Test-Section 'Dependencies' {
	$cache = $env:NUGET_PACKAGES ?? "$HOME/.nuget/packages"
	$packages = foreach ($dir in 'game','src','tests','tools') {
		foreach ($project in Get-ChildItem -LiteralPath "$RepoRoot/$dir" -Filter '*.csproj' -File -Recurse) {
			$xml = [xml](Get-Content -Raw -LiteralPath $project.FullName)
			if ($xml.Project.Sdk -like '*/*') { $xml.Project.Sdk }
			foreach ($ref in $xml.SelectNodes('//PackageReference')) { "$($ref.Include)/$($ref.Version)" }
			foreach ($ref in $xml.SelectNodes('//ProjectReference|//EmbeddedResource|//Compile[@Include]')) {
				if (!(Test-Path -Path "$($project.DirectoryName)/$($ref.Include)" -PathType Leaf)) {
					Add-Finding error Dependency "$($project.Name) missing $($ref.Include)"
				}
			}
		}
	}
	foreach ($package in $packages | Sort-Object -Unique) {
		if (Test-Path -LiteralPath "$cache/$package/.nupkg.metadata") { Add-Finding info NuGet "$package cached" }
		else { Add-Finding warning NuGet "$package absent from default cache. Restore may be needed." }
	}
}

Test-Section 'Resources' {
	# Resolve res:// with exact case even on Windows, independently of the editor cache.
	$files = Get-ChildItem -LiteralPath $GameDir | Where-Object Name -NE '.godot' | Get-ChildItem -File -Recurse
	$paths = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
	foreach ($file in $files) { [void]$paths.Add([IO.Path]::GetRelativePath($GameDir, $file.FullName).Replace('\','/')) }
	$owners = @{}
	foreach ($path in $paths) {
		if ($path -match '\.json$') {
			try { [System.Text.Json.JsonDocument]::Parse([IO.File]::ReadAllText("$GameDir/$path")).Dispose() }
			catch { Add-Finding error JSON "Cannot parse $path. $($_.Exception.Message)" }
		}
		if ($path -match '\.(png|svg|ttf)$' -and !$paths.Contains("$path.import")) { Add-Finding error Import "Missing $path.import" }
		if ($path -match '\.(cs|gdshader)$' -and !$paths.Contains("$path.uid")) { Add-Finding error UID "Missing $path.uid" }
		if ($path -match '\.(uid|import)$') {
			$source = $path -replace '\.(uid|import)$',''
			if (!$paths.Contains($source)) { Add-Finding error Resource "Orphan $path" }
			$text = [IO.File]::ReadAllText("$GameDir/$path")
			if ($path.EndsWith('.import') -and !$text.Contains('source_file="res://' + $source + '"')) {
				Add-Finding error Import "Wrong source_file in $path"
			}
			if ($text -cnotmatch '(?m)^(?:uid=")?(uid://[a-z0-9]+)"?\r?$') { Add-Finding error UID "Invalid $path"; continue }
			$id = $Matches[1]
			if ($owners[$id]) { Add-Finding error UID "$id in $path and $($owners[$id])" }
			$owners[$id] = $path
		}
		if ($path -match '\.(tscn|tres|godot)$') {
			foreach ($ref in [regex]::Matches([IO.File]::ReadAllText("$GameDir/$path"), '"res://([^"]+)"')) {
				if (!$paths.Contains($ref.Groups[1].Value)) { Add-Finding error Resource "$path missing $($ref.Value)" }
			}
		}
	}
	if (!$paths.Contains('project.godot')) { throw 'Missing game/project.godot.' }
	$config = [IO.File]::ReadAllText("$GameDir/project.godot")
	if (!$config.Contains('config/use_custom_user_dir=true') -or !$config.Contains('config/custom_user_dir_name="Arena-Exploration"')) {
		Add-Finding error Profile 'Expected isolated Arena-Exploration profile in game/project.godot.'
	}
	if ($paths.Contains('override.cfg')) { Add-Finding warning Profile 'game/override.cfg can redirect source profiles.' }
	Add-Finding info Resources "$($paths.Count) game files, $($owners.Count) unique sidecar IDs"
}

Test-Section 'Profiles' {
	foreach ($name in 'Arena-Convergence','Arena-Exploration','Arena-Exploration-v6-Test','Arena-Lab') {
		$exists = Test-Path -LiteralPath "$env:APPDATA/$name" -PathType Container
		Add-Finding info Profile "%APPDATA%/$name present=$exists"
	}
}

Test-Section 'Disk' {
	$drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($RepoRoot))
	Add-Finding info Disk ('{0:N1} GiB free' -f ($drive.AvailableFreeSpace / 1GB))
	$options = [IO.EnumerationOptions]@{ RecurseSubdirectories = $true; AttributesToSkip = 'ReparsePoint' }
	foreach ($dir in 'game/.godot','build') {
		$folder = [IO.DirectoryInfo]::new("$RepoRoot/$dir")
		$size = 0L
		if ($folder.Exists) { foreach ($file in $folder.EnumerateFiles('*', $options)) { $size += $file.Length } }
		Add-Finding info Disk ('{0} {1:N1} MiB' -f $dir, ($size / 1MB))
	}
}

Test-Section 'Checks' {
	$reports = Get-ChildItem -Path "$RepoRoot/build/check-*/check.json" -File -ErrorAction SilentlyContinue |
		Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 3
	if (!$reports) { Add-Finding info Check 'No local record. Run pwsh tools/check.ps1.' }
	foreach ($file in $reports) {
		$path = "build/$($file.Directory.Name)/check.json"
		try {
			$check = Get-Content -Raw -LiteralPath $file | ConvertFrom-Json
			if (!$check.status) { throw 'Incomplete record.' }
		} catch {
			Add-Finding warning Check "Cannot read $path"
			continue
		}
		$level = if ($check.status -eq 'failed') { 'warning' } else { 'info' }
		Add-Finding $level Check "$($file.LastWriteTime.ToString('s')) $($check.revision) $($check.status) / $($check.step) / $path"
	}
	$last = Get-ChildItem -LiteralPath "$RepoRoot/build/diagnostics" -Filter 'headless-*.json' -File -ErrorAction SilentlyContinue |
		Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
	if ($last) {
		$failure = Get-Content -Raw -LiteralPath $last | ConvertFrom-Json
		Add-Finding info Failure "$($last.LastWriteTime.ToString('s')) $($failure.revision) $($failure.hex) / build/diagnostics/$($last.Name)"
	}
}

if ($Json) { ConvertTo-Json -InputObject $findings }
else { foreach ($row in $findings) { '[{0,-7}] {1,-12} {2}' -f $row.level, $row.area, $row.detail } }
if ($findings.level -contains 'error') { exit 1 }
