-- ============================================================================
-- Comprobación posterior al despliegue. Termina con error si algo falta.
-- ============================================================================
SET NOCOUNT ON;
USE [NexusDB];

DECLARE @fallos INT = 0;
DECLARE @r TABLE (Comprobacion NVARCHAR(60), Resultado NVARCHAR(10));

INSERT @r SELECT N'Esquema versión 2',
    CASE WHEN EXISTS (SELECT 1 FROM dbo.T_Version_Esquema WHERE Version = 2) THEN N'OK' ELSE N'FALLA' END;
INSERT @r SELECT N'Nueve procedimientos',
    CASE WHEN (SELECT COUNT(*) FROM sys.procedures WHERE name LIKE N'sp[_]%') >= 9 THEN N'OK' ELSE N'FALLA' END;
INSERT @r SELECT N'Al menos 28 preguntas',
    CASE WHEN (SELECT COUNT(*) FROM dbo.T_Preguntas_CSharp) >= 28 THEN N'OK' ELSE N'FALLA' END;
INSERT @r SELECT N'Tildes legibles',
    CASE WHEN EXISTS (SELECT 1 FROM dbo.T_Preguntas_CSharp WHERE PK_PreguntaId = 1
                      AND Categoria COLLATE Latin1_General_BIN2 = N'Sintaxis y Tipos de Datos'
                      AND Dificultad COLLATE Latin1_General_BIN2 = N'B' + NCHAR(225) + N'sico')
         THEN N'OK' ELSE N'FALLA' END;
INSERT @r SELECT N'Roles nexus_app y nexus_editor',
    CASE WHEN DATABASE_PRINCIPAL_ID(N'nexus_app') IS NOT NULL AND DATABASE_PRINCIPAL_ID(N'nexus_editor') IS NOT NULL
         THEN N'OK' ELSE N'FALLA' END;
INSERT @r SELECT N'Jugadores sin permisos sobre tablas',
    CASE WHEN NOT EXISTS (SELECT 1 FROM sys.database_permissions p
                          JOIN sys.tables t ON t.object_id = p.major_id
                          WHERE p.grantee_principal_id IN (DATABASE_PRINCIPAL_ID(N'nexus_app'), DATABASE_PRINCIPAL_ID(N'nexus_editor'))
                            AND p.state IN ('G', 'W'))
         THEN N'OK' ELSE N'FALLA' END;

SELECT Comprobacion, Resultado FROM @r;
SELECT @fallos = COUNT(*) FROM @r WHERE Resultado <> N'OK';
IF @fallos > 0 THROW 50020, N'Hay comprobaciones fallidas.', 1;
GO
