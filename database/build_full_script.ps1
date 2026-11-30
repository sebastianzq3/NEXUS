<#
.SYNOPSIS
    Genera 05_full_deployment.sql uniendo los demás scripts.
.DESCRIPTION
    El script completo sirve para ejecutarlo en SQL Server Management Studio.
    No se edita a mano: se regenera después de cambiar 01, 02, 03, 04 o 06.
#>
$partes = '01_create_database.sql', '02_create_tables.sql', '03_stored_procedures.sql', '04_seed_questions.sql', '06_security.sql'

$cabecera = @"
-- ============================================================================
-- PROYECTO: NEXUS - SISTEMA DE SIMULACIÓN Y GESTIÓN MULTIVERSAL
-- ASIGNATURA: PROGRAMACIÓN II - UNIFRANZ COCHABAMBA
-- AUTOR: SEBASTIÁN ZUBIETA QUIROGA
-- SCRIPT 05: DESPLIEGUE COMPLETO (GENERADO POR build_full_script.ps1)
-- Crea o actualiza NexusDB en una sola ejecución sin eliminar datos.
-- ============================================================================

"@

$utf8 = New-Object System.Text.UTF8Encoding($true)
$texto = $cabecera
foreach ($parte in $partes) {
    $contenido = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot $parte))
    $texto += "-- >>> $parte`r`n" + $contenido.TrimEnd() + "`r`n`r`n"
}
$texto = $texto -replace "`r?`n", "`r`n"
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot '05_full_deployment.sql'), $texto, $utf8)
Write-Host "05_full_deployment.sql generado."
