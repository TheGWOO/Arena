# Exports the game for Windows (release build) into a folder, and zips it when -Zip is given.
# Needs Godot's export templates for the installed version (editor: Editor > Manage Export Templates).
param(
	[Parameter(Mandatory)][string]$OutDir,
	[string]$Zip,
	[switch]$Lab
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
if ($Lab) {
	Copy-Item -LiteralPath "$RepoRoot/tools/situations" -Destination "$out/situations" -Recurse
	# Only this isolated export defaults to recording. The project and other builds stay opt-in.
	@'
[application]
config/custom_user_dir_name="Arena-Lab"

[arena]
lab=true
'@ | Set-Content -LiteralPath "$out/override.cfg" -Encoding utf8NoBOM
	'@start "" "%~dp0Arena.exe" -- --observe' | Set-Content -LiteralPath "$out/Observation.cmd" -Encoding ascii
	@'
ARENA   /   LABORATOIRE

Arena.exe ouvre le labo. Observation.cmd enregistre une session sans l’atelier ni les reprises.
Les parties restent sur cet ordinateur. Demande l’accord de la personne avant de l’enregistrer.
Garde override.cfg et le dossier de données avec Arena.exe.

F8    Marquer le moment avec une capture du jeu, sans pause.
F9    Ajouter un repère avec une note. Entrée valide, Échap garde la capture seule.
F2    Ouvrir l’atelier entre deux actions. Changer d’équipement relance le combat.
F3    Inspecter le combat, le calcul du dernier sort et les conséquences de la fin de tour.
F4    Parcourir les parties, ouvrir leur dossier ou reprendre à l’action sélectionnée.
      Épingler garde une action dans Situations. Les exemples sont déjà disponibles.

La reprise crée une nouvelle partie. Conserve cet exécutable pour relire ses journaux.
Pour comparer deux choix, marque la situation avant le premier choix et reprends au repère.
Le dossier de chaque session contient rapport.html, les journaux et les captures.
'@ | Set-Content -LiteralPath "$out/LIRE AVANT DE JOUER.txt" -Encoding utf8
}
if ($Zip) { Compress-Archive -Path (Join-Path $out '*') -DestinationPath $Zip }
