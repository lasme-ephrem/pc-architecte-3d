# Desinstalle PC Architecte : le dossier du jeu, ses raccourcis et son entree dans Windows.
# Les sauvegardes (montages, etoiles, reglages) restent dans %USERPROFILE%\AppData\LocalLow\PC Architecte :
# une reinstallation les retrouve.
param(
    [string]$Cible = $PSScriptRoot,
    [switch]$Silencieux,
    [switch]$Essai     # ne touche ni aux raccourcis ni a l'entree Windows
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Windows.Forms

# La liste provient de l'installation. Aucun effacement du dossier entier.
$racine = (Resolve-Path -LiteralPath $Cible).Path.TrimEnd('\')
$liste = Join-Path $racine "fichiers-pc-architecte.txt"
if (-not (Test-Path -LiteralPath $liste -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $racine "PC Architecte.exe") -PathType Leaf) -or
    (Get-Item -LiteralPath $racine).LinkType -or (Get-Item -LiteralPath $liste).LinkType) {
    throw "Installation de PC Architecte introuvable."
}
$fichiers = foreach ($relatif in Get-Content -LiteralPath $liste -Encoding UTF8) {
    if ([string]::IsNullOrWhiteSpace($relatif) -or [IO.Path]::IsPathRooted($relatif) -or $relatif -match '(^|[\\/])\.\.([\\/]|$)|:') {
        throw "Chemin de désinstallation invalide."
    }
    $chemin = [IO.Path]::GetFullPath((Join-Path $racine $relatif))
    if (-not $chemin.StartsWith($racine + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Chemin hors du jeu." }
    $d = $chemin
    while ($d -ne $racine) {
        if ((Test-Path -LiteralPath $d) -and (Get-Item -LiteralPath $d -Force).LinkType) { throw "Lien inattendu dans le jeu." }
        $d = Split-Path -LiteralPath $d
    }
    $chemin
}

if (-not $Silencieux -and -not $Essai) {
    $reponse = [System.Windows.Forms.MessageBox]::Show("Désinstaller PC Architecte ?`n`nTes montages et ta progression sont gardés : une réinstallation les retrouvera.", "PC Architecte", "YesNo", "Question")
    if ($reponse -ne "Yes") { exit 0 }
}
if (Get-Process -Name "PC Architecte" -ErrorAction SilentlyContinue) {
    if (-not $Silencieux -and -not $Essai) { [System.Windows.Forms.MessageBox]::Show("Ferme d'abord PC Architecte.", "PC Architecte", "OK", "Warning") | Out-Null }
    exit 1
}

if (-not $Essai) {
    foreach ($dossier in @([Environment]::GetFolderPath("Programs"), [Environment]::GetFolderPath("Desktop"))) {
        $lien = Join-Path $dossier "PC Architecte.lnk"
        if (Test-Path $lien) { Remove-Item -LiteralPath $lien -Force }
    }
    $cle = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PCArchitecte"
    if (Test-Path $cle) { Remove-Item -LiteralPath $cle -Force }
}
$dossiers = [System.Collections.Generic.HashSet[string]]::new()
foreach ($chemin in $fichiers) {
    if (Test-Path -LiteralPath $chemin -PathType Leaf) { Remove-Item -LiteralPath $chemin -Force }
    $d = Split-Path -LiteralPath $chemin
    while ($d -ne $racine) {
        $null = $dossiers.Add($d)
        $d = Split-Path -LiteralPath $d
    }
}
$null = $dossiers.Add($racine)
foreach ($d in ($dossiers | Sort-Object Length -Descending)) {
    if ([IO.Directory]::Exists($d) -and [IO.Directory]::GetFileSystemEntries($d).Length -eq 0) {
        [IO.Directory]::Delete($d, $false)
    }
}

if (-not $Silencieux -and -not $Essai) { [System.Windows.Forms.MessageBox]::Show("PC Architecte est désinstallé.", "PC Architecte", "OK", "Information") | Out-Null }
Write-Output "Désinstallé de $Cible"
