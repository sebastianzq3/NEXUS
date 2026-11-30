# Arquitectura actual del sistema: NEXUS (v1.1.0 — Persistencia dual, interfaz propia y audio)

## 1. Resumen
NEXUS es una aplicación **Windows Forms** (`net10.0-windows`) orientada a eventos, con:

1. **Persistencia dual:** JSON en `%LocalAppData%\NEXUS\Saves\*.json` o Microsoft SQL Server (`NexusDB`) mediante ADO.NET.
2. **Renderizado GDI+** a ~30 FPS sobre `BufferedCanvas`, con figuras vectoriales para todas las entidades.
3. **Interfaz propia:** pantalla completa sin bordes, diseño adaptable y controles pintados por la aplicación.
4. **Audio desacoplado:** efectos generados por código o cargados desde `Assets/Audio`.

> Los ensamblados y el instalador conservan el número de versión `1.0.0`; `1.1.0` identifica la entrega del Hito 4.

---

## 2. Diagrama de clases

```mermaid
classDiagram
    direction TB

    class Program { +Main() }
    class SplashForm { +OnPaint() }
    class Form1 {
        <<partial: Form1, Designer, Layout, Window>>
        -BufferedCanvas canvasMapa
        -Timer timerAnimacion
        -Timer timerIris
        -CSharpQuestionBank bancoPreguntas
        -GeometricRenderer renderizador
        -ModoPersistencia modoActualPersistencia
        +GuardarJuego() bool
        +AplicarDiseno()
    }
    class NexusSqlService {
        <<DAL>>
        +ProbarConexion()
        +ListarPerfiles()
        +CargarPartidaCompleta()
        +GuardarPartidaCompleta()
        +EliminarPerfil()
        +CargarPreguntasDesdeSql()
    }
    class CSharpQuestionBank {
        +ObtenerSiguientePregunta()
        +CargarPreguntasDesdeLista()
    }
    class GeometricRenderer {
        +DibujarCasilla()
        +DibujarJugador()
        +DibujarSector()
    }
    class NexusAudioService {
        +Reproducir(NexusSound)
        +Volumen
        +Silenciado
    }
    class AudioMixer
    class Mp3Player
    class WavReader
    class SfxSynthesizer
    class NexusForm
    class NexusDialog
    class NexusButton
    class NexusBar

    class Entidad
    class Usuario
    class Enemigo
    class Realidad
    class Objeto
    class EntidadIris
    class AtlasRealidades
    class DatosPartida

    Program --> NexusAudioService : crea y libera
    Program --> SplashForm
    Program --> Form1
    Form1 --> NexusSqlService
    Form1 --> CSharpQuestionBank
    Form1 --> GeometricRenderer
    Form1 --> NexusForm : modales
    NexusForm <|-- NexusDialog
    Form1 --> NexusButton
    Form1 --> NexusBar
    Form1 --> NexusAudioService
    NexusAudioService --> AudioMixer
    NexusAudioService --> Mp3Player
    NexusAudioService --> WavReader
    NexusAudioService --> SfxSynthesizer
    Entidad <|-- Usuario
    Entidad <|-- Enemigo
    Usuario --> Objeto : mochila
    DatosPartida --> Usuario
    DatosPartida --> Realidad
    Form1 --> EntidadIris
    Form1 --> AtlasRealidades
```

Las clases del dominio (`Usuario`, `Realidad`, `Objeto`, etc.) siguen definidas al final de `Form1.cs`.

---

## 3. Componentes (`src/NEXUS.UI`)

### 3.1. Presentación
| Archivo | Responsabilidad |
| :--- | :--- |
| `Form1.cs` | Eventos, reglas de la partida, modales y pintado del mapa |
| `Form1.Designer.cs` | Creación de los controles |
| `Form1.Layout.cs` | Calcula posiciones, tamaños y fuentes según la ventana (`escalaUi` entre 0,85 y 1,35) |
| `Form1.Window.cs` | Pantalla completa, restaurar, redimensionado por bordes (`WM_NCHITTEST`) y minimizado |
| `SplashForm.cs` | Pantalla de carga a pantalla completa (~2,5 s) |

### 3.2. Controles propios (`Controls/`)
| Control | Función |
| :--- | :--- |
| `NexusTitleBar` | Barra de título con minimizar, maximizar/restaurar y cerrar |
| `NexusForm` | Ventana modal sin bordes y escalable |
| `NexusDialog` | Avisos con respuesta Aceptar o Sí/No |
| `NexusButton` | Botón con estados Normal, Hover, Pulsado, Deshabilitado y Destacado |
| `NexusBar` | Medidor construido con paneles anidados (marco → pista → relleno → brillo) |
| `NexusLabel` | Etiqueta que reduce la fuente para no recortar texto |
| `NexusNumeric`, `NexusRadio` | Selector numérico y selector excluyente |
| `AudioControl` | Silencio y volumen |
| `MapLegend` | Leyenda con las figuras del mapa |

### 3.3. Renderizado (`Rendering/`)
- `NexusTheme`: paleta, fuentes compartidas y formas biseladas.
- `GeometricRenderer`: dibuja cada casilla a partir del `char` guardado en `Realidad.MapaLocal`, que es solo un código interno. Reutiliza pinceles y lápices y los libera en `Dispose`.

### 3.4. Audio (`Audio/`)
- `NexusAudioService`: punto único de reproducción. Busca `Assets/Audio/<evento>.wav` o `.mp3`; si no existe, usa `SfxSynthesizer`.
- `AudioMixer`: mezcla PCM de 16 bits en un hilo propio sobre `waveOut` (`winmm.dll`).
- `WavReader`: convierte WAV a 44,1 kHz estéreo.
- `Mp3Player`: reproduce MP3 con MCI en un hilo STA.
- Preferencias en `%LocalAppData%\NEXUS\audio.json`.

### 3.5. Acceso a datos
`NexusSqlService` encapsula SQL Server con ADO.NET:
- `ProbarConexion`: abre la conexión y comprueba que responde.
- `ListarPerfiles`: `sp_ListarPerfiles`.
- `CargarPartidaCompleta`: `sp_CargarPartidaPorNombre`, con tres conjuntos de resultados (jugador y realidad, inventario, observaciones).
- `GuardarPartidaCompleta`: transacción `SqlTransaction` (`ReadCommitted`) que llama a `sp_GuardarPartidaCabecera` y reemplaza inventario y observaciones; ante un error hace `Rollback`.
- `EliminarPerfil`: `sp_EliminarPerfil`, con borrado en cascada.
- `CargarPreguntasDesdeSql`: `sp_ObtenerPreguntasCSharp`.

Las llamadas son **síncronas** y se ejecutan en el hilo de la interfaz.

---

## 4. Ciclo de guardado
`GuardarJuego()` guarda en SQL Server si el modo activo es SQL o el perfil se abrió desde SQL; en otro caso escribe el JSON. Se invoca:
- al registrar un explorador;
- después de cada movimiento válido en el mapa;
- al volver al campamento;
- al cerrar los modales de inventario, trivia y tienda, y al usar las opciones de estado de I.R.I.S.;
- al extraer una realidad;
- al cambiar de perfil y al cerrar la aplicación.

El mapa táctico y la posición dentro de la expedición **no se guardan**; el mapa se genera de nuevo. `CoordenadaX` y `CoordenadaY` son la posición de la realidad en el Atlas.

---

## 5. Base de datos (`database/`)
- `01_create_database.sql`: crea `NexusDB` (`Latin1_General_CI_AS`) y opciones ANSI.
- `02_create_tables.sql`: `T_Jugadores`, `T_Partidas_Activas`, `T_Inventarios`, `T_Observaciones`, `T_Preguntas_CSharp` y `T_Historial_Incursiones`.
- `03_stored_procedures.sql`: procedimientos almacenados.
- `04_seed_questions.sql`: 28 preguntas.
- `05_full_deployment.sql`: despliegue en un solo archivo.
- `run_scripts.ps1`: ejecuta 01 a 04.

Detalle en [data-model.md](data-model.md).
