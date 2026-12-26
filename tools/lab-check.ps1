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
if ($branch.Check -ne (Get-Content -LiteralPath $file | ConvertFrom-Json)[2].Check -or !$branch.View.Assisted -or
		!$branch.Resumed -or $branch.Mode -ne 'tools') {
	throw 'Restoring the same shot diverged.'
}
$observed = Invoke-LabTrial 'observe' ($start + '--observe') 'keyname:F2;keyname:F3;key:3;cell:3,1;idle;keyname:F9;wait:0.2;keyname:Enter' 'step quit: .*AP 3, gold 2.*total 24'
$log = Get-Content -LiteralPath "$observed/run-001.jsonl" | ConvertFrom-Json
if ($log[0].Mode -ne 'observe' -or ($log.View.Action -join ',') -ne 'start,cast,mark,quit') {
	throw 'Observation blocked play, lost a marker or accepted an unintended action.'
}
# Replay a shipped situation through the real lab profile. The simulated turn must not change the live shot.
$library = if ($project) { "$RepoRoot/tools/situations" } else { "$(Split-Path -Parent $Exe)/situations" }
$hunt = (Get-Item -LiteralPath "$library/Chasse - avant le ricochet.json").FullName
$inspect = 'keyname:F3;keyname:Left;wait:0.1;keyname:Escape;key:3;cell:3,3;idle;keyname:F3;keyname:Right;wait:0.1;keyname:Escape'
$chain = Invoke-LabTrial 'inspect' @('--situation',$hunt) $inspect 'step quit: .*AP 5, .*mult 2, total 268'
$trace = Get-Content -Raw -LiteralPath "$profile/inspect.log"
if ($trace -notmatch 'lab inspector: Forecast / .*50 > 30 PV' -or
		$trace -notmatch 'lab inspector: Cast / Javelot .*264 dégâts .*75 PV retirés.*12 × 9 = 108.*12 × 13 = 156' -or
		((Get-Content -LiteralPath "$chain/run-001.jsonl" | ConvertFrom-Json).View.Action -join ',') -ne 'start,cast,finish,quit') {
	throw 'Inspector lost a hit, changed the fight or recorded a forecast.'
}
$pin = Invoke-LabTrial 'pin' ($start + $mode) 'key:2;cell:3,1;idle;keyname:F8;keyname:F4;wait:0.3;click:507,70;wait:0.3;click:487,316' 'lab: resumed .*Action 1 · 1'
$pinned = Get-Content -LiteralPath "$pin/run-002.jsonl" | ConvertFrom-Json
if (!$pinned[0].Resumed -or $pinned[0].Check -ne (Get-Content -LiteralPath $file | ConvertFrom-Json)[1].Check) {
	throw 'The pinned marker did not restore the recorded state.'
}
# The source checkout must still be silent by default.
if ($project) {
	$python = Get-Command python -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
	if ($python.Version -ge [version]'3.11') {
		$marks = & $python.Source -B "$PSScriptRoot/playtests/analyze.py" "$profile/Arena-Exploration/lab/sessions" --marks | ConvertFrom-Json
		if ($LASTEXITCODE -or $marks.count -ne 3 -or ($marks.rows | Where-Object mode -EQ 'observe').step -ne 1 -or
				($marks.rows | Where-Object path -EQ ([IO.Path]::GetFullPath($file))).step -ne 2) {
			throw 'The analyzer could not recover the recorded markers.'
		}
	}
	$plain = (New-Item -ItemType Directory -Path "$profile/ordinary").FullName
	Invoke-ArenaHeadless $Exe $plain ($project + @('--fixed-fps','60','--quit-after','300','--','--seed','1','--play','wait:0.6;keyname:F3;keyname:F8;quit')) | Out-Null
	if (Test-Path -LiteralPath "$plain/Arena-Exploration/lab") { throw 'Recording was not opt-in.' }
}
if (Get-ChildItem -LiteralPath $profile -Recurse -Filter '*.cfg' | Where-Object Name -Match '^(run|playtest-\d+|exploration-v6)\.cfg$') {
	throw 'The laboratory touched ordinary progression.'
}
Write-Host "Local playtest checks passed. Traces in $profile"
