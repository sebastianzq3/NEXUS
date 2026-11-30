<#
.SYNOPSIS
    Crea o actualiza la base de datos NexusDB en Microsoft SQL Server.
.DESCRIPTION
    Ejecuta en orden los scripts del proyecto con la cuenta de Windows actual.
    No elimina datos: se puede repetir para actualizar una instalación existente.
.PARAMETER ServerInstance
    Nombre o instancia del servidor SQL Server (por defecto: .\SQLEXPRESS).
.PARAMETER Reset
    BORRA todas las tablas antes de crearlas (solo desarrollo). Pide confirmación.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1
    powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1 -ServerInstance "localhost"
#>

param(
    [string]$ServerInstance = ".\SQLEXPRESS",
    [switch]$Reset
)

Write-Host "==========================================================================" -ForegroundColor Cyan
Write-Host "  NEXUS - DESPLIEGUE DE BASE DE DATOS SQL SERVER" -ForegroundColor Cyan
Write-Host "==========================================================================" -ForegroundColor Cyan
Write-Host "Servidor destino : $ServerInstance" -ForegroundColor Yellow
Write-Host ""

$archivosSql = @(
    "01_create_database.sql",
    "02_create_tables.sql",
    "03_stored_procedures.sql",
    "04_seed_questions.sql",
    "06_security.sql"
)

if ($Reset) {
    $respuesta = Read-Host "Se BORRARAN todas las partidas de NexusDB en $ServerInstance. Escribe BORRAR para continuar"
    if ($respuesta -cne "BORRAR") {
        Write-Host "Operación cancelada." -ForegroundColor Yellow
        exit 1
    }
    $archivosSql = @("01_create_database.sql", "reset_database.sql") + $archivosSql[1..($archivosSql.Count - 1)]
}

foreach ($archivo in $archivosSql) {
    $ruta = Join-Path $PSScriptRoot $archivo
    if (-not (Test-Path $ruta)) {
        Write-Host "✖ No se encontró el archivo: $ruta" -ForegroundColor Red
        exit 1
    }

    Write-Host "► Ejecutando [$archivo]..." -ForegroundColor Green
    # -b detiene ante el primer error; -I activa QUOTED_IDENTIFIER; -f 65001 lee UTF-8.
    & sqlcmd -S $ServerInstance -E -C -b -I -f 65001 -i $ruta
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✖ Error al ejecutar $archivo (código $LASTEXITCODE)." -ForegroundColor Red
        exit 1
    }
}

Write-Host ""
Write-Host "✔ Base de datos NexusDB lista." -ForegroundColor Green
Write-Host "  Cadena de conexión para este equipo:" -ForegroundColor Gray
Write-Host "  Server=$ServerInstance;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;" -ForegroundColor White
Write-Host "==========================================================================" -ForegroundColor Cyan
