-- ============================================================================
-- PROYECTO: NEXUS
-- SCRIPT 07: CUENTA DE SQL SERVER PARA UN JUGADOR O EDITOR
--
-- Usa variables de sqlcmd, que también pueden definirse como variables de entorno
-- (así la contraseña no aparece en la línea de comandos):
--   NEXUS_USUARIO   letras, números y guion bajo
--   NEXUS_CLAVE     contraseña (una comilla simple se escribe duplicada)
--   NEXUS_ROL       nexus_app o nexus_editor
--
-- Usar deploy/linux/create_player.sh o database/create_player.ps1, que validan
-- los valores antes de llamar a este script. Si la cuenta existe, cambia su clave.
-- ============================================================================

USE [master];
GO

IF SUSER_ID(N'$(NEXUS_USUARIO)') IS NULL
    CREATE LOGIN [$(NEXUS_USUARIO)] WITH PASSWORD = N'$(NEXUS_CLAVE)', CHECK_POLICY = ON, DEFAULT_DATABASE = [NexusDB];
ELSE
    ALTER LOGIN [$(NEXUS_USUARIO)] WITH PASSWORD = N'$(NEXUS_CLAVE)';
GO

USE [NexusDB];
GO

IF DATABASE_PRINCIPAL_ID(N'$(NEXUS_USUARIO)') IS NULL
    CREATE USER [$(NEXUS_USUARIO)] FOR LOGIN [$(NEXUS_USUARIO)];

ALTER ROLE [$(NEXUS_ROL)] ADD MEMBER [$(NEXUS_USUARIO)];
GO

PRINT 'NEXUS-SQL: Cuenta $(NEXUS_USUARIO) lista con el rol $(NEXUS_ROL).';
GO
