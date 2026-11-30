-- ============================================================================
-- PROYECTO: NEXUS
-- BORRADO COMPLETO DE LAS TABLAS (SOLO DESARROLLO)
--
-- ¡ELIMINA TODAS LAS PARTIDAS, PREGUNTAS E HISTORIAL! No forma parte del
-- despliegue. Después hay que ejecutar run_scripts.ps1 para recrear las tablas.
-- ============================================================================

USE [NexusDB];
GO

DROP TABLE IF EXISTS dbo.T_Historial_Incursiones;
DROP TABLE IF EXISTS dbo.T_Observaciones;
DROP TABLE IF EXISTS dbo.T_Inventarios;
DROP TABLE IF EXISTS dbo.T_Partidas_Activas;
DROP TABLE IF EXISTS dbo.T_Jugadores;
DROP TABLE IF EXISTS dbo.T_Preguntas_CSharp;
DROP TABLE IF EXISTS dbo.T_Version_Esquema;
GO

PRINT 'NEXUS-SQL: Tablas eliminadas.';
GO
