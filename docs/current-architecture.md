# Arquitectura actual del sistema: NEXUS 2.0

## 1. Resumen
NEXUS es una aplicación **Windows Forms** orientada a eventos, repartida en tres proyectos:

| Proyecto | Plataforma | Responsabilidad |
| :--- | :--- | :--- |
| `src/NEXUS.Core` | `net10.0` | Reglas del juego, entidades y persistencia. No conoce la interfaz |
| `src/NEXUS.UI` | `net10.0-windows` | Ventanas, dibujo GDI+, sonido y configuración local |
| `tests/NEXUS.Tests` | `net10.0` | Pruebas automatizadas de `NEXUS.Core` |

---

## 2. Diagrama de clases

```mermaid
classDiagram
    direction TB

    class Form1 {
        <<partial: Designer, Layout, Window, Profiles>>
    }
    class QuestionAdminForm
    class ConnectionSettings

    class ICombatiente { <<interface>> +CalcularDaño() +RecibirDaño() }
    class Entidad { <<abstract>> }
    class Usuario
    class Enemigo
    class Combate { <<static>> +ResolverTurno() }
    class Realidad
    class Expedicion
    class AtlasRealidades
    class DatosPartida
    class RegistroIncursion
    class CSharpQuestionBank

    class IGameRepository {
        <<interface>>
        +ListarAsync()
        +CargarAsync()
        +CrearAsync()
        +GuardarAsync()
        +EliminarAsync()
    }
    class JsonGameRepository
    class SqlGameRepository
    class SqlQuestionRepository
    class SqlSession
    class SaveCoordinator

    ICombatiente <|.. Entidad
    Entidad <|-- Usuario
    Entidad <|-- Enemigo
    Combate --> Usuario
    Combate --> Enemigo
    DatosPartida --> Usuario
    DatosPartida --> Realidad
    DatosPartida --> Expedicion
    DatosPartida --> RegistroIncursion
    AtlasRealidades --> DatosPartida

    IGameRepository <|.. JsonGameRepository
    IGameRepository <|.. SqlGameRepository
    SqlGameRepository --> SqlSession
    SqlQuestionRepository --> SqlSession
    SaveCoordinator --> IGameRepository

    Form1 --> DatosPartida
    Form1 --> SaveCoordinator
    Form1 --> IGameRepository
    Form1 --> CSharpQuestionBank
    Form1 --> QuestionAdminForm
    Form1 --> ConnectionSettings
    QuestionAdminForm --> SqlQuestionRepository
```

---

## 3. Dominio (`NEXUS.Core/Domain`)

| Archivo | Contenido |
| :--- | :--- |
| `Entities.cs` | `ICombatiente`, `Entidad`, `Usuario`, `Enemigo` |
| `Combat.cs` | Resolución de un turno |
| `Expedition.cs` | Posición, consumo de energía y objetivo extra; se guarda con la partida |
| `Reality.cs` | Realidad y mapa 40 × 20 |
| `Atlas.cs` | Atlas 18 × 12 construido desde el historial |
| `GameState.cs` | `DatosPartida`, `RegistroIncursion`, `ResumenPerfil` |
| `Items.cs`, `Iris.cs`, `Enums.cs`, `ProfileNames.cs` | Objetos, I.R.I.S., enumeraciones y reglas de nombres |

`Usuario` redefine `CalcularDaño` (golpe pesado) y `RecibirDaño` (guardia).

---

## 4. Persistencia (`NEXUS.Core/Persistence`)

Los dos motores implementan `IGameRepository` y son **asíncronos**.

- `JsonGameRepository`: un archivo por explorador. Escribe en un temporal y lo intercambia, conserva un `.bak` y recurre a él si el archivo está dañado.
- `SqlGameRepository`: solo llama a procedimientos almacenados. La partida completa viaja en **una llamada** (inventario, pistas e historial como JSON) y se aplica en una transacción.
- `SqlSession`: conexión con espera de 5 s, comandos de 10 s y comprobación de la versión del esquema.
- `SaveCoordinator`: guarda en segundo plano.

### 4.1. Ciclo de guardado

```mermaid
flowchart LR
    A["Interfaz<br/>GuardarJuego()"] --> B["Copia de la partida<br/>+ revisión"]
    B --> C["Copia local pendiente"]
    C --> D["Cola: gana la última<br/>versión de cada perfil"]
    D --> E{"¿Se guardó?"}
    E -- Sí --> F["Se borra la copia"]
    E -- No --> G["Reintentos a 1 s y 3 s"]
    G --> H["Queda pendiente<br/>y se avisa"]
```

| Situación | Comportamiento |
| :--- | :--- |
| Acciones importantes (modales, regreso, extracción, salida) | Guardado inmediato |
| Pasos en el mapa | Se agrupan cada 4 segundos |
| El almacén tiene una revisión más nueva | Se descarta la antigua |
| El perfil se purgó | Guardar no lo vuelve a crear |
| Cierre de la aplicación | Espera hasta 10 s; si no llega, queda la copia local |
| Reapertura o conexión | Se envían las copias pendientes |

---

## 5. Interfaz (`NEXUS.UI`)

| Archivo o carpeta | Responsabilidad |
| :--- | :--- |
| `Form1.cs` | Exploración, modales, I.R.I.S. y pintado del mapa |
| `Form1.Profiles.cs` | Motor de persistencia, perfiles, guardado y cierre |
| `Form1.Layout.cs`, `Form1.Window.cs`, `Form1.Designer.cs` | Diseño adaptable, ventana sin bordes y controles |
| `QuestionAdminForm.cs` | Alta, edición y baja lógica de preguntas |
| `ConnectionSettings.cs` | Cadena de conexión cifrada con DPAPI |
| `Program.cs`, `Log.cs` | Instancia única, errores no controlados y registro |
| `Controls/`, `Rendering/`, `Audio/` | Controles propios, figuras GDI+ y mezclador de sonido |

Decisiones para evitar estados incoherentes:
- Al volver a perfiles se descarta la sesión en memoria.
- Combate y trivia no se cierran sin resolverse, tampoco con `Alt+F4`.
- La invasión de I.R.I.S. espera a que se cierre cualquier otra ventana.
- Un combate interrumpido se reanuda al cargar.

---

## 6. Base de datos

Scripts en `database/`; detalle en [data-model.md](data-model.md) y despliegue en [deployment.md](deployment.md).
