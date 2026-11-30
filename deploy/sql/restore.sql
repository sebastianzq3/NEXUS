-- ============================================================================
-- RESTAURA NexusDB DESDE UNA COPIA. ¡REEMPLAZA LA BASE ACTUAL!
-- Variable de sqlcmd (o de entorno):
--   NEXUS_COPIA   ruta del archivo .bak EN EL SERVIDOR
-- ============================================================================
SET NOCOUNT ON;
DECLARE @ruta NVARCHAR(400) = N'$(NEXUS_COPIA)';

-- Falla aquí, sin tocar nada, si la copia está dañada.
RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM;

IF DB_ID(N'NexusDB') IS NOT NULL
    ALTER DATABASE [NexusDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

BEGIN TRY
    RESTORE DATABASE [NexusDB] FROM DISK = @ruta WITH REPLACE, CHECKSUM;
END TRY
BEGIN CATCH
    IF DB_ID(N'NexusDB') IS NOT NULL AND DATABASEPROPERTYEX(N'NexusDB', 'Status') = N'ONLINE'
        ALTER DATABASE [NexusDB] SET MULTI_USER;
    THROW;
END CATCH;

ALTER DATABASE [NexusDB] SET MULTI_USER;
PRINT N'NEXUS-SQL: NexusDB restaurada.';
GO
