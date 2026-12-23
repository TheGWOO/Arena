# Exports the game for Windows (release build) into a folder, and zips it when -Zip is given.
# Needs Godot's export templates for the installed version (editor: Editor > Manage Export Templates).
param(
	[Parameter(Mandatory)][string]$OutDir,
	[string]$Zip
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$godot = Get-Godot
if ($Zip -and (Test-Path -LiteralPath $Zip)) { throw "Archive already exists: $Zip" }
$out = (New-Item -ItemType Directory -Force $OutDir).FullName
if (Get-ChildItem -LiteralPath $out -Force) { throw "Choose an empty export folder: $out" }
# The editor looks for templates under APPDATA. Give it only the files for this preset.
$sdk = ([xml](Get-Content -Raw -LiteralPath "$GameDir/Arena.csproj")).Project.Sdk
$version = ($sdk -split '/')[-1] + '.stable.mono'
$templates = "Godot/export_templates/$version"
$profileDir = (New-Item -ItemType Directory (Join-Path $RepoRoot "build/export-$([guid]::NewGuid())")).FullName
$staged = (New-Item -ItemType Directory (Join-Path $profileDir $templates)).FullName
$files = 'version.txt', 'windows_release_x86_64.exe', 'windows_release_x86_64_console.exe'
try {
	foreach ($name in $files) {
		Copy-Item -LiteralPath "$env:APPDATA/$templates/$name" -Destination $staged
	}
	$exe = Join-Path $out 'Arena.exe'
	$log = Invoke-ArenaHeadless $godot $profileDir @('--path', $GameDir, '--export-release', 'Windows Desktop', $exe)
	$log | Set-Content -LiteralPath "$profileDir/export.log"
	if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Export failed.' }
} finally {
	foreach ($name in $files) {
		$copy = Join-Path $staged $name
		if (Test-Path -LiteralPath $copy -PathType Leaf) { Remove-Item -LiteralPath $copy }
	}
}
if ($Zip) { Compress-Archive -Path (Join-Path $out '*') -DestinationPath $Zip }
