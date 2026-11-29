<#
.SYNOPSIS
  Lance FilmReco en mode dev : l'API (.NET) et le front (Vite) dans deux terminaux, puis le navigateur.
  Le mode dev n'a pas besoin de Docker (la base est un simple fichier SQLite).
  -Docker démarre aussi Docker Desktop s'il ne tourne pas (utile plus tard pour docker compose).

.EXAMPLE
  .\start.ps1           # API + front
  .\start.ps1 -Docker   # démarre aussi Docker Desktop
#>
param(
    [switch]$Docker
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$backend = Join-Path $root 'backend'
$frontend = Join-Path $root 'frontend'
$frontUrl = 'http://localhost:5173'

function Write-Step($message) { Write-Host "==> $message" -ForegroundColor Cyan }

function Test-Docker {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { return $false }
    # Windows PowerShell 5.1 transforme la sortie d'erreur d'un exécutable en exception sous 'Stop'.
    $ErrorActionPreference = 'Continue'
    docker info *> $null
    return $LASTEXITCODE -eq 0
}

# --- 1. Docker ---------------------------------------------------------------
if ($Docker) {
    if (Test-Docker) {
        Write-Step 'Docker tourne déjà.'
    }
    else {
        $dockerDesktop = Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'
        if (-not (Test-Path $dockerDesktop)) {
            Write-Warning "Docker Desktop introuvable ($dockerDesktop). On continue sans."
        }
        else {
            Write-Step 'Démarrage de Docker Desktop...'
            Start-Process $dockerDesktop
            $deadline = (Get-Date).AddMinutes(3)
            while (-not (Test-Docker)) {
                if ((Get-Date) -gt $deadline) {
                    Write-Warning 'Docker ne répond toujours pas après 3 minutes. On continue sans.'
                    break
                }
                Start-Sleep -Seconds 3
                Write-Host '.' -NoNewline
            }
            Write-Host ''
            if (Test-Docker) { Write-Step 'Docker est prêt.' }
        }
    }
}

# --- 2. Prérequis --------------------------------------------------------------
foreach ($tool in 'dotnet', 'npm') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "$tool est introuvable dans le PATH. Installez-le puis relancez le script."
    }
}

# --- 3. Les deux terminaux ---------------------------------------------------
# Les commandes restent ouvertes (-NoExit) pour voir les logs et les erreurs.
$apiCommand = "`$Host.UI.RawUI.WindowTitle = 'FilmReco API'; Set-Location '$backend'; dotnet run --project src/FilmReco.Api"
$webCommand = "`$Host.UI.RawUI.WindowTitle = 'FilmReco Front'; Set-Location '$frontend'; if (-not (Test-Path node_modules)) { npm install }; npm run dev"

$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }

if (Get-Command wt -ErrorAction SilentlyContinue) {
    Write-Step 'Ouverture de Windows Terminal (deux onglets : API et Front)...'
    $apiEncoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($apiCommand))
    $webEncoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($webCommand))
    # Une seule chaîne d'arguments : Start-Process ne met pas de guillemets autour des titres avec espaces.
    $wtArgs = "new-tab --title `"FilmReco API`" $shell -NoExit -EncodedCommand $apiEncoded ; " +
              "new-tab --title `"FilmReco Front`" $shell -NoExit -EncodedCommand $webEncoded"
    Start-Process wt -ArgumentList $wtArgs
}
else {
    Write-Step 'Ouverture de deux fenêtres PowerShell (API et Front)...'
    Start-Process $shell -ArgumentList '-NoExit', '-Command', $apiCommand
    Start-Process $shell -ArgumentList '-NoExit', '-Command', $webCommand
}

# --- 4. Navigateur -------------------------------------------------------------
Write-Step "Attente du front sur $frontUrl..."
$deadline = (Get-Date).AddMinutes(2)
while ((Get-Date) -lt $deadline) {
    try {
        Invoke-WebRequest $frontUrl -UseBasicParsing -TimeoutSec 2 | Out-Null
        Start-Process $frontUrl
        Write-Step 'FilmReco est lancé. Fermez les deux terminaux pour tout arrêter.'
        exit 0
    }
    catch { Start-Sleep -Seconds 2 }
}
Write-Warning "Le front ne répond pas encore : regardez l'onglet « FilmReco Front », puis ouvrez $frontUrl."
