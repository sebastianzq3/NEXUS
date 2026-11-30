# Modelo de Datos Relacional para Microsoft SQL Server (NexusDB)

## 1. Justificación y Estado de la Integración (Hito 4)
En la versión inicial (**v1.0.0**), NEXUS almacenaba sus partidas en archivos planos JSON dentro de `%LocalAppData%\NEXUS\Saves\*.json`. Con el propósito de implementar **Operación Memoria (Hito 4 - UNIFRANZ)**, se diseñó e integró un sistema de persistencia relacional sobre **Microsoft SQL Server (NexusDB)**, operando en paralelo con el guardado en JSON mediante una **arquitectura de persistencia dual**.

### Beneficios del Modelo Relacional frente a Archivos Planos:
- **Propiedades ACID Completas:** Atomicidad, Consistencia, Aislamiento y Durabilidad mediante una transacción dentro de `sp_GuardarPartida`. Si ocurre una falla a mitad del guardado, la base de datos realiza `ROLLBACK` y previene partidas a medio escribir o corruptas.
- **Normalización en Tercera Forma Normal (3FN):** Los datos del jugador, el estado volátil de la realidad, los objetos de la mochila, las observaciones sensoriales y las trivias educativas no están mezclados en un solo bloque no estructurado, sino desacoplados en entidades relacionales conectadas por claves foráneas con eliminación en cascada (`ON DELETE CASCADE`).
- **Consultas Parametrizadas y Seguridad:** Eliminación total de inyección SQL mediante el paso estricto de parámetros fuertemente tipados en ADO.NET (`Microsoft.Data.SqlClient`).
- **Escalabilidad Educativa:** Centralización de las 28 preguntas técnicas de C# en una tabla de catálogo (`T_Preguntas_CSharp`), que se administra desde el propio juego sin recompilar `NEXUS.exe`.

La versión 2.0 añade la tabla `T_Version_Esquema`, el dueño de cada perfil, la expedición reanudable y el historial de incursiones.

---

## 2. Diagrama Entidad-Relación (DER)

```mermaid
erDiagram
    T_JUGADORES ||--|| T_PARTIDAS_ACTIVAS : "posee (1:1)"
    T_JUGADORES ||--o{ T_INVENTARIOS : "contiene (1:N)"
    T_JUGADORES ||--o{ T_OBSERVACIONES : "registra (1:N)"
    T_JUGADORES ||--o{ T_HISTORIAL_INCURSIONES : "acumula (1:N)"
    
    T_JUGADORES {
        int PK_JugadorId PK "IDENTITY(1,1)"
        nvarchar Propietario UK "Usuario de base de datos"
        nvarchar Nombre UK "Único por propietario"
        int Edad "CHECK (Edad >= 18)"
        int Nivel "DEFAULT 1"
        int Experiencia "DEFAULT 0"
        int VidaMax "DEFAULT 100"
        int EnergiaMax "DEFAULT 100"
        int DanoBase "DEFAULT 15"
        int CapacidadInventario "DEFAULT 4"
        int PuntosProficiencia "DEFAULT 0"
        int UpgradesInv "DEFAULT 0"
        int UpgradesVida "DEFAULT 0"
        int UpgradesEnergia "DEFAULT 0"
        int PreguntasCSharpRespondidas "DEFAULT 0"
        int PreguntasCSharpAcertadas "DEFAULT 0"
        datetime2 FechaRegistro
        datetime2 UltimaSincronizacion
    }

    T_PARTIDAS_ACTIVAS {
        int PK_PartidaId PK "IDENTITY(1,1)"
        int FK_JugadorId FK,UK "UNIQUE, 1:1 Cascade"
        int VidaActual "CHECK (VidaActual >= 0)"
        int EnergiaActual "CHECK (EnergiaActual >= 0)"
        int Fragmentos "DEFAULT 0"
        int Restos "DEFAULT 0"
        nvarchar NombreRealidad "Sector asignado"
        tinyint TipoAnomalia "0=Tiempo, 1=Espacio, 2=Mente, 3=Silencio"
        int NivelEstabilidad "CHECK (0..100)"
        int CoordX "Fila en el Atlas, CHECK (-1..45)"
        int CoordY "Columna en el Atlas, CHECK (-1..25)"
        bit Extraida "0=En curso, 1=Completada"
        bit Cartografiada "0=Oculto, 1=Mapeado"
        datetime2 FechaGuardado
        nvarchar Mapa "800 casillas"
        int PosX
        int PosY
        bit EnExpedicion
        int ContadorPasos
        tinyint TipoObjetivo
        int MetaObjetivo
        int ProgresoObjetivo
        bit ObjetivoCompletado
        int FragmentosExpedicion
        bit CombatePendiente
        bigint Revision
    }

    T_INVENTARIOS {
        int PK_ItemId PK "IDENTITY(1,1)"
        int FK_JugadorId FK "1:N Cascade"
        nvarchar NombreObjeto "Nombre del ítem"
        tinyint TipoAnomalia "Anomalía que contrarresta"
        nvarchar Descripcion "Lore y funcionalidad"
        int UsosRestantes "CHECK (UsosRestantes > 0)"
        datetime2 FechaObtencion
    }

    T_OBSERVACIONES {
        int PK_ObservacionId PK "IDENTITY(1,1)"
        int FK_JugadorId FK "1:N Cascade"
        nvarchar TextoPista "Pista sensorial descifrada"
        datetime2 FechaRegistro
    }

    T_PREGUNTAS_CSHARP {
        int PK_PreguntaId PK "IDENTITY(1,1)"
        nvarchar Categoria "Sintaxis, POO, LINQ, Memoria"
        nvarchar Dificultad "Básico, Intermedio, Avanzado"
        nvarchar Enunciado "Pregunta técnica"
        nvarchar CodigoEjemplo "Fragmento de código C#"
        nvarchar OpcionA "Opción 0"
        nvarchar OpcionB "Opción 1"
        nvarchar OpcionC "Opción 2"
        nvarchar OpcionD "Opción 3"
        tinyint IndiceCorrecto "CHECK (0..3)"
        nvarchar Explicacion "Feedback didáctico"
        bit Activa "DEFAULT 1"
        datetime2 FechaCreacion
    }

    T_HISTORIAL_INCURSIONES {
        int PK_IncursionId PK "IDENTITY(1,1)"
        int FK_JugadorId FK "1:N Cascade"
        nvarchar NombreRealidad "Sector incursionado"
        tinyint TipoAnomalia "Tipo de amenaza"
        nvarchar Resultado "EXTRAIDA, EVACUADA, COLAPSO"
        int EstabilidadFinal "CHECK (0..100)"
        int FragmentosObtenidos "DEFAULT 0"
        datetime2 FechaFin
        uniqueidentifier IdCliente UK "Único por jugador"
        int CoordX "Sector del Atlas"
        int CoordY
    }

    T_VERSION_ESQUEMA {
        int Version PK
        nvarchar Descripcion
        datetime2 FechaAplicacion
    }
```

---

## 3. Diccionario de Datos Detallado

### 3.1. `dbo.T_Jugadores`
Entidad principal del cadete explorador. Conserva su perfil biométrico, progreso multiversal, mejoras acumuladas y estadísticas didácticas de C#.

| Campo | Tipo | Nulo | Restricción / Valor por Defecto | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PK_JugadorId` | `INT` | NO | `IDENTITY(1,1) PRIMARY KEY` | Identificador único del explorador. |
| `Propietario` | `NVARCHAR(128)` | NO | `DEFAULT USER_NAME()` | Usuario de base de datos dueño del perfil. |
| `Nombre` | `NVARCHAR(50)` | NO | `UNIQUE (Propietario, Nombre)` | Designación del cadete. Clave de búsqueda dentro de cada propietario. |
| `Edad` | `INT` | NO | `CHECK (Edad >= 18)` | Edad biométrica obligatoria validada en el registro. |
| `Nivel` | `INT` | NO | `DEFAULT 1, CHECK (Nivel >= 1)` | Rango actual del explorador. |
| `Experiencia` | `INT` | NO | `DEFAULT 0, CHECK (Experiencia >= 0)` | Experiencia acumulada (100 exp = 1 nivel + 1 punto de proficiencia). |
| `VidaMax` | `INT` | NO | `DEFAULT 100, CHECK (VidaMax > 0)` | Límite máximo de integridad vital. |
| `EnergiaMax` | `INT` | NO | `DEFAULT 100, CHECK (EnergiaMax > 0)` | Límite máximo de energía cuántica de soporte. |
| `DanoBase` | `INT` | NO | `DEFAULT 15` | Potencia de ataque base en combate (el juego crea los cadetes con 10). |
| `CapacidadInventario` | `INT` | NO | `DEFAULT 4, CHECK (CapacidadInventario >= 1)` | Límite de ítems simultáneos en la mochila. |
| `PuntosProficiencia` | `INT` | NO | `DEFAULT 0` | Moneda de mejoras de la tienda. |
| `UpgradesInv` | `INT` | NO | `DEFAULT 0` | Contador de compras de ampliación de mochila. |
| `UpgradesVida` | `INT` | NO | `DEFAULT 0` | Contador de compras de incremento de salud. |
| `UpgradesEnergia` | `INT` | NO | `DEFAULT 0` | Contador de compras de incremento de energía. |
| `PreguntasCSharpRespondidas` | `INT` | NO | `DEFAULT 0` | Total de trivias técnicas de C# afrontadas. |
| `PreguntasCSharpAcertadas` | `INT` | NO | `DEFAULT 0, CHECK (Acertadas <= Respondidas)` | Total de respuestas correctas en los filtros de seguridad. |
| `FechaRegistro` | `DATETIME2(3)`| NO | `DEFAULT SYSDATETIME()` | Fecha y hora de creación del perfil. |
| `UltimaSincronizacion` | `DATETIME2(3)`| NO | `DEFAULT SYSDATETIME()` | Timestamp del último guardado en SQL Server. |

### 3.2. `dbo.T_Partidas_Activas`
Mapea el estado actual de la realidad asignada y los recursos volátiles en juego. Se modela como una relación **1 a 1** estricta con `T_Jugadores` mediante restricción `UNIQUE` en `FK_JugadorId`.

| Campo | Tipo | Nulo | Restricción / Valor por Defecto | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PK_PartidaId` | `INT` | NO | `IDENTITY(1,1) PRIMARY KEY` | Identificador único del registro de partida. |
| `FK_JugadorId` | `INT` | NO | `UNIQUE, FOREIGN KEY ON DELETE CASCADE` | Llave foránea hacia `T_Jugadores(PK_JugadorId)`. |
| `VidaActual` | `INT` | NO | `CHECK (VidaActual >= 0)` | Puntos de vida actuales del jugador al guardar. |
| `EnergiaActual` | `INT` | NO | `CHECK (EnergiaActual >= 0)` | Puntos de energía actuales al guardar. |
| `Fragmentos` | `INT` | NO | `DEFAULT 0, CHECK (Fragmentos >= 0)` | Moneda de decodificación de pistas recolectada. |
| `Restos` | `INT` | NO | `DEFAULT 0, CHECK (Restos >= 0)` | Material para ensamblar objetos. |
| `NombreRealidad` | `NVARCHAR(100)`| NO | - | Nombre del sector multiversal actual (ej. *Horizonte Carmesí*). |
| `TipoAnomalia` | `TINYINT` | NO | `CHECK (TipoAnomalia BETWEEN 0 AND 3)` | 0: Tiempo, 1: Espacio, 2: Mente, 3: Silencio. |
| `NivelEstabilidad` | `INT` | NO | `CHECK (NivelEstabilidad BETWEEN 0 AND 100)` | Estabilidad dimensional del sector actual. |
| `CoordX` | `INT` | NO | `DEFAULT 0, CHECK (CoordX BETWEEN -1 AND 45)` | Fila de la realidad en el Atlas (-1 si no está asignada). |
| `CoordY` | `INT` | NO | `DEFAULT 0, CHECK (CoordY BETWEEN -1 AND 25)` | Columna de la realidad en el Atlas (-1 si no está asignada). |
| `Extraida` | `BIT` | NO | `DEFAULT 0` | Indica si el sector ya fue estabilizado y extraído. |
| `Cartografiada` | `BIT` | NO | `DEFAULT 0` | Reservado: el juego lo guarda pero todavía no lo activa. |
| `FechaGuardado` | `DATETIME2(3)`| NO | `DEFAULT SYSDATETIME()` | Timestamp exacto del guardado de la partida. |
| `Mapa` | `NVARCHAR(800)` | SÍ | - | Las 20 filas de 40 casillas, una tras otra. Nulo en partidas de la versión 1. |
| `PosX`, `PosY` | `INT` | SÍ | - | Casilla del cadete. |
| `EnExpedicion` | `BIT` | NO | `DEFAULT 0` | La partida se continúa en exploración. |
| `ContadorPasos` | `INT` | NO | `DEFAULT 0` | Pasos acumulados hacia el consumo de energía. |
| `TipoObjetivo`, `MetaObjetivo`, `ProgresoObjetivo`, `ObjetivoCompletado` | `TINYINT`, `INT`, `INT`, `BIT` | NO | `0, 3, 0, 0` | Objetivo extra de la incursión. |
| `FragmentosExpedicion` | `INT` | NO | `DEFAULT 0` | Fragmentos ganados en la incursión actual. |
| `CombatePendiente` | `BIT` | NO | `DEFAULT 0` | Hay un combate que reanudar. |
| `Revision` | `BIGINT` | NO | `DEFAULT 0` | Crece con cada guardado; impide que una copia antigua pise a una nueva. |

### 3.3. `dbo.T_Inventarios`
Registra los artefactos tácticos en posesión del explorador. Relación **1 a N** con `T_Jugadores`.

| Campo | Tipo | Nulo | Restricción / Valor por Defecto | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PK_ItemId` | `INT` | NO | `IDENTITY(1,1) PRIMARY KEY` | Identificador único del ítem en inventario. |
| `FK_JugadorId` | `INT` | NO | `FOREIGN KEY ON DELETE CASCADE` | Referencia al cadete propietario del objeto. |
| `NombreObjeto` | `NVARCHAR(100)`| NO | - | Nombre del artefacto (ej. *Reloj de Arena Invertido*). |
| `TipoAnomalia` | `TINYINT` | NO | `CHECK (TipoAnomalia BETWEEN 0 AND 3)` | Anomalía específica que este objeto contrarresta. |
| `Descripcion` | `NVARCHAR(300)`| SÍ | - | Lore y explicación didáctica del objeto. |
| `UsosRestantes` | `INT` | NO | `CHECK (UsosRestantes > 0)` | Durabilidad / cantidad de usos antes de destruirse. |
| `FechaObtencion`| `DATETIME2(3)`| NO | `DEFAULT SYSDATETIME()` | Momento en que se consiguió; se conserva entre guardados. |

### 3.4. `dbo.T_Observaciones`
Pistas sensoriales decodificadas con Fragmentos para identificar la anomalía activa. Relación **1 a N** con `T_Jugadores`.

| Campo | Tipo | Nulo | Restricción / Valor por Defecto | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PK_ObservacionId` | `INT` | NO | `IDENTITY(1,1) PRIMARY KEY` | Identificador de la pista decodificada. |
| `FK_JugadorId` | `INT` | NO | `FOREIGN KEY ON DELETE CASCADE` | Cadete que descubrió la observación. |
| `TextoPista` | `NVARCHAR(300)`| NO | - | Descripción sensorial para deducir la anomalía. |
| `FechaRegistro` | `DATETIME2(3)`| NO | `DEFAULT SYSDATETIME()` | Fecha de la pista; se conserva entre guardados. |

### 3.5. `dbo.T_Preguntas_CSharp`
Catálogo centralizado del módulo educativo de C# (28 preguntas técnicas).

| Campo | Tipo | Nulo | Restricción / Valor por Defecto | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PK_PreguntaId` | `INT` | NO | `IDENTITY(1,1) PRIMARY KEY` | Número identificador de la pregunta. |
| `Categoria` | `NVARCHAR(80)` | NO | - | Sintaxis y Tipos, POO, Colecciones y LINQ, o Memoria/.NET. |
| `Dificultad` | `NVARCHAR(20)` | NO | `CHECK IN ('Básico', 'Intermedio', 'Avanzado')` | Nivel pedagógico de la pregunta. |
| `Enunciado` | `NVARCHAR(400)` | NO | - | Texto de la pregunta técnica. |
| `CodigoEjemplo` | `NVARCHAR(1000)`| SÍ | - | Bloque de código C# a analizar (opcional). |
| `OpcionA` | `NVARCHAR(250)` | NO | - | Respuesta opción A (Índice 0). |
| `OpcionB` | `NVARCHAR(250)` | NO | - | Respuesta opción B (Índice 1). |
| `OpcionC` | `NVARCHAR(250)` | NO | - | Respuesta opción C (Índice 2). |
| `OpcionD` | `NVARCHAR(250)` | NO | - | Respuesta opción D (Índice 3). |
| `IndiceCorrecto`| `TINYINT` | NO | `CHECK (IndiceCorrecto BETWEEN 0 AND 3)` | Índice de la respuesta válida (0 a 3). |
| `Explicacion` | `NVARCHAR(600)` | NO | - | Justificación didáctica tras responder. |
| `Activa` | `BIT` | NO | `DEFAULT 1` | Bandera para habilitar o desactivar el reactivo. |
| `FechaCreacion` | `DATETIME2(3)` | NO | `DEFAULT SYSDATETIME()` | Fecha de ingreso al banco didáctico. |

### 3.6. `dbo.T_Historial_Incursiones`
Una fila por incursión terminada (regreso, colapso o extracción). Alimenta el historial y el Atlas. Relación **1 a N** con `T_Jugadores`.

| Campo | Tipo | Nulo | Restricción / Valor por Defecto | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PK_IncursionId` | `INT` | NO | `IDENTITY(1,1) PRIMARY KEY` | Identificador único de la incursión registrada. |
| `FK_JugadorId` | `INT` | NO | `FOREIGN KEY ON DELETE CASCADE` | Cadete que realizó la incursión. |
| `NombreRealidad` | `NVARCHAR(100)`| NO | - | Sector multiversal explorado. |
| `TipoAnomalia` | `TINYINT` | NO | `CHECK (BETWEEN 0 AND 3)` | Tipo de anomalía del sector. |
| `Resultado` | `NVARCHAR(30)` | NO | `CHECK IN ('EXTRAIDA', 'EVACUADA', 'COLAPSO', 'EN_CURSO')` | Resultado de la expedición. |
| `EstabilidadFinal`| `INT` | NO | `CHECK (0..100)` | Porcentaje de estabilidad registrado al finalizar. |
| `FragmentosObtenidos`| `INT` | NO | `DEFAULT 0` | Ganancia de fragmentos en la misión. |
| `FechaFin` | `DATETIME2(3)` | NO | `DEFAULT SYSDATETIME()` | Timestamp de finalización de la expedición. |
| `IdCliente` | `UNIQUEIDENTIFIER` | NO | `UNIQUE (FK_JugadorId, IdCliente)` | Identificador creado por el juego; evita duplicados al volver a guardar. |
| `CoordX`, `CoordY` | `INT` | NO | `DEFAULT -1` | Sector del Atlas de una realidad extraída. |

### 3.7. `dbo.T_Version_Esquema`
Registra la versión aplicada (`Version`, `Descripcion`, `FechaAplicacion`). El juego exige la versión 2.

---

## 4. Procedimientos Almacenados y Estrategia Transaccional

La aplicación **solo ejecuta procedimientos**. Los de partidas filtran por `USER_NAME()`.

| Procedimiento | Rol | Función |
| :--- | :--- | :--- |
| `sp_VersionEsquema` | `nexus_app` | Versión del esquema y permiso de edición |
| `sp_ListarPerfiles` | `nexus_app` | Perfiles del usuario |
| `sp_CargarPartidaPorNombre` | `nexus_app` | Cuatro conjuntos: partida, inventario, pistas e historial |
| `sp_GuardarPartida` | `nexus_app` | Guarda todo en una transacción |
| `sp_EliminarPerfil` | `nexus_app` | Purga con borrado en cascada |
| `sp_ObtenerPreguntasCSharp` | `nexus_app` | Preguntas activas |
| `sp_AdminListarPreguntas` | `nexus_editor` | Catálogo completo |
| `sp_AdminGuardarPregunta` | `nexus_editor` | Alta o edición |
| `sp_AdminCambiarEstadoPregunta` | `nexus_editor` | Activar o desactivar |

`sp_GuardarPartida` recibe `@Modo` (0 actualizar, 1 crear, 2 reemplazar) y devuelve `@Resultado`: 0 guardado, 1 hay una versión más reciente, 2 el perfil no existe, 3 ya existe. El inventario, las pistas y el historial llegan como JSON y se convierten en filas con `OPENJSON`; no se almacena JSON en las tablas.

---

## 5. Instrucciones de Reproducibilidad desde Clon Limpio

Los scripts crean lo que falta y **conservan los datos**; se pueden ejecutar varias veces.

```powershell
# Opción 1: script de PowerShell (01 a 04 y 06)
powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1

# Opción 2: otra instancia de SQL Server
powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1 -ServerInstance "localhost"

# Opción 3: script único con sqlcmd
sqlcmd -S ".\SQLEXPRESS" -E -C -b -I -f 65001 -i .\database\05_full_deployment.sql
```

| Script | Contenido |
| :--- | :--- |
| `01_create_database.sql` | Base y opciones |
| `02_create_tables.sql` | Tablas y cambios de la versión 2 |
| `03_stored_procedures.sql` | Procedimientos y registro de la versión |
| `04_seed_questions.sql` | Inserta las preguntas que falten |
| `05_full_deployment.sql` | Unión generada con `build_full_script.ps1` |
| `06_security.sql` | Roles y permisos |
| `07_create_player.sql` | Cuenta de un jugador |
| `reset_database.sql` | **Destructivo**, solo desarrollo |
