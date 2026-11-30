<#
.SYNOPSIS
    Copia de seguridad de NexusDB en un SQL Server sobre Windows y, opcionalmente,
    comprobación de que se puede restaurar.
.PARAMETER Carpeta
    Carpeta del SERVIDOR donde escribir. Por defecto, la de copias de la instancia
    (el servicio de SQL Server debe poder escribir en ella).
.PARAMETER Comprobar
    Restaura la copia en NexusDB_Verificacion, cuenta sus datos y la elimina.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\deploy\windows\backup.ps1 -Comprobar
#>
param(
    [string]$ServerInstance = '.\SQLEXPRESS',
    [string]$Carpeta,
    [switch]$Comprobar
)

$sql = Join-Path (Split-Path -Parent $PSScriptRoot) 'sql'

function Invoke-NexusSql([string]$archivo) {
    & sqlcmd -S $ServerInstance -E -C -b -I -f 65001 -i (Join-Path $sql $archivo)
    if ($LASTEXITCODE -ne 0) { throw "$archivo terminó con el código $LASTEXITCODE." }
}

if (-not $Carpeta) {
    $Carpeta = (& sqlcmd -S $ServerInstance -E -C -b -h -1 -W -Q "SET NOCOUNT ON; SELECT CONVERT(NVARCHAR(400), SERVERPROPERTY('InstanceDefaultBackupPath'))" | Select-Object -First 1)
    if ($LASTEXITCODE -ne 0 -or -not $Carpeta) { throw 'No se pudo obtener la carpeta de copias de la instancia.' }
}
if ($Carpeta.Contains("'")) { throw 'La ruta no puede contener comillas.' }

try {
    $env:NEXUS_COPIA = Join-Path $Carpeta.Trim() ("NexusDB_{0:yyyyMMdd_HHmmss}.bak" -f (Get-Date))
    Invoke-NexusSql 'backup.sql'
    if ($Comprobar) { Invoke-NexusSql 'restore_test.sql' }
}
finally {
    Remove-Item Env:NEXUS_COPIA -ErrorAction SilentlyContinue
}
