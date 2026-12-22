# Windows-only. Probe the private desktop before running any rendered capture.
[CmdletBinding()]
param(
	[string]$VerifyDesktop,
	[switch]$Probe,
	[switch]$Plates,
	[string]$Exe,
	[string]$Project,
	[string]$Folder,
	[string]$Name = 'view',
	[ValidatePattern('^\d+x\d+$')][string]$Size = '1280x720',
	[ValidateRange(1,240)][int]$Fps = 60,
	[ValidateRange(1,20000)][int]$Frames = 2400,
	[string[]]$Options = @('--seed','4440','--hero','bretteur'),
	[string]$Play = 'idle;hover:159,212;wait:1.04'
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'This GPU capture requires an isolated Win32 desktop.' }
if (!('ArenaDesktop' -as [type])) { Add-Type -Path "$PSScriptRoot/ArenaDesktop.cs" }
if ($VerifyDesktop) {
	[ArenaDesktop]::Verify($VerifyDesktop)
	return
}
$pwsh = (Get-Process -Id $PID).Path
if ($Probe) {
	[ArenaDesktop]::Capture($pwsh, $PSCommandPath, '', @())
	return
}
if ($Name -notmatch '^[a-zA-Z0-9_-]+$') { throw 'Choose a simple capture name.' }
if (!$Folder) { $Folder = Join-Path $PSScriptRoot '../build/review' }
$dir = (New-Item -ItemType Directory -Force -Path $Folder).FullName
$trial = (New-Item -ItemType Directory -Force -Path "$dir/profile").FullName
$log = Join-Path $dir "$Name.log"
$shot = Join-Path $dir "$Name.png"
if (!$Exe) {
	. "$PSScriptRoot/common.ps1"
	$Exe = Get-Godot
	if (!$Project) { $Project = $GameDir }
}
# The console wrapper creates a second process. Run the actual window owner so the PID check is meaningful.
$Exe = (Resolve-Path -LiteralPath ($Exe -replace '_console\.exe$','.exe')).Path
if ((Split-Path -Leaf $Exe) -notmatch '^(Arena|Godot[^\\/]*)\.exe$') { throw 'Expected Arena.exe or Godot.' }
if ($Options | Where-Object { $_ -match '^--(full|window|editor|display|audio|path|position|script|render|remote|headless|play|shot|log|debug)' -or $_ -eq 'full' }) {
	throw 'Pass only game scenario options.'
}
$arguments = @('--windowed','--audio-driver','Dummy','--fixed-fps',"$Fps",'--disable-vsync',
	'--quit-after',"$Frames",'--log-file',$log)
if ($Project) { $arguments += @('--path',(Resolve-Path -LiteralPath $Project).Path) }
if ($Plates) { $arguments += @('--resolution', $Size, 'res://scripts/Fx/plates.tscn') }
$arguments += @('--','--trace','--window',$Size) + $Options + @('--shot',$shot)
if ($Play) { $arguments += @('--play',$Play.Replace('@/',($dir.Replace('\','/') + '/'))) }
$old = $env:APPDATA, $env:LOCALAPPDATA
try {
	$env:APPDATA = $env:LOCALAPPDATA = $trial
	[ArenaDesktop]::Capture($pwsh, $PSCommandPath, $Exe, $arguments)
} finally {
	$env:APPDATA, $env:LOCALAPPDATA = $old
}
if (!(Test-Path -LiteralPath $shot) -or !(Select-String -LiteralPath $log -Pattern '^shot:' -Quiet)) {
	throw "Capture incomplete. Check $log"
}
if (Select-String -LiteralPath $log -Pattern '^(SHADER |SCRIPT )?ERROR' -Quiet) { throw "Engine error. Check $log" }
Write-Output $shot
