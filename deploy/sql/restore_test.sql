-- ============================================================================
-- Comprueba que una copia se puede restaurar: la restaura en NexusDB_Verificacion,
-- cuenta sus datos y elimina esa base. No toca NexusDB.
-- Variable de sqlcmd (o de entorno):
--   NEXUS_COPIA   ruta del archivo .bak EN EL SERVIDOR
-- ============================================================================
SET NOCOUNT ON;
DECLARE @ruta  NVARCHAR(400) = N'$(NEXUS_COPIA)';
DECLARE @datos NVARCHAR(400) = CONCAT(CONVERT(NVARCHAR(300), SERVERPROPERTY('InstanceDefaultDataPath')), N'NexusDB_Verificacion.mdf');
DECLARE @log   NVARCHAR(400) = CONCAT(CONVERT(NVARCHAR(300), SERVERPROPERTY('InstanceDefaultLogPath')), N'NexusDB_Verificacion_log.ldf');

IF DB_ID(N'NexusDB_Verificacion') IS NOT NULL
    THROW 50010, N'Ya existe NexusDB_Verificacion; elimínala antes de repetir la comprobación.', 1;

RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM;

-- Nombres lógicos de los archivos de la copia.
DECLARE @archivos TABLE (
    LogicalName NVARCHAR(128), PhysicalName NVARCHAR(260), [Type] CHAR(1), FileGroupName NVARCHAR(128), [Size] NUMERIC(20,0),
    [MaxSize] NUMERIC(20,0), FileID BIGINT, CreateLSN NUMERIC(25,0), DropLSN NUMERIC(25,0), UniqueID UNIQUEIDENTIFIER,
    ReadOnlyLSN NUMERIC(25,0), ReadWriteLSN NUMERIC(25,0), BackupSizeInBytes BIGINT, SourceBlockSize INT, FileGroupID INT,
    LogGroupGUID UNIQUEIDENTIFIER, DifferentialBaseLSN NUMERIC(25,0), DifferentialBaseGUID UNIQUEIDENTIFIER, IsReadOnly BIT,
    IsPresent BIT, TDEThumbprint VARBINARY(32), SnapshotURL NVARCHAR(360)
);
INSERT INTO @archivos EXEC (N'RESTORE FILELISTONLY FROM DISK = N''$(NEXUS_COPIA)''');

DECLARE @nombreDatos NVARCHAR(128) = (SELECT TOP 1 LogicalName FROM @archivos WHERE [Type] = 'D');
DECLARE @nombreLog   NVARCHAR(128) = (SELECT TOP 1 LogicalName FROM @archivos WHERE [Type] = 'L');

RESTORE DATABASE [NexusDB_Verificacion] FROM DISK = @ruta
WITH CHECKSUM, MOVE @nombreDatos TO @datos, MOVE @nombreLog TO @log;

EXEC (N'SELECT
    (SELECT COUNT(*) FROM NexusDB_Verificacion.dbo.T_Jugadores)         AS Perfiles,
    (SELECT COUNT(*) FROM NexusDB_Verificacion.dbo.T_Preguntas_CSharp)  AS Preguntas,
    (SELECT MAX(Version) FROM NexusDB_Verificacion.dbo.T_Version_Esquema) AS Esquema;');

DROP DATABASE [NexusDB_Verificacion];
PRINT N'NEXUS-SQL: La copia se restauró correctamente.';
GO
