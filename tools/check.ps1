# Full verification: build everything, run the tests, then import and boot the Godot game headlessly.
# Run before every commit. Exits non-zero on the first failure.

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"

$profileDir = (New-Item -ItemType Directory (Join-Path $RepoRoot "build/check-$([guid]::NewGuid())")).FullName
$report = [ordered]@{ startedUtc = [datetime]::UtcNow; revision = Get-ArenaRevision; step = 'Prerequisites' }

function Write-CheckResult([string] $Status, [string] $Message) {
	$report.status = $Status
	$report.updatedUtc = [datetime]::UtcNow
	$report.error = Format-ArenaDiagnostic $Message
	$report | ConvertTo-Json | Set-Content -LiteralPath "$profileDir/check.json"
}

trap {
	if ($report) {
		try { Write-CheckResult 'failed' $_.Exception.Message }
		catch { Write-Warning "Could not record check result: $_" }
	}
	break
}

function Invoke-Step([string] $Name, [scriptblock] $Body) {
	Write-Host "==> $Name" -ForegroundColor Cyan
	$report.step = $Name
	Write-CheckResult 'running'
	& $Body
	if ($LASTEXITCODE -ne 0) { throw "$Name failed (exit code $LASTEXITCODE)." }
}

Write-CheckResult 'running'
$solution = Join-Path $RepoRoot 'Arena.sln'
$godot = Get-Godot

Invoke-Step 'Build' { dotnet build $solution --nologo -v quiet }
Invoke-Step 'Simulation driver' { dotnet build (Join-Path $RepoRoot 'tools/simulation') --nologo -v quiet }
Invoke-Step 'Test' { dotnet test $solution --nologo --no-build -v quiet }
Invoke-Step 'Synergy explorer' {
	dotnet run --project "$RepoRoot/tools/synergy" -c Release -- run "$RepoRoot/tools/synergy/study.json" "$profileDir/synergy"
}
Invoke-Step 'Candidate interactions' {
	dotnet run --project "$RepoRoot/tools/synergy" -c Release --no-build -- run "$RepoRoot/tools/synergy/v6.json" "$profileDir/candidate"
}
Invoke-Step 'Replay situations' {
	$cases = Get-ChildItem -LiteralPath "$RepoRoot/tools/situations" -Filter '*.json' -File
	if (!$cases) { throw 'Empty situation library.' }
	dotnet run --project "$RepoRoot/tools/simulation" --no-build -- situations @($cases.FullName)
}
$python = Get-Command python -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($python.Version -ge [version]'3.11') {
	foreach ($suite in 'playtests','simulation') {
		Invoke-Step "Python $suite" { & $python.Source -B -m unittest discover -s "$PSScriptRoot/$suite" }
	}
} else { Write-Warning 'Skipping the optional playtest and simulation analysis tests. Install Python 3.11+ to run them.' }
Invoke-Step 'Headless diagnostics' { & "$PSScriptRoot/health-check.ps1" }
Invoke-Step 'Sound and score' { dotnet run --project (Join-Path $RepoRoot 'tools/sound') -c Release -- --verify }

Invoke-Step 'Godot import' {
	$import = @('--path', $GameDir, '--import')
	if (!(Test-Path -LiteralPath "$GameDir/.godot/imported")) {
		Invoke-ArenaHeadless $godot $profileDir $import -FirstImport | Out-Null
	}
	Invoke-ArenaHeadless $godot $profileDir $import | Out-Null
}

Invoke-Step 'Godot boot' {
	# --quit-after is a safety net so a broken scene can never hang the check; --smoke validates the content and quits.
	$smoke = @('--path', $GameDir, '--quit-after', '600', '--', '--smoke')
	foreach ($invalid in @(@('--classic'), @('--classic','0'), @('--classic','1','--classic','2'))) {
		$rejected = Invoke-ArenaHeadless $godot $profileDir ($smoke + $invalid) -ExpectedExit 1
		if ($rejected -notmatch 'Expected a single --classic') { throw "Wrong reason for rejecting $invalid." }
	}
	$conflict = Invoke-ArenaHeadless $godot $profileDir ($smoke + @('--sample','builds','--trial','route')) -ExpectedExit 1
	if ($conflict -notmatch 'Expected a single --trial or --sample') { throw 'Conflicting trial selectors.' }
	$output = Invoke-ArenaHeadless $godot $profileDir ($smoke + @('--classic','1'))
	if (!(Test-Path -LiteralPath "$profileDir/Arena-Exploration/logs/godot.log")) { throw 'Missing isolated Godot log.' }
	if ($output -notmatch 'Arena\.Core \d+\.\d+\.\d+' -or $output -notmatch 'content: 0 problems' -or $output -notmatch 'art: 0 missing' -or $output -notmatch 'Picking on projected floor: 441 matches') {
		Write-Host $output
		throw 'The game did not boot cleanly: no Arena.Core banner, content problems or missing art.'
	}
}

Invoke-Step 'Combat previews, input and shop decisions' {
	# Check the game's projection of the rules, through the same input path as the player.
	function Test-ArenaScript([string] $Steps, [string[]] $Patterns, [string[]] $Options = @(),
			[string] $Hero = 'bretteur', [int] $MaxCastMs = 0, [int] $Frames = 750) {
		$start = @('--path', $GameDir, '--fixed-fps', '60', '--quit-after', $Frames, '--', '--hero', $Hero, '--seed', '1', '--unlock', '0', '--trace')
		$output = Invoke-ArenaHeadless $godot $profileDir ($start + $Options + @('--play', "wait:0.6;$Steps;quit"))
		foreach ($pattern in $Patterns + 'step quit:') {
			if ($output -notmatch $pattern) {
				Write-Host $output
				throw "Missing game trace: $pattern"
			}
		}
		if ($MaxCastMs -gt 0) {
			# Fixed frames measure in-game animation time independently of machine speed.
			$casts = [regex]::Matches($output, 'resolved \w+: (\d+) ms,')
			if (!$casts.Count) { throw "No cast timings in $Steps." }
			foreach ($cast in $casts) {
				if ([int]$cast.Groups[1].Value -gt $MaxCastMs) {
					throw "Cast took longer than $MaxCastMs ms ($($cast.Value))"
				}
			}
		}
	}

	# All five relics can answer one shot. The falling mark and AP are already usable in a queued order.
	Test-ArenaScript 'key:2;cell:3,1;idle;key:3;cell:3,3;idle' @(
		'chain javelot: .*Piste .*Fauve .*Meute .*Tableau de chasse .*Troph.*PA.*Ricochet'
		'step quit: .*AP 5, .*mult 2, total 268'
	) @('--kit','piste,fauve,meute,tableau_de_chasse,trophee') 'rodeur' -MaxCastMs 2550
	# Mark the nearer Brute so the refund still queues a second Javelot without a free return.
	Test-ArenaScript 'key:4;cell:2,4;idle;key:3;cell:2,4;key:3;cell:3,1;idle' @(
		'step cell:3,1: .*AP 4, .*total 108'
		'step quit: .*AP 3, .*total 240'
	) @('--kit','piste,fauve,meute,tableau_de_chasse,trophee,flair') 'rodeur'
	# Both aims on the same enemy, then two back hits with one buffered while the first plays.
	Test-ArenaScript 'cell:2,5;idle;key:1;hovercell:2,4;wait:0.15;hovercell:2,3;wait:0.2;cell:2,3;idle;key:1;cell:2,4;key:1;cell:2,4;idle' @(
		'path: cross False, .*hint Frappe sur place'
		'aim entaille: landing \(2,3\) loss 20'
		'path: cross True, .*hint Frappe et traverse'
		'step quit: .*hero \(2,3\), AP 0, .*MP 1, trait False, mult 3, total 48'
	)
	# A first Javelot from D7 can already bounce off the Lanceuse. No mark, pull or gear.
	Test-ArenaScript 'key:3;hovercell:3,1;wait:0.2;cell:3,1;idle' @(
		'bounce targets: \(3,1\)'
		'path: cross False, bounce \(2,4\), self 0, first 12 x 1, hint Ricochet'
		'step quit: .*hero \(3,6\), AP 3, .*MP 4, trait False, mult 2, total 24'
	) @() 'rodeur'
	# The mark applies to one hit. The bounce into the second enemy's back raises the rest of the turn.
	Test-ArenaScript 'key:2;cell:3,1;idle;key:3;hovercell:3,3;wait:0.2;cell:3,3;idle' @(
		'path: cross False, bounce \(2,4\), self 0, first 12 x 2'
		'resolved javelot: .*cause De dos \+1'
		'step quit: .*AP 1, .*MP 4, trait False, mult 2, total 52'
	) @() 'rodeur'
	# Aim at the dotted landing during Harpon. Further keys, presses and motion leave this one order frozen.
	Test-ArenaScript 'key:2;cell:3,1;key:3;hovercell:3,3;wait:0.03;cell:3,3;key:1;cell:2,4;hovercell:4,6;wait:0.05;idle' @(
		'next 3: target \(3,3\), through -, dotted True, locked False, .*hint Ensuite .*Ricochet .*1 PA'
		'step idle: .*busy True, .*\r?\nnext 3: target \(3,3\), through -, dotted True, locked True'
		'path: cross False, bounce \(2,4\), self 0, first 12 x 2, hint En attente'
		'sides \[Front Back\], AP after 1'
		'step quit: .*AP 1, .*MP 4, trait False, mult 2, total 52'
	) @() 'rodeur'
	# The old D2 is refused. D4 can still be queued then cleared with a right click.
	Test-ArenaScript 'key:2;cell:3,1;click:121,160;cell:3,1;cell:3,3;rclick:355,180;idle;cell:3,5;idle' @(
		'step cell:3,3: .*\r?\nnext 3: target -, .*locked False'
		'next 3: target \(3,3\), through -, dotted True, locked True'
		'step quit: .*hero \(3,5\), AP 4, .*MP 3, trait True, mult 1, total 4'
	) @() 'rodeur'
	# An exit and victim while walking. Killing the brute cannot buffer a walk onto the corpse.
	Test-ArenaScript 'cell:2,5;key:1;hovercell:2,3;cell:2,3;idle;key:1;cell:2,4;idle;key:1;cell:2,4;cell:2,4;idle' @(
		'next 1: target \(2,3\), through \(2,4\), .*locked True'
		'aim entaille: landing \(2,3\) loss 20'
		'step quit: .*hero \(2,3\), AP 0, .*MP 1, trait False, mult 3, total 48'
	)
	# Neither side of a swap. The ranged shot at the old hero and self cast at the new hero are legal in the core.
	Test-ArenaScript 'cell:3,5;idle;key:4;cell:3,1;key:3;cell:3,5;key:5;cell:3,1;idle' @(
		'step key:5: .*busy True, .*\r?\nnext 3: target -, .*locked False'
		'step idle: .*busy True, .*\r?\nnext 5: target -, .*locked False'
		'step quit: .*hero \(3,1\), AP 5, .*MP 2, .*total 0'
	) @('--kit', 'echange,tourbillon')
	# A forming wall is unavailable. The selection survives landing. No walk through the burst.
	Test-ArenaScript 'key:4;cell:3,5;key:5;cell:3,5;idle;cell:3,5;cell:3,5;idle' @(
		'step idle: .*AP 5, .*\r?\nnext 5: target -, .*locked False'
		'aim eclat: .*blasts \[\(3,5\)\]'
		'step quit: .*hero \(3,6\), AP 3, .*MP 3, .*total 40'
	) @('--kit', 'rempart,eclat')
	# Tab, Escape and fast-forward each clear a queued shot.
	Test-ArenaScript 'key:3;cell:3,1;key:3;cell:3,1;keyname:Tab;keyname:Tab;key:3;cell:3,1;keyname:Escape;key:3;cell:3,1;keyname:Space;idle' @(
		'step keyname:Tab: .*\r?\nnext 3: .*locked True'
		'step keyname:Escape: .*\r?\nnext 3: .*locked True'
		'step keyname:Space: .*\r?\nnext 3: .*locked True'
		'step quit: .*hero \(3,6\), AP 3, .*MP 3, .*total 12'
	)
	# A refused hotkey's click comes after landing. No queued action during the enemy phase either.
	Test-ArenaScript 'key:3;cell:3,1;key:6;idle;cell:3,5;idle;keyname:Space;key:3;cell:3,1;idle' @(
		'next 0: target -, .*refused True'
		'step keyname:Space: .*busy False, hero \(3,6\), AP 3, .*MP 3, .*total 12'
		'step quit: .*turn 2, .*busy False, hero \(3,6\), AP 6, .*MP 3, .*total 0'
	)
	# Feinte has not yet landed visually. The upcoming shot is already behind the Colossus.
	Test-ArenaScript 'cell:3,5;idle;key:4;cell:3,2;key:3;hovercell:3,2;wait:0.1;cell:3,2;idle' @(
		'facing Down, guard True, final Up, sides \[Back\], AP after 2'
		'step quit: .*AP 2, .*mult 2, total 24'
	) @('--tableau', '3', '--kit', 'feinte')
	# After the first front impact, the shield leaves its base and the locked second shot stays at full Base.
	Test-ArenaScript 'key:3;cell:3,2;key:3;cell:3,2;wait:0.28;idle' @(
		'facing Down, guard True, final Down, sides \[Front\], AP after 0'
		'facing Down, guard False, final Down, sides \[Front\], AP after 0'
		'first 12 x 1, hint En attente'
		'step quit: .*AP 0, .*total 18'
	) @('--tableau', '3')
	# Breaking a crate creates Traversée in the core. Wait for the exit to clear, then click it explicitly.
	Test-ArenaScript 'cell:3,4;idle;key:2;cell:2,4;key:1;cell:1,4;idle;cell:1,4;idle' @(
		'step idle: .*hero \(3,4\), AP 5, .*total 14\r?\nnext 1: target -, .*locked False'
		'aim entaille: landing \(1,4\) loss 20'
		'step quit: .*hero \(1,4\), AP 3, .*trait False, .*total 38'
	)
	# The Colossus has a single guarded lane. Read the actual Base before and after the shield breaks.
	Test-ArenaScript 'key:3;hovercell:3,2;wait:0.3;cell:3,2;idle;key:3;hovercell:3,2;wait:0.25;cell:3,2;idle' @(
		'aim javelot: .*figure Garde \D+50 %, values True'
		'path: .*first 6 x 1'
		'aim javelot: .*figure Face, values True'
		'step quit: .*total 18'
	) @('--tableau', '3')
	Test-ArenaScript 'cell:4,6;idle;key:3;hovercell:3,2;wait:0.25;cell:3,2;idle' @(
		'aim javelot: .*figure Flanc, values True'
		'step quit: .*MP 2, .*total 12'
	) @('--tableau', '3')
	# Roll the barrel to the side barrels, then push the boss into the bird.
	Test-ArenaScript 'cell:2,6;idle;key:3;hovercell:3,5;wait:0.2;cell:3,5;idle;key:3;cell:3,2;idle' @(
		'aim javelot: .*blasts \[\(3,3\) \(2,3\) \(4,3\)\]'
		'step quit: .*AP 0, .*mult 5, total [1-9]\d*'
	) @('--tableau', '6', '--kit', 'recul,elan') 'rodeur'
	# One spell, two barrels and two rocks. The core separately checks which hits score.
	Test-ArenaScript 'key:4;cell:3,3;idle;key:5;cell:4,2;idle;cell:2,5;idle;key:6;hovercell:2,2;wait:0.25;cell:2,2;idle' @(
		'aim petard: .*blasts \[\(2,2\) \(2,3\) \(4,2\) \(4,3\) \(1,2\)\]'
		'resolved petard: \d+ ms,'
		'step quit: .*AP 1, .*mult 7, total [1-9]\d*'
	) @('--tableau', '6', '--kit', 'ombre,rempart,petard,elan,fragmentation,reaction_en_chaine') -MaxCastMs 2550
	# A blast can reach the shooter. The warning has to match the health actually lost.
	Test-ArenaScript 'cell:3,4;idle;key:2;cell:3,2;idle;cell:1,4;idle;key:4;hovercell:3,3;wait:0.25;cell:3,3;idle' @(
		'path: cross False, bounce -, self 8, first 18 x 2'
		'step quit: .*HP 102, .*AP 1, .*mult 5, total 230'
	) @('--tableau', '7', '--kit', 'hallali,recul,fragmentation,reaction_en_chaine') 'rodeur'

	# At range, moving to the shared lane exposes both initiative sources without a duplicate tooltip.
	Test-ArenaScript 'hovercell:3,5;wait:0.4' @(
		'threat \(3,5\): loss 20, orders \[1 2\], tip False'
	)
	Test-ArenaScript 'cell:3,5;idle;key:4;hovercell:3,1;wait:0.3;cell:3,1;idle;keyname:Space;idle;wait:0.3' @(
		'aim echange: landing \(3,1\) loss 8,'
		'turn 2, .*HP 52, busy False, hero \(3,1\)'
	) @('--kit', 'echange')
	Test-ArenaScript 'key:4;hovercell:3,5;wait:0.3;hovercell:3,2;wait:0.3;cell:3,2;idle;keyname:Space;idle;wait:0.3' @(
		'aim echange: landing \(3,5\) loss 0,'
		'aim echange: landing \(3,2\) loss 10,'
		'turn 2, .*HP 80, busy False, hero \(3,2\)'
	) @('--tableau', '6', '--kit', 'echange')
	Test-ArenaScript 'key:4;hovercell:2,5;wait:0.4;key:1;hovercell:3,5;wait:0.4;key:2;hovercell:3,5;wait:0.4;idle' @(
		'aim bombe: .*area 8, figure -'
		'aim entaille: .*blasts \[\(3,5\)\], area 8, figure -'
		'aim bourrade: .*blasts \[\(3,4\) \(2,3\) \(4,3\)\], area 15, figure Explosion \+1, values False'
	) @('--tableau', '6', '--kit', 'bombe')
	Test-ArenaScript 'key:3;hovercell:3,1;wait:0.15;cell:3,1;key:3;cell:3,1;idle;wait:0.5' @(
		'aim javelot: .*values True'
		'step cell:3,1: .*busy True, .*AP 3, .*standing loss 20'
		'turn 1, .*busy False, .*AP 0,'
	)
	# Don't promise a hit when Onde only pushes two barrels away.
	Test-ArenaScript 'key:4;hovercell:3,4;wait:0.3' @(
		'aim onde: .*figure -, values False'
	) @('--tableau', '9', '--kit', 'onde')
	$shop = Get-Content -Raw -LiteralPath (Join-Path $GameDir 'content/shop.json') | ConvertFrom-Json
	$winGold = $shop.gold_per_fight + $shop.gold_clean
	$firstGold = $shop.gold_start + $winGold
	$afterPack = $firstGold - ($shop.packs | Where-Object id -eq 'sorts').price
	# Reading Partie must leave the pick intact. Repeat with an affordable shop purchase and a reroll.
	Test-ArenaScript 'win;wait:0.8;keyname:Tab;wait:0.3;key:2;keyname:Tab;wait:0.3;key:1;wait:0.9;keyname:Tab;wait:0.3;key:2;keyname:R;keyname:Tab;wait:0.3' @(
		"step key:1: .*run Reward, .*gold $firstGold,"
		"step quit: .*run Shop, .*gold $firstGold,"
	)
	# A hurried space protects the reward. A paid pack asks again even after the deal has settled.
	Test-ArenaScript 'win;wait:0.1;keyname:Space;wait:0.6;key:2;wait:0.7;pack;wait:0.7;keyname:Space;wait:0.3;key:1;wait:0.4' @(
		"offer Reward: gold $firstGold, .*confirm skip True"
		"offer Pack: gold $afterPack, .*confirm skip True"
		"offer Shop: gold $afterPack, .*confirm skip False"
	)
	# Hold one paid card across a reroll and the next free choice, then release it at the forge.
	Test-ArenaScript 'win;wait:0.8;key:1;wait:0.9;shift:2;wait:0.35;keyname:R;wait:0.8;keyname:Space;wait:0.65;key:1;idle;win;wait:0.8;keyname:Space;wait:0.9;shift:3;wait:0.3' @(
		# The same card and price move from the second slot to the last. Releasing it leaves the shelf intact.
		('counter Shop: hold (?<held>\w+)@(?<price>\d+), fresh 2, last False, cards \[\w+ \k<held> \w+\]' +
			'(?s:.*?)counter Doors: hold \k<held>@\k<price>, fresh 2, last False, cards \[\]' +
			'(?s:.*?)counter Shop: hold \k<held>@\k<price>, fresh 2, last True, cards (?<shelf>\[\w+ \w+ \k<held>\])' +
			'(?s:.*?)counter Shop: hold -, fresh 3, last False, cards \k<shelf>')
	)
	# Five relics. Slot six is invalid, R must keep the original offer, only a second press spends the gold.
	Test-ArenaScript 'key:2;wait:0.7;key:6;keyname:R;key:1;wait:0.3;key:1;wait:0.4' @(
		'offer Shop: gold 6, pending 2, slot 1'
		'offer Shop: gold 0, pending 0, slot 0'
	) @('--screen', 'relics', '--kit', 'elan,dague,voile,quilles,crescendo')
	Test-ArenaScript 'win;wait:0.6;key:1;wait:0.8;key:6;wait:0.5;keyname:Escape;wait:0.3' @(
		"offer Reward: gold $firstGold, pending 1, slot 6"
		"step quit: .*\r?\noffer Reward: gold $firstGold, pending 0, slot 0"
	) @('--kit', 'grappin,bombe,feinte')
	# Save through the second fork. Only the engraved shove can aim at the empty cell beside the barrel.
	$saved = $firstGold + $winGold
	$afterEngraving = $saved - $shop.engraving.price
	$hardShop = 'win;wait:0.8;keyname:Space;wait:0.8;keyname:Space;wait:0.8;key:2;idle;win;wait:0.8;keyname:Space;wait:0.8;'
	$shove = 'keyname:Space;idle;cell:2,6;idle;key:2;hovercell:2,5;wait:0.3;cell:2,5;idle'
	Test-ArenaScript ($hardShop + $shove) @(
		"step quit: fight 6, .*AP 6, gold $saved,"
	) @('--tableau', '4')
	Test-ArenaScript ($hardShop + 'key:5;wait:0.5;' + $shove) @(
		"offer Shop: gold $afterEngraving, pending 0"
		'aim bourrade: .*blasts \[\(4,5\)\]'
		"step quit: fight 6, .*AP 5, gold $afterEngraving,"
	) @('--tableau', '4')
	# Force only the victories. Visit all eight counters, follow the normal doors and reach the real end card.
	$visit = 'win;wait:0.85;keyname:Space;wait:0.85;keyname:Space;wait:0.9;'
	$steps = foreach ($fight in 1..8) {
		if ($fight % 3 -eq 1) { $visit + 'key:1;idle' } else { $visit + 'idle' }
	}
	Test-ArenaScript (($steps + 'win;wait:1.55') -join ';') @(
		'run over: .*Won = True, FightsWon = 9, Fights = 9'
		'progress: bosses 0 -> 3, opened \[artificier geomancien horloger\]'
		'step quit: fight 9, .*run Won,'
	) -Frames 2400
}

Invoke-Step 'Tooltips' {
	# Every tooltip on each screen against its placement rule (docs/design/flow.md, "Tooltips"): the fight, the fight
	# with ten test relics (two abreast), the opener's loot, shop, doors and pack, the forge and the relics' shop.
	# Pin the hero as well as the seed. The player's last hero changes the spells, the trait and the bot's fight.
	$small = @('--hero', 'bretteur', '--seed', '7', '--kit', 'couronne,bombe')
	$cases = [ordered]@{
		fight = $small
		full  = @('--hero', 'rodeur', '--seed', '7', '--kit', 'dague,voile,curee,frenesie,crescendo,runes,tir_tendu,vampire,fievre,couronne')
		final = @('--hero', 'rodeur', '--seed', '4440', '--tableau', '9', '--kit', 'onde,echange,bombe,runes')
		prints = @('--hero', 'bretteur', '--seed', '4440', '--screen', 'loot')
		trait  = @('--hero', 'rodeur', '--seed', '4440', '--screen', 'loot')
		loot  = $small + @('--screen', 'loot')
		shop  = $small + @('--screen', 'shop')
		doors = $small + @('--screen', 'doors')
		pack  = $small + @('--screen', 'pack')
		forge  = $small + @('--screen', 'forge')
		relics = $small + @('--screen', 'relics')
	}
	foreach ($case in $cases.GetEnumerator()) {
		$start = @('--path', $GameDir, '--quit-after', '20000', '--')
		$output = Invoke-ArenaHeadless $godot $profileDir ($start + $case.Value + @('--play', 'wait:0.5;tips'))
		if ($output -notmatch 'tips: [1-9]\d* shown, 0 problems') {
			Write-Host $output
			throw "Tooltips break their rule on the $($case.Key) screen."
		}
		# A failed pack opening, a skipped reward or a lost fight can still produce perfectly placed tips.
		$expected = switch ($case.Key) {
			'fight' { 'Fighting' }
			'full'  { 'Fighting' }
			'final' { 'Fighting' }
			'prints' { 'Reward' }
			'trait' { 'Reward' }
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

Invoke-Step 'Exploration' { & "$PSScriptRoot/exploration.ps1" }
Invoke-Step 'Local playtest tools' { & "$PSScriptRoot/lab-check.ps1" }
Write-CheckResult 'passed'
Write-Host 'All checks passed.' -ForegroundColor Green
