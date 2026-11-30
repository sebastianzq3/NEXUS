-- ============================================================================
-- PROYECTO: NEXUS - SISTEMA DE SIMULACIÓN Y GESTIÓN MULTIVERSAL
-- ASIGNATURA: PROGRAMACIÓN II - UNIFRANZ COCHABAMBA
-- AUTOR: SEBASTIÁN ZUBIETA QUIROGA
-- SCRIPT 03: PROCEDIMIENTOS ALMACENADOS (se puede ejecutar varias veces)
--
-- La aplicación solo ejecuta procedimientos. Los de partidas trabajan únicamente
-- con los perfiles del usuario de base de datos que los llama (USER_NAME()).
-- ============================================================================

USE [NexusDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Sustituido por sp_GuardarPartida (versión 1).
DROP PROCEDURE IF EXISTS dbo.sp_GuardarPartidaCabecera;
GO

CREATE OR ALTER PROCEDURE dbo.sp_VersionEsquema
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        ISNULL(MAX(Version), 0) AS Version,
        CASE WHEN HAS_PERMS_BY_NAME(N'dbo.sp_AdminGuardarPregunta', N'OBJECT', N'EXECUTE') = 1 THEN 1 ELSE 0 END AS PuedeAdministrar
    FROM dbo.T_Version_Esquema;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ListarPerfiles
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        j.PK_JugadorId,
        j.Nombre,
        j.Edad,
        j.Nivel,
        j.Experiencia,
        ISNULL(p.VidaActual, j.VidaMax) AS VidaActual,
        j.VidaMax,
        ISNULL(p.EnergiaActual, j.EnergiaMax) AS EnergiaActual,
        j.EnergiaMax,
        ISNULL(p.NombreRealidad, N'Sector Desconocido') AS NombreRealidad,
        ISNULL(p.NivelEstabilidad, 50) AS NivelEstabilidad,
        j.UltimaSincronizacion
    FROM dbo.T_Jugadores j
    LEFT JOIN dbo.T_Partidas_Activas p ON j.PK_JugadorId = p.FK_JugadorId
    WHERE j.Propietario = USER_NAME()
    ORDER BY j.UltimaSincronizacion DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_CargarPartidaPorNombre
    @Nombre NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JugadorId INT =
        (SELECT PK_JugadorId FROM dbo.T_Jugadores WHERE Propietario = USER_NAME() AND Nombre = @Nombre);

    -- 1. Jugador, realidad y expedición
    SELECT
        j.Nombre, j.Edad, j.Nivel, j.Experiencia,
        j.VidaMax, j.EnergiaMax, j.DanoBase, j.CapacidadInventario,
        j.PuntosProficiencia, j.UpgradesInv, j.UpgradesVida, j.UpgradesEnergia,
        j.PreguntasCSharpRespondidas, j.PreguntasCSharpAcertadas,
        p.VidaActual, p.EnergiaActual, p.Fragmentos, p.Restos,
        p.NombreRealidad, p.TipoAnomalia, p.NivelEstabilidad,
        p.CoordX, p.CoordY, p.Extraida, p.Cartografiada,
        p.Mapa, p.PosX, p.PosY, p.EnExpedicion, p.ContadorPasos,
        p.TipoObjetivo, p.MetaObjetivo, p.ProgresoObjetivo, p.ObjetivoCompletado,
        p.FragmentosExpedicion, p.CombatePendiente,
        ISNULL(p.Revision, 0) AS Revision
    FROM dbo.T_Jugadores j
    LEFT JOIN dbo.T_Partidas_Activas p ON j.PK_JugadorId = p.FK_JugadorId
    WHERE j.PK_JugadorId = @JugadorId;

    -- 2. Inventario
    SELECT NombreObjeto, TipoAnomalia, Descripcion, UsosRestantes, FechaObtencion
    FROM dbo.T_Inventarios
    WHERE FK_JugadorId = @JugadorId
    ORDER BY PK_ItemId;

    -- 3. Observaciones
    SELECT TextoPista, FechaRegistro
    FROM dbo.T_Observaciones
    WHERE FK_JugadorId = @JugadorId
    ORDER BY PK_ObservacionId;

    -- 4. Historial de incursiones
    SELECT IdCliente, NombreRealidad, TipoAnomalia, Resultado, EstabilidadFinal,
           FragmentosObtenidos, FechaFin, CoordX, CoordY
    FROM dbo.T_Historial_Incursiones
    WHERE FK_JugadorId = @JugadorId
    ORDER BY FechaFin, PK_IncursionId;
END;
GO

-- Guarda la partida completa en una sola transacción.
-- @Modo:      0 actualizar un perfil existente, 1 crear, 2 crear reemplazando.
-- @Resultado: 0 guardado, 1 hay una versión más reciente, 2 no existe, 3 ya existe.
CREATE OR ALTER PROCEDURE dbo.sp_GuardarPartida
    @Nombre                 NVARCHAR(50),
    @Edad                   INT,
    @Nivel                  INT,
    @Experiencia            INT,
    @VidaMax                INT,
    @EnergiaMax             INT,
    @DanoBase               INT,
    @CapacidadInventario    INT,
    @PuntosProficiencia     INT,
    @UpgradesInv            INT,
    @UpgradesVida           INT,
    @UpgradesEnergia        INT,
    @PreguntasRespondidas   INT,
    @PreguntasAcertadas     INT,
    @VidaActual             INT,
    @EnergiaActual          INT,
    @Fragmentos             INT,
    @Restos                 INT,
    @NombreRealidad         NVARCHAR(100),
    @TipoAnomalia           TINYINT,
    @NivelEstabilidad       INT,
    @CoordX                 INT,
    @CoordY                 INT,
    @Extraida               BIT,
    @Cartografiada          BIT,
    @Mapa                   NVARCHAR(800),
    @EnExpedicion           BIT,
    @PosX                   INT,
    @PosY                   INT,
    @ContadorPasos          INT,
    @TipoObjetivo           TINYINT,
    @MetaObjetivo           INT,
    @ProgresoObjetivo       INT,
    @ObjetivoCompletado     BIT,
    @FragmentosExpedicion   INT,
    @CombatePendiente       BIT,
    @Revision               BIGINT,
    @Modo                   TINYINT,
    @InventarioJson         NVARCHAR(MAX),
    @ObservacionesJson      NVARCHAR(MAX),
    @HistorialJson          NVARCHAR(MAX),
    @Resultado              INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @JugadorId INT, @RevisionActual BIGINT, @Ahora DATETIME2(3) = SYSDATETIME();
    SET @Resultado = 0;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- El bloqueo impide que dos guardados del mismo perfil se crucen.
        SELECT @JugadorId = j.PK_JugadorId, @RevisionActual = p.Revision
        FROM dbo.T_Jugadores j WITH (UPDLOCK, HOLDLOCK)
        LEFT JOIN dbo.T_Partidas_Activas p ON j.PK_JugadorId = p.FK_JugadorId
        WHERE j.Propietario = USER_NAME() AND j.Nombre = @Nombre;

        IF @Modo = 0 AND @JugadorId IS NULL SET @Resultado = 2;
        ELSE IF @Modo = 1 AND @JugadorId IS NOT NULL SET @Resultado = 3;
        ELSE IF @Modo = 0 AND ISNULL(@RevisionActual, 0) > @Revision SET @Resultado = 1;

        IF @Resultado <> 0
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END

        IF @Modo = 2 AND @JugadorId IS NOT NULL
        BEGIN
            DELETE FROM dbo.T_Jugadores WHERE PK_JugadorId = @JugadorId; -- En cascada.
            SET @JugadorId = NULL;
        END

        IF @JugadorId IS NULL
        BEGIN
            INSERT INTO dbo.T_Jugadores (
                Propietario, Nombre, Edad, Nivel, Experiencia, VidaMax, EnergiaMax,
                DanoBase, CapacidadInventario, PuntosProficiencia,
                UpgradesInv, UpgradesVida, UpgradesEnergia,
                PreguntasCSharpRespondidas, PreguntasCSharpAcertadas,
                FechaRegistro, UltimaSincronizacion
            )
            VALUES (
                USER_NAME(), @Nombre, @Edad, @Nivel, @Experiencia, @VidaMax, @EnergiaMax,
                @DanoBase, @CapacidadInventario, @PuntosProficiencia,
                @UpgradesInv, @UpgradesVida, @UpgradesEnergia,
                @PreguntasRespondidas, @PreguntasAcertadas,
                @Ahora, @Ahora
            );
            SET @JugadorId = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE dbo.T_Jugadores
            SET Edad = @Edad,
                Nivel = @Nivel,
                Experiencia = @Experiencia,
                VidaMax = @VidaMax,
                EnergiaMax = @EnergiaMax,
                DanoBase = @DanoBase,
                CapacidadInventario = @CapacidadInventario,
                PuntosProficiencia = @PuntosProficiencia,
                UpgradesInv = @UpgradesInv,
                UpgradesVida = @UpgradesVida,
                UpgradesEnergia = @UpgradesEnergia,
                PreguntasCSharpRespondidas = @PreguntasRespondidas,
                PreguntasCSharpAcertadas = @PreguntasAcertadas,
                UltimaSincronizacion = @Ahora
            WHERE PK_JugadorId = @JugadorId;
        END

        UPDATE dbo.T_Partidas_Activas
        SET VidaActual = @VidaActual, EnergiaActual = @EnergiaActual,
            Fragmentos = @Fragmentos, Restos = @Restos,
            NombreRealidad = @NombreRealidad, TipoAnomalia = @TipoAnomalia,
            NivelEstabilidad = @NivelEstabilidad, CoordX = @CoordX, CoordY = @CoordY,
            Extraida = @Extraida, Cartografiada = @Cartografiada,
            Mapa = @Mapa, EnExpedicion = @EnExpedicion, PosX = @PosX, PosY = @PosY,
            ContadorPasos = @ContadorPasos, TipoObjetivo = @TipoObjetivo,
            MetaObjetivo = @MetaObjetivo, ProgresoObjetivo = @ProgresoObjetivo,
            ObjetivoCompletado = @ObjetivoCompletado, FragmentosExpedicion = @FragmentosExpedicion,
            CombatePendiente = @CombatePendiente, Revision = @Revision, FechaGuardado = @Ahora
        WHERE FK_JugadorId = @JugadorId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.T_Partidas_Activas (
                FK_JugadorId, VidaActual, EnergiaActual, Fragmentos, Restos,
                NombreRealidad, TipoAnomalia, NivelEstabilidad, CoordX, CoordY, Extraida, Cartografiada,
                Mapa, EnExpedicion, PosX, PosY, ContadorPasos, TipoObjetivo, MetaObjetivo,
                ProgresoObjetivo, ObjetivoCompletado, FragmentosExpedicion, CombatePendiente,
                Revision, FechaGuardado
            )
            VALUES (
                @JugadorId, @VidaActual, @EnergiaActual, @Fragmentos, @Restos,
                @NombreRealidad, @TipoAnomalia, @NivelEstabilidad, @CoordX, @CoordY, @Extraida, @Cartografiada,
                @Mapa, @EnExpedicion, @PosX, @PosY, @ContadorPasos, @TipoObjetivo, @MetaObjetivo,
                @ProgresoObjetivo, @ObjetivoCompletado, @FragmentosExpedicion, @CombatePendiente,
                @Revision, @Ahora
            );
        END

        -- Inventario: se reemplaza conservando el orden y la fecha en que se obtuvo cada objeto.
        DELETE FROM dbo.T_Inventarios WHERE FK_JugadorId = @JugadorId;

        INSERT INTO dbo.T_Inventarios (FK_JugadorId, NombreObjeto, TipoAnomalia, Descripcion, UsosRestantes, FechaObtencion)
        SELECT @JugadorId, o.Nombre, o.Anomalia, o.Descripcion, o.Usos, ISNULL(o.Fecha, @Ahora)
        FROM OPENJSON(@InventarioJson) AS e
        CROSS APPLY OPENJSON(e.[value]) WITH (
            Nombre      NVARCHAR(100),
            Anomalia    TINYINT,
            Descripcion NVARCHAR(300),
            Usos        INT,
            Fecha       DATETIME2(3)
        ) AS o
        ORDER BY CAST(e.[key] AS INT);

        -- Observaciones: se reemplazan conservando la fecha de las que ya existían.
        DECLARE @Pistas TABLE (Orden INT PRIMARY KEY, Texto NVARCHAR(300), Fecha DATETIME2(3));

        INSERT INTO @Pistas (Orden, Texto, Fecha)
        SELECT CAST(n.[key] AS INT), LEFT(n.[value], 300),
               ISNULL((SELECT MIN(o.FechaRegistro) FROM dbo.T_Observaciones o
                       WHERE o.FK_JugadorId = @JugadorId AND o.TextoPista = LEFT(n.[value], 300)), @Ahora)
        FROM OPENJSON(@ObservacionesJson) AS n;

        DELETE FROM dbo.T_Observaciones WHERE FK_JugadorId = @JugadorId;

        INSERT INTO dbo.T_Observaciones (FK_JugadorId, TextoPista, FechaRegistro)
        SELECT @JugadorId, Texto, Fecha FROM @Pistas ORDER BY Orden;

        -- Historial: solo se añaden las incursiones que aún no están.
        INSERT INTO dbo.T_Historial_Incursiones (
            FK_JugadorId, IdCliente, NombreRealidad, TipoAnomalia, Resultado,
            EstabilidadFinal, FragmentosObtenidos, FechaFin, CoordX, CoordY
        )
        SELECT @JugadorId, h.Id, h.NombreRealidad, h.Anomalia, h.Resultado,
               h.EstabilidadFinal, h.FragmentosObtenidos, h.Fecha, h.CoordX, h.CoordY
        FROM OPENJSON(@HistorialJson) WITH (
            Id                  UNIQUEIDENTIFIER,
            NombreRealidad      NVARCHAR(100),
            Anomalia            TINYINT,
            Resultado           NVARCHAR(30),
            EstabilidadFinal    INT,
            FragmentosObtenidos INT,
            Fecha               DATETIME2(3),
            CoordX              INT,
            CoordY              INT
        ) AS h
        WHERE NOT EXISTS (SELECT 1 FROM dbo.T_Historial_Incursiones x
                          WHERE x.FK_JugadorId = @JugadorId AND x.IdCliente = h.Id)
        ORDER BY h.Fecha;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_EliminarPerfil
    @Nombre NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.T_Jugadores WHERE Propietario = USER_NAME() AND Nombre = @Nombre;
    SELECT @@ROWCOUNT AS FilasEliminadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ObtenerPreguntasCSharp
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        PK_PreguntaId, Categoria, Dificultad, Enunciado, CodigoEjemplo,
        OpcionA, OpcionB, OpcionC, OpcionD, IndiceCorrecto, Explicacion
    FROM dbo.T_Preguntas_CSharp
    WHERE Activa = 1
    ORDER BY PK_PreguntaId ASC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_AdminListarPreguntas
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        PK_PreguntaId, Categoria, Dificultad, Enunciado, CodigoEjemplo,
        OpcionA, OpcionB, OpcionC, OpcionD, IndiceCorrecto, Explicacion, Activa
    FROM dbo.T_Preguntas_CSharp
    ORDER BY PK_PreguntaId ASC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_AdminGuardarPregunta
    @PreguntaId     INT OUTPUT,
    @Categoria      NVARCHAR(80),
    @Dificultad     NVARCHAR(20),
    @Enunciado      NVARCHAR(400),
    @CodigoEjemplo  NVARCHAR(1000),
    @OpcionA        NVARCHAR(250),
    @OpcionB        NVARCHAR(250),
    @OpcionC        NVARCHAR(250),
    @OpcionD        NVARCHAR(250),
    @IndiceCorrecto TINYINT,
    @Explicacion    NVARCHAR(600),
    @Activa         BIT
AS
BEGIN
    SET NOCOUNT ON;

    IF ISNULL(@PreguntaId, 0) = 0
    BEGIN
        INSERT INTO dbo.T_Preguntas_CSharp
            (Categoria, Dificultad, Enunciado, CodigoEjemplo, OpcionA, OpcionB, OpcionC, OpcionD, IndiceCorrecto, Explicacion, Activa)
        VALUES
            (@Categoria, @Dificultad, @Enunciado, @CodigoEjemplo, @OpcionA, @OpcionB, @OpcionC, @OpcionD, @IndiceCorrecto, @Explicacion, @Activa);
        SET @PreguntaId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.T_Preguntas_CSharp
        SET Categoria = @Categoria, Dificultad = @Dificultad, Enunciado = @Enunciado,
            CodigoEjemplo = @CodigoEjemplo, OpcionA = @OpcionA, OpcionB = @OpcionB,
            OpcionC = @OpcionC, OpcionD = @OpcionD, IndiceCorrecto = @IndiceCorrecto,
            Explicacion = @Explicacion, Activa = @Activa
        WHERE PK_PreguntaId = @PreguntaId;

        IF @@ROWCOUNT = 0 THROW 50001, N'La pregunta ya no existe.', 1;
    END
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_AdminCambiarEstadoPregunta
    @PreguntaId INT,
    @Activa     BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.T_Preguntas_CSharp SET Activa = @Activa WHERE PK_PreguntaId = @PreguntaId;
    IF @@ROWCOUNT = 0 THROW 50001, N'La pregunta ya no existe.', 1;
END;
GO

-- La versión se anota al final: solo queda registrada si todo lo anterior existe.
IF OBJECT_ID(N'dbo.sp_GuardarPartida', N'P') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.T_Version_Esquema WHERE Version = 2)
    INSERT INTO dbo.T_Version_Esquema (Version, Descripcion)
    VALUES (2, N'Perfiles por usuario, expedición reanudable, historial y administración de preguntas');
GO

PRINT 'NEXUS-SQL: Procedimientos almacenados creados o actualizados.';
GO
