<#
.SYNOPSIS
    Prueba, publica NEXUS (autónomo, win-x64) y genera el instalador.
.PARAMETER SinPruebas
    No ejecuta las pruebas antes de publicar.
.PARAMETER SinInstalador
    Solo genera la carpeta publicada.
.PARAMETER ReleaseTag
    Etiqueta de GitHub Release (p. ej. v1.0.0-rc.1). Activa el aviso de actualizaciones del juego.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\src\scripts\publish.ps1
#>
param(
    [switch]$SinPruebas,
    [switch]$SinInstalador,
    [string]$ReleaseTag
)

$ErrorActionPreference = "Stop"

$RootDir    = Split-Path -Parent $PSScriptRoot
$CsprojPath = Join-Path $RootDir "NEXUS.UI\NEXUS.UI.csproj"
$OutputDir  = Join-Path $RootDir "publish\win-x64"

Write-Host "==============================================" -ForegroundColor Cyan
Write-Host "  PUBLICACION SELF-CONTAINED DE NEXUS (win-x64)" -ForegroundColor Cyan
Write-Host "==============================================" -ForegroundColor Cyan

if (-not (Test-Path $CsprojPath)) {
    throw "No se encontro el proyecto en: $CsprojPath"
}

if (-not $SinPruebas) {
    Write-Host "Ejecutando las pruebas automatizadas..." -ForegroundColor Yellow
    dotnet run --project (Join-Path (Split-Path -Parent $RootDir) "tests\NEXUS.Tests") -c Release
    if ($LASTEXITCODE -ne 0) { throw "Las pruebas fallaron: no se publica." }
}

if (Test-Path $OutputDir) {
    Write-Host "[1/3] Limpiando publicacion anterior..." -ForegroundColor Yellow
    Remove-Item -Recurse -Force $OutputDir
}

Write-Host "[2/3] Ejecutando dotnet publish (Release, win-x64, self-contained, ReadyToRun)..." -ForegroundColor Yellow
dotnet publish $CsprojPath `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishReadyToRun=true `
    -p:ReleaseTag=$ReleaseTag `
    -o $OutputDir

if ($LASTEXITCODE -ne 0) {
    throw "Error al ejecutar dotnet publish."
}

Write-Host "[3/3] Verificando ejecutable y carpeta Assets..." -ForegroundColor Yellow
$ExePath    = Join-Path $OutputDir "NEXUS.exe"
$AssetsDir  = Join-Path $OutputDir "Assets"
$Requeridos = @("nexus_icon.ico", "nexus_icon.png", "nexus_logo.png")

if (-not (Test-Path $ExePath)) {
    throw "No se genero NEXUS.exe en $OutputDir. Verifica <AssemblyName>NEXUS</AssemblyName> en NEXUS.UI.csproj."
}

if (-not (Test-Path $AssetsDir)) {
    throw "Falta la carpeta Assets en $OutputDir."
}

foreach ($archivo in $Requeridos) {
    $ruta = Join-Path $AssetsDir $archivo
    if (-not (Test-Path $ruta)) {
        Write-Warning "No se encontro el asset esperado: $ruta"
    } else {
        Write-Host "  [OK] Assets\$archivo" -ForegroundColor Green
    }
}

Write-Host "`nPublicacion completada exitosamente en: $OutputDir" -ForegroundColor Green

if (-not $SinInstalador) {
    $iscc = @(
        "$env:ProgramFiles\Inno Setup 7\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1

    if (-not $iscc) {
        Write-Warning "No se encontro Inno Setup: instalalo para generar el instalador."
        return
    }

    $iss = Join-Path $RootDir "installer\NEXUS_Setup.iss"
    & $iscc /Qp $iss
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup termino con el codigo $LASTEXITCODE." }

    $version = [regex]::Match((Get-Content $iss -Raw), '#define MyAppVersion "([^"]+)"').Groups[1].Value
    $instalador = Join-Path $RootDir "installer\output\NEXUS_Setup_v$version.exe"
    $huella = (Get-FileHash -Algorithm SHA256 $instalador).Hash
    Write-Host "Instalador : $instalador" -ForegroundColor Green
    Write-Host "SHA-256    : $huella"
}