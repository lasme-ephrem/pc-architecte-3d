# Fabrique « Build\Installer PC Architecte.exe » a partir du jeu construit dans « Build\PC Architecte ».
# Utilise le compilateur C# fourni avec Windows (.NET Framework 4) : rien a telecharger.
# L'installateur contient le jeu, porte l'icone du jeu, et n'a pas besoin de droits d'administrateur.
#
# Usage (depuis la racine du projet, apres « PC Architecte > Construire pour Windows » dans Unity) :
#   powershell -ExecutionPolicy Bypass -File Outils\installateur\creer_installateur.ps1

$ErrorActionPreference = "Stop"
$racine = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$jeu = Join-Path $racine "Build\PC Architecte"
$sortie = Join-Path $racine "Build\Installer PC Architecte.exe"
$nomAtelier = "pcarchitecte-installateur-" + [Guid]::NewGuid().ToString("N")
$atelier = Join-Path $env:TEMP $nomAtelier
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path (Join-Path $jeu "PC Architecte.exe"))) { throw "Construis d'abord le jeu (Build\PC Architecte\PC Architecte.exe introuvable)." }
if (-not (Test-Path $csc)) { throw "Compilateur C# de Windows introuvable : $csc" }
$version = (Select-String -Path (Join-Path $racine "ProjectSettings\ProjectSettings.asset") -Pattern "^  bundleVersion: (.+)" -CaseSensitive).Matches[0].Groups[1].Value.Trim()

New-Item -ItemType Directory -Path $atelier | Out-Null

# Le jeu, sans les fichiers de debogage qui ne doivent pas etre distribues.
$fichiers = Get-ChildItem -LiteralPath $jeu | Where-Object { $_.Name -notmatch "DoNotShip|DontShipItWithYourGame" }
Compress-Archive -Path $fichiers.FullName -DestinationPath (Join-Path $atelier "jeu.zip") -CompressionLevel Optimal
Set-Content -Path (Join-Path $atelier "version.txt") -Value $version -Encoding ASCII

# Icone de l'installateur : celle du jeu (Assets\Resources\Icone.png), rangee dans un fichier .ico.
Add-Type -AssemblyName System.Drawing
$png = [System.Drawing.Image]::FromFile((Join-Path $racine "Assets\Resources\Icone.png"))
$petite = New-Object System.Drawing.Bitmap $png, 256, 256
$flux = New-Object System.IO.MemoryStream
$petite.Save($flux, [System.Drawing.Imaging.ImageFormat]::Png)
$octets = $flux.ToArray()
$ico = New-Object System.IO.BinaryWriter([System.IO.File]::Create((Join-Path $atelier "icone.ico")))
$ico.Write([UInt16]0); $ico.Write([UInt16]1); $ico.Write([UInt16]1)
$ico.Write([Byte]0); $ico.Write([Byte]0); $ico.Write([Byte]0); $ico.Write([Byte]0)
$ico.Write([UInt16]1); $ico.Write([UInt16]32); $ico.Write([UInt32]$octets.Length); $ico.Write([UInt32]22)
$ico.Write($octets)
$ico.Close(); $petite.Dispose(); $png.Dispose()

if (Test-Path $sortie) { Remove-Item -Force $sortie }
$version4 = if ($version -match '^\d+\.\d+\.\d+$') { "$version.0" } else { "5.0.0.0" }
$manifesteSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot "installateur.manifest") -Raw -Encoding UTF8
$manifesteMaj = $manifesteSource -replace 'assemblyIdentity version="[^"]+"', "assemblyIdentity version=`"$version4`""
$manifesteChemin = Join-Path $atelier "installateur.manifest"
[System.IO.File]::WriteAllText($manifesteChemin, $manifesteMaj, (New-Object System.Text.UTF8Encoding($false)))

$infosChemin = Join-Path $atelier "AssemblyInfo.cs"
$infosCode = @"
using System.Reflection;
[assembly: AssemblyTitle("Installateur PC Architecte")]
[assembly: AssemblyDescription("Installateur et mise a jour automatique de PC Architecte")]
[assembly: AssemblyCompany("PC Architecte")]
[assembly: AssemblyProduct("PC Architecte")]
[assembly: AssemblyVersion("$version4")]
[assembly: AssemblyFileVersion("$version4")]
"@
[System.IO.File]::WriteAllText($infosChemin, $infosCode, (New-Object System.Text.UTF8Encoding($false)))

$arguments = @(
    "/nologo", "/target:winexe", "/optimize+", "/platform:anycpu",
    "/out:$sortie",
    "/win32icon:$(Join-Path $atelier 'icone.ico')",
    "/win32manifest:$manifesteChemin",
    "/reference:System.IO.Compression.dll", "/reference:System.IO.Compression.FileSystem.dll",
    "/reference:System.Windows.Forms.dll", "/reference:System.Drawing.dll",
    "/resource:$(Join-Path $atelier 'jeu.zip'),jeu.zip",
    "/resource:$(Join-Path $atelier 'version.txt'),version.txt",
    "/resource:$(Join-Path $PSScriptRoot 'desinstaller.ps1'),desinstaller.ps1",
    $infosChemin,
    (Join-Path $PSScriptRoot "Installateur.cs")
)
& $csc $arguments
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $sortie)) { throw "La compilation de l'installateur a échoué." }
$temporaire = (Resolve-Path -LiteralPath $atelier).Path
if ($temporaire -eq (Join-Path (Resolve-Path -LiteralPath $env:TEMP).Path $nomAtelier) -and -not (Get-Item -LiteralPath $temporaire).LinkType) {
    Remove-Item -LiteralPath $temporaire -Recurse -Force
}
$mo = [math]::Round((Get-Item $sortie).Length / 1MB)
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $sortie).Hash.ToLowerInvariant()
$fichierHash = $sortie + ".sha256"
Set-Content -Path $fichierHash -Value "$hash  Installer PC Architecte.exe" -Encoding ASCII
Write-Output "Installateur fabriqué : $sortie ($mo Mo, version $version, SHA-256 : $hash)"
