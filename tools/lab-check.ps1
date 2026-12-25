# Exercise the real bindings, the open journal, and a fresh process restoring its first cast.
param([string] $Exe)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
$project = @()
$mode = @()
if ($Exe) {
	$Exe = (Resolve-Path -LiteralPath $Exe).Path
} else {
	$Exe = Get-Godot
	$project = @('--path', $GameDir)
	$mode = @('--lab')
}
$profile = (New-Item -ItemType Directory -Path "$RepoRoot/build/lab-check-$([guid]::NewGuid())").FullName

function Invoke-LabTrial([string] $Name, [string[]] $Options, [string] $Play, [string] $Expect) {
	$log = Join-Path $profile "$Name.log"
	$engine = @('--fixed-fps','60','--quit-after','900','--log-file',$log)
	Invoke-ArenaHeadless $Exe $profile ($engine + $project + '--' + $Options + @('--trace','--play',"wait:0.6;$Play;quit")) | Out-Null
	$trace = Get-Content -Raw -LiteralPath $log
	Assert-ArenaLog $trace
	if ($trace -notmatch $Expect -or $trace -notmatch '(?m)^lab: (.+sessions[\\/][\w-]+)\r?$') {
		throw "Missing $Expect or lab path in $log"
	}
	$folder = $Matches[1]
	if (!(Test-Path -LiteralPath "$folder/rapport.html")) { throw "No report in $folder" }
	return $folder
}

$start = @('--hero','rodeur','--seed','1')
# An invalid first target must not become a played action. A held input that fires must be recorded once.
$play = 'key:2;cell:3,1;key:3;cell:3,1;cell:3,3;idle;keyname:F8;keyname:F2;wait:0.2;click:450,182;keyname:Escape'
$folder = Invoke-LabTrial 'record' ($start + $mode) $play 'step quit: .*AP 1, gold 12.*total 52'
if (!$project -and $folder -notmatch '[\\/]Arena-Lab[\\/]lab[\\/]sessions[\\/]') { throw 'Incorrect lab profile.' }
$file = Join-Path $folder 'run-001.jsonl'
$rows = (Get-Content -LiteralPath $file | ConvertFrom-Json).View
if (($rows.Action -join ',') -ne 'start,cast,cast,mark,edit,quit' -or $rows[3].Step -ne 2 -or
		$rows[3].Shot -or $rows[2].Target -ne 'D4' -or $rows[1].Damage + $rows[2].Damage -ne 52) { throw "Unexpected recording in $file" }
# F4 must also read the current file while its writer is still open. Swapping the scene ends --play.
$fork = Invoke-LabTrial 'resume' @('--resume',$file,'--step','1') 'key:3;cell:3,3;idle;keyname:F4;wait:0.3;click:487,316' 'lab: resumed run-001 · 1'
$branch = (Get-Content -LiteralPath "$fork/run-002.jsonl" | ConvertFrom-Json)[0]
if ($branch.Check -ne (Get-Content -LiteralPath $file | ConvertFrom-Json)[2].Check -or !$branch.View.Assisted) {
	throw 'Restoring the same shot diverged.'
}
$observed = Invoke-LabTrial 'observe' ($start + '--observe') 'keyname:F2;key:3;cell:3,1;idle;keyname:F9;wait:0.2;keyname:Enter' 'step quit: .*AP 3, gold 2.*total 24'
if (((Get-Content -LiteralPath "$observed/run-001.jsonl" | ConvertFrom-Json).View.Action -join ',') -ne 'start,cast,mark,quit') {
	throw 'Observation blocked play, lost a marker or accepted an unintended action.'
}
# The source checkout must still be silent by default.
if ($project) {
	$plain = (New-Item -ItemType Directory -Path "$profile/ordinary").FullName
	Invoke-ArenaHeadless $Exe $plain ($project + @('--fixed-fps','60','--quit-after','300','--','--seed','1','--play','wait:0.6;keyname:F8;quit')) | Out-Null
	if (Test-Path -LiteralPath "$plain/Arena-Exploration/lab") { throw 'Recording was not opt-in.' }
}
if (Get-ChildItem -LiteralPath $profile -Recurse -Filter '*.cfg' | Where-Object Name -Match '^(run|playtest-\d+|exploration-v6)\.cfg$') {
	throw 'The laboratory touched ordinary progression.'
}
Write-Host "Local playtest checks passed. Traces in $profile"
