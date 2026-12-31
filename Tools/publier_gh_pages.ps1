<#
  S4 — Arthur : publie Build/WebGL sur la branche gh-pages (GitHub Pages) sans versionner Build/ sur main.
    1) Unity : Versailles UXUM > S4 Build > 1. Build WebGL (Build/WebGL)
    2) depuis la racine du depot :  powershell -ExecutionPolicy Bypass -File Tools\publier_gh_pages.ps1
    3) GitHub : Settings > Pages > Source "Deploy from a branch", branche gh-pages, dossier / (root)
    -> https://alexxoxx.github.io/Versailles_UXUM/
#>
$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Build = Join-Path $Root 'Build\WebGL'
if (-not (Test-Path (Join-Path $Build 'index.html'))) { throw "Aucun build : lancez d'abord Versailles UXUM > S4 Build > 1. Build WebGL" }

function Invoke-Git {
    $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'   # git ecrit sa progression sur stderr
    try { & git @args } finally { $ErrorActionPreference = $old }
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') a echoue ($LASTEXITCODE)" }
}
# Commande git dont l'echec est attendu (branche absente...) : PowerShell 5.1 ne doit pas transformer stderr en erreur.
function Test-Git {
    $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { & git @args 2>&1 | Out-Null; return ($LASTEXITCODE -eq 0) } finally { $ErrorActionPreference = $old }
}

$Tmp = Join-Path ([IO.Path]::GetTempPath()) ("gh-pages-" + [guid]::NewGuid().ToString('N'))
Push-Location $Root
try {
    Test-Git fetch origin gh-pages | Out-Null
    if (Test-Git show-ref --quiet refs/remotes/origin/gh-pages) { Invoke-Git worktree add -B gh-pages $Tmp origin/gh-pages }
    else {
        Invoke-Git worktree add --detach $Tmp
        Push-Location $Tmp; Invoke-Git checkout --orphan gh-pages; Invoke-Git rm -rfq .; Pop-Location
    }
    Push-Location $Tmp
    try {
        Get-ChildItem -Force | Where-Object { $_.Name -ne '.git' } | Remove-Item -Recurse -Force
        Copy-Item -Path (Join-Path $Build '*') -Destination $Tmp -Recurse -Force
        New-Item -ItemType File -Name '.nojekyll' -Force | Out-Null
        Invoke-Git add -A
        if (Test-Git diff --cached --quiet) { Write-Host "Build identique a la version publiee : rien a pousser." }
        else {
            Invoke-Git commit -qm ("Publication WebGL " + (Get-Date -Format 'yyyy-MM-dd'))
            Invoke-Git push origin gh-pages
        }
    }
    finally { Pop-Location }
    Write-Host "Publie. Activez Settings > Pages > Branch : gh-pages / (root) si ce n'est pas deja fait." -ForegroundColor Green
    Write-Host "Puis testez https://alexxoxx.github.io/Versailles_UXUM/ dans Chrome et Safari."
}
finally {
    Test-Git worktree remove --force $Tmp | Out-Null
    Pop-Location
}
