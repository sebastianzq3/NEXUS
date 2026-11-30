-- ============================================================================
-- PROYECTO: NEXUS
-- SCRIPT 06: ROLES CON PERMISOS MÍNIMOS (se puede ejecutar varias veces)
--
--   nexus_app     Jugar: solo ejecuta los procedimientos del juego.
--   nexus_editor  Además, administrar las preguntas de C#.
--
-- Ninguno tiene permisos directos sobre las tablas. Las cuentas de los jugadores
-- se crean con 07_create_player.sql.
-- ============================================================================

USE [NexusDB];
GO

IF DATABASE_PRINCIPAL_ID(N'nexus_app') IS NULL CREATE ROLE nexus_app;
IF DATABASE_PRINCIPAL_ID(N'nexus_editor') IS NULL CREATE ROLE nexus_editor;
GO

GRANT EXECUTE ON dbo.sp_VersionEsquema         TO nexus_app;
GRANT EXECUTE ON dbo.sp_ListarPerfiles         TO nexus_app;
GRANT EXECUTE ON dbo.sp_CargarPartidaPorNombre TO nexus_app;
GRANT EXECUTE ON dbo.sp_GuardarPartida         TO nexus_app;
GRANT EXECUTE ON dbo.sp_EliminarPerfil         TO nexus_app;
GRANT EXECUTE ON dbo.sp_ObtenerPreguntasCSharp TO nexus_app;

GRANT EXECUTE ON dbo.sp_AdminListarPreguntas       TO nexus_editor;
GRANT EXECUTE ON dbo.sp_AdminGuardarPregunta       TO nexus_editor;
GRANT EXECUTE ON dbo.sp_AdminCambiarEstadoPregunta TO nexus_editor;
GO

-- Quien edita preguntas también puede jugar.
IF IS_ROLEMEMBER(N'nexus_app', N'nexus_editor') = 0
    ALTER ROLE nexus_app ADD MEMBER nexus_editor;
GO

PRINT 'NEXUS-SQL: Roles nexus_app y nexus_editor configurados.';
GO
