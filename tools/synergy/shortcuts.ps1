# Optional local shortcuts. Never start the lab or install files in a player's profile.
param(
	[Parameter(Mandatory)][string] $Report,
	[Parameter(Mandatory)][string] $Lab
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Windows shortcuts require PowerShell 7 on Windows.' }
$exe = Get-Item -LiteralPath $Lab
$root = Get-Item -LiteralPath $Report
if ($exe.Name -ne 'Arena.exe' -or !(Test-Path -LiteralPath "$root/results.json" -PathType Leaf)) {
	throw 'Expected an Arena lab executable and a generated report directory.'
}
$files = Get-ChildItem -LiteralPath "$root/situations" -File -Filter '*.json'
if (!$files) { throw 'No situations to play.' }
$shell = New-Object -ComObject WScript.Shell
$folder = New-Item -Path $root.FullName -Name Jouer -ItemType Directory
foreach ($file in $files) {
	$path = Join-Path $folder.FullName ($file.BaseName + '.lnk')
	$link = $shell.CreateShortcut($path)
	$link.TargetPath = $exe.FullName
	$link.WorkingDirectory = $exe.DirectoryName
	$link.Arguments = '-- --situation "' + $file.FullName + '"'
	$link.Save()
	$saved = $shell.CreateShortcut($path)
	if ($saved.TargetPath -ne $exe.FullName -or $saved.Arguments -ne $link.Arguments) {
		throw "Invalid shortcut for $($file.Name)"
	}
}
Write-Host "$($files.Count) shortcuts in $($folder.FullName)"
