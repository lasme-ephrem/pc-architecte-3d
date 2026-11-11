# Desinstalle PC Architecte : le dossier du jeu, ses raccourcis et son entree dans Windows.
# Les sauvegardes (montages, etoiles, reglages) restent dans %USERPROFILE%\AppData\LocalLow\PC Architecte :
# une reinstallation les retrouve.
param(
    [string]$Cible = (Split-Path -Parent $MyInvocation.MyCommand.Path),
    [switch]$Silencieux,
    [switch]$Essai     # ne touche ni aux raccourcis ni a l'entree Windows
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Windows.Forms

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
        if (Test-Path $lien) { Remove-Item -Force $lien }
    }
    $cle = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PCArchitecte"
    if (Test-Path $cle) { Remove-Item -Recurse -Force $cle }
}
# On ne supprime qu'un dossier qui contient bien le jeu.
if (Test-Path (Join-Path $Cible "PC Architecte.exe")) { Remove-Item -Recurse -Force $Cible }

if (-not $Silencieux -and -not $Essai) { [System.Windows.Forms.MessageBox]::Show("PC Architecte est désinstallé.", "PC Architecte", "OK", "Information") | Out-Null }
Write-Output "Désinstallé de $Cible"
