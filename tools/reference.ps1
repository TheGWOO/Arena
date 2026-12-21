# Captures the game's reference: screenshots on fixed seeds and scripts, the sound's WAV renders, and scripted runs
# played to their end; with -Base, compares them to an earlier capture (pixel for pixel, sample for sample).
# Some of the look is random or follows the wall clock (torches, lamp, sparks, idle figurines): -Repeat 3 captures the
# shots three times and keeps, in noise/, the pixels that moved (grown by a few pixels); -Base ignores those, and calls
# a shot changed past -Tolerance stray pixels (look at its diff- image below that).
# Slow (a few minutes): not part of check.ps1. Run it before and after a refactor that must not change the game.
#   pwsh tools/reference.ps1 -Out <folder> [-Repeat 3] [-Base <reference folder>] [-Only fight,shop] [-Skip sound,run,boss]
#   pwsh tools/reference.ps1 -Out <reference folder> -Noise <capture of the same code>,...   (widens its noise masks)
param(
	[Parameter(Mandatory)] [string] $Out,
	[string] $Base,
	[int] $Repeat = 1,
	[string[]] $Noise = @(),
	[int] $Tolerance = 500,
	[string[]] $Only = @(),
	[string[]] $Skip = @()
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
$Only = @($Only -split ',' | Where-Object { $_ })
$Skip = @($Skip -split ',' | Where-Object { $_ })

# Each shot: a name and the game's options (game/scripts/Main.cs). Waits are fixed so the frame is the same each time.
$Shots = [ordered]@{
	'fight'    = @('--seed', '1')
	'aim'      = @('--seed', '1', '--play', 'key:3;hovercell:3,1;wait:0.4')
	'tip'      = @('--seed', '1', '--play', 'hover:60,330;wait:0.8')
	'tipspell' = @('--seed', '1', '--play', 'hover:206,330;wait:0.8')
	'played'   = @('--seed', '1', '--play', 'key:3;cell:3,1;idle;wait:0.4')
	'loot'     = @('--seed', '1', '--screen', 'loot')
	'shop'     = @('--seed', '1', '--screen', 'shop')
	'doors'    = @('--seed', '1', '--screen', 'doors')
	'pack'     = @('--seed', '1', '--screen', 'pack')
	'kit'      = @('--seed', '1', '--kit', 'bombe,runes,detonateur')
	'menu'     = @('--open', 'menu')
	'settings' = @('--open', 'settings')
	'pause'    = @('--seed', '1', '--open', 'pause')
	'end'      = @('--seed', '1', '--open', 'end')
	'won'      = @('--seed', '1', '--open', 'won')
	'wide'     = @('--seed', '1', '--window', '1920x1200')
}

# The scripted run: each fight played greedily, then past the loot and the shop (Space), through the first door.
$Leg = 'auto;idle;wait:0.5;keyname:Space;wait:0.6;keyname:Space;wait:0.6;key:1;wait:0.8'
$Runs = [ordered]@{
	'run'  = @('--seed', '1', '--play', (((@($Leg) * 6) + @('auto;idle;wait:1')) -join ';'))
	'boss' = @('--seed', '1', '--tableau', '7', '--kit', 'bombe,runes,detonateur,mortier', '--play', 'auto;idle;wait:1;keyname:Space;wait:0.5')
}

New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$godot = Get-Godot
dotnet build (Join-Path $RepoRoot 'Arena.sln') --nologo -v quiet | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

Add-Type -AssemblyName System.Drawing.Common
[void][System.Drawing.Bitmap]::new(1, 1)
$drawing = [AppDomain]::CurrentDomain.GetAssemblies() |
	Where-Object { -not $_.IsDynamic -and $_.GetName().Name -match '^System\.(Drawing|Private\.Windows|Runtime\.InteropServices$|Runtime$)' } |
	ForEach-Object Location
Add-Type -ReferencedAssemblies $drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
public static class PixelDiff
{
	const int Moved = unchecked((int)0xFFFFFFFF);

	// Adds to the noise mask the pixels that differ between two captures of the same state, grown by `grow` pixels.
	public static void AddNoise(string a, string b, string noise, int grow)
	{
		var (w, h, pa) = Read(a);
		var (_, _, pb) = Read(b);
		var mask = File.Exists(noise) ? Read(noise).Pixels : new int[w * h];
		for (var i = 0; i < pa.Length; i++)
		{
			if (pa[i] == pb[i])
				continue;
			int cx = i % w, cy = i / w;
			for (var y = Math.Max(0, cy - grow); y <= Math.Min(h - 1, cy + grow); y++)
				for (var x = Math.Max(0, cx - grow); x <= Math.Min(w - 1, cx + grow); x++)
					mask[y * w + x] = Moved;
		}
		Write(w, h, mask, noise);
	}

	// Counts the pixels that differ outside the noise mask (and inside it); writes them in red over the dimmed image.
	public static string Compare(string a, string b, string noise, string diff)
	{
		var (w, h, pa) = Read(a);
		var (wb, hb, pb) = Read(b);
		if (w != wb || h != hb)
			return $"size {w}x{h} vs {wb}x{hb}";
		var mask = File.Exists(noise) ? Read(noise).Pixels : new int[w * h];
		int n = 0, quiet = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
		var outp = new int[pa.Length];
		for (var i = 0; i < pa.Length; i++)
		{
			outp[i] = unchecked((int)0xFF000000) | ((pa[i] >> 2) & 0x3F3F3F);
			if (pa[i] == pb[i])
				continue;
			if (mask[i] == Moved)
			{
				quiet++;
				continue;
			}
			n++;
			int cx = i % w, cy = i / w;
			x0 = Math.Min(x0, cx); y0 = Math.Min(y0, cy); x1 = Math.Max(x1, cx); y1 = Math.Max(y1, cy);
			outp[i] = unchecked((int)0xFFFF0000);
		}
		if (n == 0)
			return quiet == 0 ? "0" : $"0 ({quiet} in noise)";
		Write(w, h, outp, diff);
		return $"{n} in ({x0},{y0})-({x1},{y1})";
	}

	static (int Width, int Height, int[] Pixels) Read(string path)
	{
		using var b = new Bitmap(path);
		var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
		var p = new int[b.Width * b.Height];
		Marshal.Copy(d.Scan0, p, 0, p.Length);
		b.UnlockBits(d);
		return (b.Width, b.Height, p);
	}

	static void Write(int w, int h, int[] pixels, string path)
	{
		using var m = new Bitmap(w, h, PixelFormat.Format32bppArgb);
		var d = m.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
		Marshal.Copy(pixels, 0, d.Scan0, pixels.Length);
		m.UnlockBits(d);
		m.Save(path, ImageFormat.Png);
	}
}
'@

if ($Noise.Count -gt 0) {
	foreach ($other in @($Noise -split ',' | Where-Object { $_ })) {
		foreach ($png in Get-ChildItem $other -Filter *.png | Where-Object { $_.Name -notlike 'diff-*' }) {
			$mine = Join-Path $Out $png.Name
			if (-not (Test-Path $mine)) { continue }
			New-Item -ItemType Directory -Force (Join-Path $Out 'noise') | Out-Null
			[PixelDiff]::AddNoise($mine, $png.FullName, (Join-Path $Out "noise/$($png.Name)"), 3)
		}
	}
	Write-Host 'noise widened'
	return
}

function Want([string] $Name) { ($Only.Count -eq 0 -or $Only -contains $Name) -and $Skip -notcontains $Name }

# Runs the game with these options; returns its log. With -Until, stops the game a moment after its log shows that.
function Invoke-Game([string[]] $Options, [int] $Seconds = 90, [string] $Until) {
	# Keep the scripted fights independent of the hero picked in the player's most recent run.
	if ($Options -notcontains '--hero') { $Options += @('--hero', 'bretteur') }
	$log = Join-Path $env:TEMP "arena-ref-$PID.log"
	$p = Start-Process $godot -ArgumentList (@('--path', "`"$GameDir`"", '--fixed-fps', '60', '--') + ($Options | ForEach-Object { "`"$_`"" })) `
		-RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -NoNewWindow
	$deadline = (Get-Date).AddSeconds($Seconds)
	while (-not $p.WaitForExit(500)) {
		if ($Until -and (Get-Content $log -Raw -ErrorAction SilentlyContinue) -match $Until) { Start-Sleep 1; $p.Kill($true); break }
		if ((Get-Date) -gt $deadline) { $p.Kill($true); Write-Warning "timed out: $($Options -join ' ')"; break }
	}
	$p.WaitForExit()
	$text = (Get-Content $log -Raw) + (Get-Content "$log.err" -Raw)
	Remove-Item $log, "$log.err" -ErrorAction SilentlyContinue
	return $text
}

function Get-Errors([string] $Log) { @($Log -split "`n" | Where-Object { $_ -match 'ERROR|Exception|--play: unknown|no pack to open' }) }

foreach ($name in $Shots.Keys) {
	if (-not (Want $name)) { continue }
	$png = Join-Path $Out "$name.png"
	$log = Invoke-Game ($Shots[$name] + @('--shot', $png))
	$log | Set-Content (Join-Path $Out "$name.log")
	$errors = Get-Errors $log
	for ($k = 2; $k -le $Repeat -and (Test-Path $png); $k++) {
		$again = Join-Path $env:TEMP "arena-ref-$PID-again.png"
		Invoke-Game ($Shots[$name] + @('--shot', $again)) | Out-Null
		New-Item -ItemType Directory -Force (Join-Path $Out 'noise') | Out-Null
		[PixelDiff]::AddNoise($png, $again, (Join-Path $Out "noise/$name.png"), 3)
		Remove-Item $again
	}
	Write-Host ("shot  {0,-9} {1}" -f $name, ($(if (Test-Path $png) { 'ok' } else { 'MISSING' }) + $(if ($errors) { " - $($errors.Count) error line(s)" })))
}

foreach ($name in $Runs.Keys) {
	if (-not (Want $name)) { continue }
	$log = Invoke-Game $Runs[$name] 300 '(?m)^run over'
	$log | Set-Content (Join-Path $Out "$name.log")
	$errors = Get-Errors $log
	$over = ($log -split "`n" | Where-Object { $_ -match '^run over' } | Select-Object -First 1)
	Write-Host ("{0,-15} {1}" -f $name, "$(if ($over) { $over.Trim() } else { 'NOT OVER' })$(if ($errors) { " - $($errors.Count) error line(s)" })")
}

if (Want 'sound') {
	dotnet run --project (Join-Path $RepoRoot 'tools/sound') -- (Join-Path $Out 'sound') | Out-Null
	if ($LASTEXITCODE -ne 0) { throw 'Sound render failed.' }
	Write-Host "sound           $((Get-ChildItem (Join-Path $Out 'sound') -Filter *.wav).Count) renders"
}

if (-not $Base) { return }

# ---- Comparison ----
$Base = (Resolve-Path $Base).Path
$changed = 0
Write-Host "`ncompared to $Base" -ForegroundColor Cyan
foreach ($png in Get-ChildItem $Out -Filter *.png | Where-Object { $_.Name -notlike 'diff-*' }) {
	$old = Join-Path $Base $png.Name
	if (-not (Test-Path $old)) { Write-Host "  $($png.BaseName): no reference"; continue }
	$result = [PixelDiff]::Compare($old, $png.FullName, (Join-Path $Base "noise/$($png.Name)"), (Join-Path $Out "diff-$($png.Name)"))
	$stray = [int]($result -replace '^(\d+).*', '$1' -replace '^size.*', '-1')
	$verdict = if ($stray -eq 0) { "same $($result.Substring(1).Trim())" }
		elseif ($stray -gt 0 -and $stray -le $Tolerance) { "same, $result stray px (diff-$($png.Name))" }
		else { $changed++; "DIFFERS: $result px (diff-$($png.Name))" }
	Write-Host ("  {0,-13} {1}" -f $png.BaseName, $verdict)
}
foreach ($name in $Runs.Keys) {
	$new = Join-Path $Out "$name.log"
	$old = Join-Path $Base "$name.log"
	if (-not ((Test-Path $new) -and (Test-Path $old))) { continue }
	$a = (Get-Content $old | Where-Object { $_ -match '^(run|fight)\b' }) -join "`n"
	$b = (Get-Content $new | Where-Object { $_ -match '^(run|fight)\b' }) -join "`n"
	if ($a -ne $b) { $changed++ }
	Write-Host ("  {0,-13} {1}" -f $name, $(if ($a -eq $b) { 'same fights' } else { 'DIFFERS: its fights' }))
}
$sound = Join-Path $Out 'sound'
if (Test-Path $sound) {
	$differ = @(Get-ChildItem $sound -Filter *.wav | Where-Object {
		$old = Join-Path $Base "sound/$($_.Name)"
		-not (Test-Path $old) -or (Get-FileHash $old).Hash -ne (Get-FileHash $_.FullName).Hash
	})
	$changed += $differ.Count
	Write-Host "  sound         $(if ($differ) { 'DIFFERS: ' + ($differ.Name -join ', ') } else { 'same' })"
}
if ($changed -gt 0) { Write-Host "$changed difference(s)." -ForegroundColor Yellow; exit 1 }
Write-Host 'Same as the reference.' -ForegroundColor Green
