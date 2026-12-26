# Exports the game for Windows (release build) into a folder, and zips it when -Zip is given.
# Needs Godot's export templates for the installed version (editor: Editor > Manage Export Templates).
param(
	[Parameter(Mandatory)][string]$OutDir,
	[string]$Zip,
	[switch]$Lab,
	[switch]$Candidate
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
if ($Lab -or $Candidate) {
	Copy-Item -LiteralPath "$RepoRoot/tools/situations" -Destination "$out/situations" -Recurse
	# Only this isolated export defaults to recording. The project and other builds stay opt-in.
	$userFolder = if ($Candidate) { 'Arena-Exploration-v6-Test' } else { 'Arena-Lab' }
	@"
[application]
config/custom_user_dir_name="$userFolder"

[arena]
lab=true
keep_discoveries=$($Candidate.IsPresent.ToString().ToLowerInvariant())
"@ | Set-Content -LiteralPath "$out/override.cfg" -Encoding utf8NoBOM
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
if ($Candidate) {
	$extras = (New-Item -ItemType Directory -Path "$out/Essais facultatifs").FullName
	'@start "" "%~dp0..\Arena.exe" -- --sample draft --hero rodeur --screen loot' | Set-Content -LiteralPath "$extras/Appat - Silence.cmd" -Encoding ascii
	'@start "" "%~dp0..\Arena.exe" -- --sample draft --hero bretteur --screen loot' | Set-Content -LiteralPath "$extras/Etau - Le Masque.cmd" -Encoding ascii
	@'

EXPLORATION V6   /   TEST

Lance Arena.exe pour jouer avec les outils. Les découvertes des parties ordinaires
sont conservées dans le profil séparé Arena-Exploration-v6-Test. Les essais modifiés
ou repris ne débloquent rien. La version v6 d’origine reste disponible à part.

1   Partie libre · Essaie chaque héros. Quelle offre a changé ton plan ?
2   La dernière place · Change de cinquième relique en gardant la porte et le héros.
    As-tu modifié l’ordre ou l’endroit où tu tues tes cibles ?
3   Le convoi · Change de parcours. Qui vises-tu aux combats 1 et 4 ?

Après une première partie, ouvre Essais facultatifs pour les indices et les deux
tirages préparés, ou Synergies/index.html pour comparer les combinaisons.
Les situations V6 dans F4 reprennent des parcours joués depuis le départ du menu.
'@ | Add-Content -LiteralPath "$out/LIRE AVANT DE JOUER.txt" -Encoding utf8
	@'
APRÈS UNE PREMIÈRE PARTIE   /   Indices et solutions

Les deux raccourcis jouent la première salle. Étau est la troisième carte avec
Le Masque et Appât la première avec Silence. Ces essais enregistrent un journal
local sans débloquer de découverte.

Double chasse · Tue deux ennemis marqués pendant ton tour et gagne la salle.
Détournement · Déplace un tonneau ou un Poudrier et fais une victime avec son
explosion au-delà de sa portée initiale dans le même tour. Gagne la salle.

Le convoi · Repère les deux caisses qui portent le même signe.
Pour atteindre le Dépôt, brise la caisse C3 puis gagne aux combats 2 et 5
d’une même partie. À la deuxième forge, choisis le Dépôt avec D, confirme
avec Espace. Si tu as laissé passer le Poudrier, il accompagne le Fourgon.

HUIT SITUATIONS V6   /   F4 → Situations → Rejouer

Chaque reprise démarre une partie assistée. Reprends le même exemple pour
comparer deux choix. A1 est en haut à gauche. D5 est la quatrième colonne
et la cinquième ligne. Une case seule indique un déplacement.

Un pas avant la fin · Termine ton tour en C5. Recommence en allant en D5 avant
de terminer. Pour jouer depuis le début du combat, ouvre Étau et Runes.

Avant de prendre Élan · Passe la boutique ou achète la première relique.
Essaie Étau D4 puis Bourrade D6 dans chaque cas. Avec Élan, essaie aussi
Bourrade D6, Javelot D3, déplacement E7 puis Étau E3. Compare tes PV.

Guet · Compare Pétard C5, déplacement B5, Entaille B4 avec déplacement C7,
Pétard C4, déplacement C4, Entaille B4. Inspecte la caisse en C3 avec F3
juste après Pétard. Dans Filet, cherche comment atteindre la seconde caisse
en touchant le Poudrier. Essaie E7, Pétard E5, Éclat E3, F6, Entaille F5.

Quatre reliques et Cinquième relique · Essaie Harpon D2 puis Hallali D4
dans les deux situations. Dans Trophée, sur l’autre porte, tente D5,
Harpon B5, E4, Hallali C5, Bourrade D4 puis Javelot F5.
'@ | Set-Content -LiteralPath "$extras/Indices et solutions.txt" -Encoding utf8
	dotnet run --project "$RepoRoot/tools/synergy" -c Release -- run "$RepoRoot/tools/synergy/v6.json" "$out/Synergies"
	if ($LASTEXITCODE) { throw 'Candidate analysis failed.' }
}
if ($Zip) { Compress-Archive -Path (Join-Path $out '*') -DestinationPath $Zip }
