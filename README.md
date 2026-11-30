# 🌐 NEXUS - Sistema de Simulación y Gestión Multiversal

![Version](https://img.shields.io/badge/version-1.1.0-00E5FF?style=for-the-badge)
![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=c-sharp&logoColor=white)
![.Net](https://img.shields.io/badge/.NET%2010-5C2D91?style=for-the-badge&logo=.net&logoColor=white)
![Windows Forms](https://img.shields.io/badge/Windows%20Forms-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2025%20%2F%20Express-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Inno Setup](https://img.shields.io/badge/Inno%20Setup-Installer-D500F9?style=for-the-badge)

**NEXUS** es un videojuego RPG táctico de supervivencia y plataforma didáctica desarrollado en **C# (.NET 10 / Windows Forms)** por **Sebastián Zubieta Quiroga** para la asignatura de **Programación II (Ingeniería de Sistemas — UNIFRANZ)**.

![Exploración táctica en NEXUS](docs/evidencias/screenshots/04-exploration.png)

---

## 🎯 Operación Memoria (Hito 4)
NEXUS conserva el progreso del explorador mediante una **arquitectura de persistencia dual**:
1. **Persistencia relacional en Microsoft SQL Server (`NexusDB`):** base de datos en **Tercera Forma Normal (3FN)** con 6 tablas, claves foráneas con `ON DELETE CASCADE`, restricciones (`CHECK`, `UNIQUE`, `DEFAULT`), procedimientos almacenados y transacciones **ACID (`SqlTransaction`)** con **ADO.NET (`Microsoft.Data.SqlClient`)**.
2. **Persistencia local en JSON:** modo autónomo en `%LocalAppData%\NEXUS\Saves\*.json`, sin base de datos.
3. **Migración integrada:** un botón importa las partidas JSON a SQL Server.

---

## ✨ Funcionalidades principales

### Juego
- **Modo Campamento y Modo Exploración:** gestión y mejoras en la base; incursiones en un mapa táctico de 40 × 20 con consumo de energía.
- **Combate por turnos:** ataque ligero, ataque pesado, bloqueo y escape, con destellos y sacudida de la ventana.
- **Módulo didáctico de C#:** 28 preguntas con temporizador de 25 segundos y explicación.
- **I.R.I.S.:** la IA antagonista vigila la estabilidad de la realidad.
- **Atlas de Realidades** de 18 × 12 sectores.

### Interfaz y sonido
- **Pantalla completa sin bordes**, con barra de título propia para minimizar, maximizar o restaurar y cerrar.
- **Diseño adaptable:** posiciones, tamaños y fuentes se recalculan al cambiar el tamaño de la ventana (mínimo 1024 × 600).
- **Figuras vectoriales GDI+** para todas las entidades del mapa y del Atlas.
- **Controles propios:** botones, selectores, diálogos, etiquetas autoajustables y barras construidas con paneles anidados.
- **28 efectos de sonido** generados por código y reemplazables por archivos propios, con silencio y volumen.

| Perfiles | Combate |
| :---: | :---: |
| ![Perfiles](docs/evidencias/screenshots/02-profiles.png) | ![Combate](docs/evidencias/screenshots/06-combat.png) |
| **Trivia de C#** | **Atlas de Realidades** |
| ![Trivia](docs/evidencias/screenshots/08-quiz-result.png) | ![Atlas](docs/evidencias/screenshots/11-atlas.png) |

Más capturas en [docs/evidencias/ui-wireframes.md](docs/evidencias/ui-wireframes.md).

---

## 🕹️ Controles

| Acción | Control |
| :--- | :--- |
| Moverse | `W` `A` `S` `D`, flechas o clic en una casilla adyacente |
| Volver al campamento | `ESPACIO` sobre la Base o un Campamento |
| Maximizar / restaurar | Botón de la barra de título o doble clic en ella |
| Mover la ventana restaurada | Arrastrar la barra de título |
| Redimensionar la ventana restaurada | Arrastrar un borde o una esquina |
| Volumen | Clic, arrastre o rueda sobre la barra de volumen |

---

## 🏗️ Arquitectura y tecnologías
- **Lenguaje y framework:** C# sobre `.NET 10.0` (`net10.0-windows`)
- **Interfaz:** Windows Forms + GDI+ (`BufferedCanvas`, ~30 FPS)
- **Base de datos:** Microsoft SQL Server 2025 / 2022 / Express
- **Acceso a datos:** ADO.NET (`Microsoft.Data.SqlClient` 7.1.2) con consultas parametrizadas
- **Serialización:** `System.Text.Json`
- **Audio:** mezclador propio sobre `winmm.dll` (WAV) y reproductor multimedia nativo (MP3), sin paquetes externos
- **Control de versiones:** Git / GitHub

Detalle en [docs/current-architecture.md](docs/current-architecture.md).

---

## 📂 Estructura del repositorio

```text
📦 NEXUS
 ┣ 📂 database/                      # Scripts SQL y despliegue
 ┃ ┣ 📜 01_create_database.sql      # Creación de NexusDB
 ┃ ┣ 📜 02_create_tables.sql        # 6 tablas, PK, FK en cascada y CHECK
 ┃ ┣ 📜 03_stored_procedures.sql    # Guardar, cargar, listar, eliminar y preguntas
 ┃ ┣ 📜 04_seed_questions.sql       # 28 preguntas de C#
 ┃ ┣ 📜 05_full_deployment.sql      # Despliegue todo en uno
 ┃ ┗ 📜 run_scripts.ps1             # Ejecuta 01 a 04
 ┣ 📂 docs/
 ┃ ┣ 📂 evidencias/                  # Capturas del juego y del instalador
 ┃ ┣ 📜 technical-analysis.md       # Alternativas evaluadas y verificación
 ┃ ┣ 📜 current-architecture.md     # Arquitectura vigente
 ┃ ┣ 📜 proposed-architecture.md    # Evolución por capas
 ┃ ┣ 📜 game-design.md              # Reglas, pantallas y experiencia
 ┃ ┣ 📜 data-model.md               # Diagrama ER y diccionario de datos
 ┃ ┣ 📜 milestone4-presentation.md  # Presentación del Hito 4
 ┃ ┣ 📜 clean-install-testing.md    # Lista de pruebas de instalación
 ┃ ┗ 📜 NEXUS_Technical_Manual.html # Manual de estudio del Hito 3 (consola)
 ┣ 📂 src/
 ┃ ┣ 📂 NEXUS.UI/                    # Juego Windows Forms (compila NEXUS.exe)
 ┃ ┃ ┣ 📂 Assets/                    # Ícono, logo y carpeta Audio
 ┃ ┃ ┣ 📂 Audio/                     # Servicio, mezclador, lectores y sintetizador
 ┃ ┃ ┣ 📂 Controls/                  # Controles y ventanas propios
 ┃ ┃ ┣ 📂 Rendering/                 # Tema y figuras geométricas
 ┃ ┃ ┣ 📜 Form1.cs                  # Eventos, juego y clases del dominio
 ┃ ┃ ┣ 📜 Form1.Designer.cs         # Creación de controles
 ┃ ┃ ┣ 📜 Form1.Layout.cs           # Diseño adaptable
 ┃ ┃ ┣ 📜 Form1.Window.cs           # Ventana sin bordes
 ┃ ┃ ┣ 📜 SplashForm.cs             # Pantalla de carga
 ┃ ┃ ┣ 📜 CSharpQuestionBank.cs     # Banco de preguntas (Fisher-Yates)
 ┃ ┃ ┣ 📜 NexusSqlService.cs        # Acceso a SQL Server
 ┃ ┃ ┗ 📜 Program.cs                # Punto de entrada
 ┃ ┣ 📂 NEXUS/                       # Versión original de consola (Hito 3)
 ┃ ┣ 📂 scripts/publish.ps1          # Publicación self-contained win-x64
 ┃ ┣ 📂 installer/NEXUS_Setup.iss    # Instalador Inno Setup
 ┃ ┗ 📜 NEXUS.sln
 ┗ 📜 README.md
```

---

## 🚀 Despliegue de la base de datos (opcional)

> ⚠️ Los scripts **eliminan y vuelven a crear las tablas**. Si ya tienes partidas en `NexusDB`, se perderán.

### Método 1: PowerShell
Desde la raíz del repositorio:
```powershell
powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1
```
Para otra instancia de SQL Server:
```powershell
powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1 -ServerInstance "localhost"
```

### Método 2: `sqlcmd` con el script completo
```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -f 65001 -i .\database\05_full_deployment.sql
```

### Cadena de conexión predeterminada
```text
Server=.\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;
```
Usa autenticación integrada de Windows; no hay contraseñas en el código. Se puede cambiar desde **Configurar cadena**.

---

## 🎮 Ejecución

```powershell
git clone https://github.com/sebastianzq3/NEXUS.git
```
```powershell
dotnet run --project src/NEXUS.UI
```

En **Visual Studio**: abre `src/NEXUS.sln`, establece **`NEXUS.UI`** como proyecto de inicio y pulsa `F5`.

El modo JSON funciona sin preparación. Para el modo SQL Server, despliega antes la base de datos y selecciona **SQL Server relacional (NexusDB)** en la pantalla de perfiles.

### Prueba de supervivencia (SQL Server)
1. Registra un explorador en modo SQL Server.
2. Inicia una incursión, gasta energía o responde una trivia.
3. Vuelve al campamento y cierra la aplicación.
4. Abre NEXUS, activa el modo SQL Server, selecciona el perfil y pulsa **Cargar perfil seleccionado**.
5. Comprueba vida, energía, inventario, fragmentos, pistas y estabilidad. El mapa de la expedición no se guarda: se genera de nuevo.

---

## 🔊 Sonidos personalizados

Cada evento sin archivo propio usa un sonido generado por código. Para reemplazarlo:

1. Copia un archivo con el nombre de la tabla en `src/NEXUS.UI/Assets/Audio/`.
2. Vuelve a compilar y abre el juego. (En una versión publicada puedes copiarlo en `Assets/Audio/` junto a `NEXUS.exe` y reiniciar.)

- **`.wav` (recomendado):** PCM de 8, 16, 24 o 32 bits, o flotante de 32 bits; mono o estéreo; máximo 20 MB. Permite superponer efectos.
- **`.mp3`:** usa el reproductor de Windows; puede tener algo más de retraso y reinicia si el mismo efecto se repite.
- Si existen ambos, se usa el `.wav`. Un archivo dañado se ignora.

| Archivo (sin extensión) | Cuándo suena |
| :--- | :--- |
| `startup` | Pantalla de carga |
| `click` | Pulsar un botón |
| `hover` | Pasar el cursor sobre un botón |
| `step` | Movimiento en el mapa |
| `pickup_scrap` | Recoger restos o ensamblar un objeto |
| `pickup_fragment` | Sintetizar una pista, comprar una mejora, sellar una anomalía o completar el objetivo |
| `pickup_core` | Pisar un núcleo de energía |
| `pickup_health` | Recoger regeneración |
| `event` | Casilla de evento sorpresa |
| `modal_open` | Abrir una ventana o aviso |
| `modal_close` | Cerrar una ventana |
| `exploration_mode` | Pasar a Exploración |
| `camp_mode` | Volver a Campamento |
| `light_attack` | Ataque ligero |
| `heavy_attack` | Ataque pesado |
| `block` | Bloqueo |
| `hit` | Daño recibido |
| `victory` | Combate ganado |
| `escape` | Escape del combate |
| `defeat` | Signos vitales colapsados |
| `trivia_start` | Comienza una pregunta |
| `trivia_correct` | Respuesta correcta |
| `trivia_wrong` | Respuesta incorrecta |
| `trivia_timeout` | Tiempo agotado |
| `iris_alert` | I.R.I.S. despierta o invade (no se repite mientras acecha) |
| `extraction` | Realidad extraída |
| `save` | Registrar un perfil, volver al campamento o cambiar de perfil |
| `error` | Acción no permitida o aviso de error |

El volumen y el silencio se guardan en `%LocalAppData%\NEXUS\audio.json`.

---

## 📦 Publicación e instalador

```powershell
powershell -ExecutionPolicy Bypass -File .\src\scripts\publish.ps1
```
Genera la versión autónoma en `src/publish/win-x64` (borra la publicación anterior). Después compila `src/installer/NEXUS_Setup.iss` con Inno Setup 6.

> El archivo `src/installer/output/NEXUS_Setup_v1.0.exe` incluido en el repositorio no se ha regenerado con la interfaz ni el audio actuales.

---

## ⚠️ Limitaciones conocidas
- Un perfil purgado puede volver a guardarse al cerrar la aplicación si era el último cargado en la sesión.
- Registrar un nombre que ya existe sobrescribe ese perfil sin avisar.
- Las operaciones con SQL Server son síncronas: la ventana espera mientras responden.
- La tabla `T_Historial_Incursiones` está creada, pero el juego todavía no escribe en ella.

---

*Desarrollado por **Sebastián Zubieta Quiroga** — Ingeniería de Sistemas, UNIFRANZ Cochabamba. Asignatura: Programación II.*
