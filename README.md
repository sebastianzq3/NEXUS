# 🌐 NEXUS - Sistema de Simulación y Gestión Multiversal

![Version](https://img.shields.io/badge/version-2.0.0-00E5FF?style=for-the-badge)
![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=c-sharp&logoColor=white)
![.Net](https://img.shields.io/badge/.NET%2010-5C2D91?style=for-the-badge&logo=.net&logoColor=white)
![Windows Forms](https://img.shields.io/badge/Windows%20Forms-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2025%20%2F%20Express-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Inno Setup](https://img.shields.io/badge/Inno%20Setup-Installer-D500F9?style=for-the-badge)

**NEXUS** es un videojuego RPG táctico de supervivencia y plataforma didáctica desarrollado en **C# (.NET 10 / Windows Forms)** por **Sebastián Zubieta Quiroga** para la asignatura de **Programación II (Ingeniería de Sistemas — UNIFRANZ)**.

![Exploración táctica en NEXUS](docs/evidence/screenshots/04-exploration.png)

Documentos principales: [Despliegue](docs/deployment.md) · [Revisión de ingeniería](ENGINEERING_REVIEW.md) · [Arquitectura](docs/current-architecture.md) · [Modelo de datos](docs/data-model.md)

---

## 🎯 Persistencia

NEXUS guarda la partida completa y permite continuarla donde se dejó, incluido el mapa de la expedición en curso.

1. **Microsoft SQL Server (`NexusDB`):** 7 tablas, procedimientos almacenados con transacciones, un perfil por usuario de base de datos y roles con permisos mínimos.
2. **JSON local:** modo autónomo en `%LocalAppData%\NEXUS\Saves`, con respaldo de la versión anterior de cada partida.
3. **Guardado en segundo plano:** la ventana no espera al servidor. Si falla, queda una copia local que se sincroniza después.
4. **Migración integrada:** importa las partidas JSON a SQL Server sin sobrescribir perfiles sin permiso.

---

## ✨ Funcionalidades principales

### Juego
- **Modo Campamento y Modo Exploración:** gestión y mejoras en la base; incursiones en un mapa táctico de 40 × 20 con consumo de energía.
- **Combate por turnos:** ataque ligero, ataque pesado, bloqueo y escape.
- **Módulo didáctico de C#:** 28 preguntas con temporizador de 25 segundos y explicación; en modo SQL se pueden **administrar** desde el juego.
- **I.R.I.S.:** la IA antagonista vigila la estabilidad de la realidad.
- **Atlas de Realidades** de 18 × 12 sectores e **historial de incursiones**.

### Interfaz y sonido
- **Pantalla completa sin bordes**, con barra de título propia.
- **Diseño adaptable** desde 1024 × 600.
- **Figuras vectoriales GDI+** y controles propios.
- **28 efectos de sonido** generados por código y reemplazables por archivos propios.

| Perfiles | Combate |
| :---: | :---: |
| ![Perfiles](docs/evidence/screenshots/02-profiles.png) | ![Combate](docs/evidence/screenshots/06-combat.png) |
| **Historial de incursiones** | **Administración de preguntas** |
| ![Historial](docs/evidence/screenshots/17-history.png) | ![Preguntas](docs/evidence/screenshots/19-question-editor.png) |

Más capturas en [docs/evidence/ui-wireframes.md](docs/evidence/ui-wireframes.md).

---

## 🕹️ Controles

| Acción | Control |
| :--- | :--- |
| Moverse | `W` `A` `S` `D`, flechas o clic en una casilla adyacente |
| Volver al campamento | `ESPACIO` sobre la Base o un Campamento |
| Historial de incursiones | Botón dentro del Atlas de Realidades |
| Maximizar / restaurar | Botón de la barra de título o doble clic en ella |
| Mover la ventana restaurada | Arrastrar la barra de título |
| Redimensionar la ventana restaurada | Arrastrar un borde o una esquina |
| Volumen | Clic, arrastre o rueda sobre la barra de volumen |

---

## 🎮 Ejecución desde el código

Requisitos: Windows 10/11 de 64 bits y SDK de .NET 10.

```powershell
git clone https://github.com/sebastianzq3/NEXUS.git
```
```powershell
dotnet run --project src/NEXUS.UI
```

En **Visual Studio**: abre `src/NEXUS.sln`, establece **`NEXUS.UI`** como proyecto de inicio y pulsa `F5`.

El modo JSON funciona sin preparación.

---

## 🗄️ Base de datos (modo SQL Server)

```powershell
powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1
```

Los scripts **crean o actualizan** la base sin eliminar datos y se pueden repetir. Para otra instancia añade `-ServerInstance "localhost"`.

> ⚠️ **Si vienes de la versión 1.x:** ejecuta el comando anterior antes de usar el modo SQL; el juego 2.0 rechaza el esquema antiguo. Después de actualizar, el juego 1.x deja de funcionar contra esa base.

- Script único para SQL Server Management Studio: `database/05_full_deployment.sql`.
- Cuenta para un jugador: `database/create_player.ps1 -Usuario <nombre>`.
- Borrado completo (solo desarrollo, pide confirmación): `run_scripts.ps1 -Reset`.

Cadena de conexión predeterminada (autenticación de Windows):

```text
Server=.\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;
```

Se cambia desde **Configurar cadena**. Se guarda cifrada para la cuenta de Windows y la contraseña no se muestra.

Para instalar un servidor compartido (Ubuntu en Proxmox o Windows) sigue la [guía de despliegue](docs/deployment.md).

### Prueba de continuidad
1. Registra un explorador en modo SQL Server.
2. Inicia una incursión y avanza.
3. Cierra la aplicación a mitad del camino.
4. Abre NEXUS, activa el modo SQL Server y carga el perfil.
5. La expedición continúa en la misma casilla, con el mismo mapa, inventario y objetivo.

---

## ✅ Pruebas

```powershell
dotnet run --project tests/NEXUS.Tests -c Release
```

Son 38 pruebas con un ejecutor propio, sin paquetes adicionales. Las 8 de SQL Server se omiten salvo que `NEXUS_TEST_SQL` apunte a una **base de pruebas** creada con los scripts (nunca a la base real) con una cuenta propietaria.

---

## 📦 Publicación e instalador

```powershell
powershell -ExecutionPolicy Bypass -File .\src\scripts\publish.ps1
```

Ejecuta las pruebas, publica la versión autónoma en `src/publish/win-x64` (borra la anterior) y, si hay Inno Setup 6 o 7, genera `src/installer/output/NEXUS_Setup_v2.0.0.exe` y muestra su SHA-256. El instalador no está firmado digitalmente.

> El archivo `NEXUS_Setup_v1.0.exe` que sigue en el repositorio es de la versión anterior y no es compatible con la base de datos 2.0.

---

## 📂 Estructura del repositorio

```text
📦 NEXUS
 ┣ 📂 database/                     # Esquema, procedimientos, semillas y roles
 ┣ 📂 deploy/
 ┃ ┣ 📂 linux/                      # Instalación, despliegue, cuentas, copias y TLS
 ┃ ┣ 📂 sql/                        # Copia, restauración y comprobación del servidor
 ┃ ┗ 📂 windows/backup.ps1          # Copia de seguridad en Windows
 ┣ 📂 docs/                         # Documentación y capturas
 ┣ 📂 src/
 ┃ ┣ 📂 NEXUS.Core/                 # Dominio y persistencia (sin interfaz)
 ┃ ┃ ┣ 📂 Domain/                   # Entidades, combate, expedición, mapa y Atlas
 ┃ ┃ ┣ 📂 Persistence/              # JSON, SQL Server y guardado en segundo plano
 ┃ ┃ ┗ 📂 Questions/                # Banco de preguntas
 ┃ ┣ 📂 NEXUS.UI/                   # Juego Windows Forms (compila NEXUS.exe)
 ┃ ┃ ┣ 📂 Assets/  Audio/  Controls/  Rendering/
 ┃ ┃ ┣ 📜 Form1.cs                  # Juego: exploración, modales y mapa
 ┃ ┃ ┣ 📜 Form1.Profiles.cs         # Perfiles y guardado
 ┃ ┃ ┣ 📜 QuestionAdminForm.cs      # Administración de preguntas
 ┃ ┃ ┗ 📜 ConnectionSettings.cs     # Conexión cifrada
 ┃ ┣ 📂 NEXUS/                      # Versión original de consola (Hito 3)
 ┃ ┣ 📂 scripts/publish.ps1
 ┃ ┣ 📂 installer/NEXUS_Setup.iss
 ┃ ┗ 📜 NEXUS.sln
 ┣ 📂 tests/NEXUS.Tests/            # Pruebas automatizadas
 ┣ 📜 ENGINEERING_REVIEW.md         # Revisión técnica, base de datos e infraestructura
 ┗ 📜 README.md
```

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

## ⚠️ Limitaciones conocidas
- Los scripts de Linux, el inicio de sesión con autenticación de SQL Server y la conexión por red **no se han probado** en un servidor real.
- El instalador 2.0.0 se genera correctamente, pero su instalación en un equipo limpio sigue pendiente ([lista de pruebas](docs/clean-install-testing.md)).
- Los jugadores que comparten una misma cuenta de base de datos ven los mismos perfiles: cada persona necesita su cuenta.
- Mientras hay una operación en la pantalla de perfiles, sus rótulos se ven atenuados.
- No hay actualización automática ni firma digital.

---

*Desarrollado por **Sebastián Zubieta Quiroga** — Ingeniería de Sistemas, UNIFRANZ Cochabamba. Asignatura: Programación II.*
