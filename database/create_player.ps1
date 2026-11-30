<#
.SYNOPSIS
    Crea (o actualiza) la cuenta de SQL Server de un jugador de NEXUS.
.DESCRIPTION
    Pide la contraseña sin mostrarla y ejecuta 07_create_player.sql con la cuenta
    de Windows actual, que debe poder crear inicios de sesión.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\database\create_player.ps1 -Usuario ana
    powershell -ExecutionPolicy Bypass -File .\database\create_player.ps1 -Usuario profe -Rol nexus_editor
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]{2,59}$')]
    [string]$Usuario,

    [ValidateSet('nexus_app', 'nexus_editor')]
    [string]$Rol = 'nexus_app',

    [string]$ServerInstance = '.\SQLEXPRESS'
)

$segura = Read-Host -Prompt "Contraseña para '$Usuario'" -AsSecureString
$clave = [System.Net.NetworkCredential]::new('', $segura).Password
if ($clave.Length -lt 10) { throw 'La contraseña debe tener al menos 10 caracteres.' }

try {
    $env:NEXUS_USUARIO = $Usuario
    $env:NEXUS_CLAVE = $clave.Replace("'", "''")
    $env:NEXUS_ROL = $Rol

    & sqlcmd -S $ServerInstance -E -C -b -I -f 65001 -i (Join-Path $PSScriptRoot '07_create_player.sql')
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd terminó con el código $LASTEXITCODE." }
}
finally {
    Remove-Item Env:NEXUS_USUARIO, Env:NEXUS_CLAVE, Env:NEXUS_ROL -ErrorAction SilentlyContinue
}
