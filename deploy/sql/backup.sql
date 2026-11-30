-- ============================================================================
-- Copia de seguridad completa de NexusDB, con sumas de comprobación.
-- Variable de sqlcmd (o de entorno):
--   NEXUS_COPIA   ruta del archivo .bak EN EL SERVIDOR
-- ============================================================================
SET NOCOUNT ON;
DECLARE @ruta NVARCHAR(400) = N'$(NEXUS_COPIA)';

BACKUP DATABASE [NexusDB] TO DISK = @ruta WITH CHECKSUM, INIT, FORMAT;
PRINT CONCAT(N'NEXUS-SQL: Copia creada en ', @ruta);
GO
