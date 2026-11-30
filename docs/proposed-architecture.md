# Arquitectura Propuesta y Evolución N-Capas

## 1. Estado de Avance de la Migración
Evolución técnica y arquitectónica de **NEXUS**. Las fases 1 a 3 describen cada entrega tal como fue en su momento.

- **Fase 1 (COMPLETADA — v1.0.0):**
  - Migración total desde consola hacia **Windows Forms** con arquitectura *Event-Driven*.
  - Renderizado matricial GDI+ con doble búfer (`BufferedCanvas`) y ciclo de animación a ~30 FPS (`timerAnimacion` + partículas + textos flotantes + interpolación).
  - Pantalla de inicio animada (`SplashForm`), branding oficial (`Assets/`) y módulo didáctico de C# con Fisher-Yates (`CSharpQuestionBank.cs`).
  - Persistencia segura en `%LocalAppData%\NEXUS\Saves` y empaquetado autónomo con **Inno Setup** (`NEXUS_Setup_v1.0.exe`).
- **Fase 2 (COMPLETADA — v1.1.0 — Operación Memoria Hito 4):**
  - Implementación de **Persistencia Dual (JSON Local + Microsoft SQL Server)**.
  - Creación del componente de acceso a datos **`NexusSqlService` (DAL)** con **ADO.NET (`Microsoft.Data.SqlClient`)**.
  - Diseño y despliegue del modelo relacional en Tercera Forma Normal (3FN) con 6 tablas (`T_Jugadores`, `T_Partidas_Activas`, `T_Inventarios`, `T_Observaciones`, `T_Preguntas_CSharp`, `T_Historial_Incursiones`).
  - Transacciones atómicas ACID (`SqlTransaction`) y procedimientos almacenados para guardado, carga multiconjunto y eliminación en cascada.
  - Conmutador en tiempo real desde la interfaz de usuario con prueba de conexión, configuración de cadena y migración de partidas JSON a SQL.

---

- **Fase 3 (COMPLETADA — rediseño de interfaz y audio):**
  - Pantalla completa sin bordes, barra de título propia y diseño adaptable.
  - Figuras vectoriales GDI+ y controles propios (botones, diálogos, barras de paneles).
  - Servicio de audio desacoplado con efectos generados o personalizados.

- **Fase 4 (COMPLETADA — v2.0.0, preparación para el despliegue):**
  - Dominio y persistencia en la biblioteca `NEXUS.Core`, con pruebas automatizadas.
  - Acceso a datos asíncrono, guardado en segundo plano y copias pendientes.
  - Esquema 2: perfiles por usuario, expedición reanudable, historial y administración de preguntas.
  - Scripts de despliegue, copias de seguridad e instalador 2.0.0.

### Propuestas pendientes
1. Probar el despliegue en Linux y la conexión por red en un servidor real.
2. Poner una API entre el juego y la base si se publica fuera de una red de confianza.
3. Firmar digitalmente el ejecutable y automatizar la compilación y las pruebas.

---

## 2. Capas del Sistema

| Capa | Proyecto | Componentes |
| :--- | :--- | :--- |
| Presentación | `NEXUS.UI` | `Form1`, ventanas modales, `Controls/`, `Rendering/`, `Audio/` |
| Dominio | `NEXUS.Core/Domain` | Entidades, combate, expedición, mapa y Atlas |
| Acceso a datos | `NEXUS.Core/Persistence` | `IGameRepository`, JSON, SQL Server y `SaveCoordinator` |
| Almacenamiento | `database/` | Tablas, procedimientos y roles |

El detalle y el diagrama de clases están en [current-architecture.md](current-architecture.md).

---

## 3. Diagrama de Flujo y Dependencias

```mermaid
flowchart TD
    UI["NEXUS.UI"] --> DOM["NEXUS.Core · Dominio"]
    UI --> COORD["SaveCoordinator"]
    COORD --> REPO{"IGameRepository"}
    REPO -- Modo JSON --> JSON["%LocalAppData%\\NEXUS\\Saves"]
    REPO -- Modo SQL Server --> SQL["Procedimientos almacenados"]
    SQL --> BD[("NexusDB")]
    TEST["NEXUS.Tests"] --> DOM
    TEST --> REPO
```

---

## 4. Garantías de Supervivencia y Transaccionalidad
1. La interfaz entrega una copia de la partida y sigue respondiendo.
2. La copia queda en disco antes de enviarse.
3. `sp_GuardarPartida` aplica jugador, partida, inventario, pistas e historial en **una transacción**; ante un error no cambia nada.
4. El número de revisión impide que una copia antigua sobrescriba a una nueva, y un perfil purgado no se vuelve a crear.
