# 🌐 NEXUS - Sistema de Simulación y Gestión Multiversal

![Release](https://img.shields.io/badge/release-v1.0.0--rc.1-00E5FF?style=for-the-badge)
![CI](https://github.com/sebastianzq3/NEXUS/actions/workflows/release.yml/badge.svg)
![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=c-sharp&logoColor=white)
![.Net](https://img.shields.io/badge/.NET%2010-5C2D91?style=for-the-badge&logo=.net&logoColor=white)
![Windows Forms](https://img.shields.io/badge/Windows%20Forms-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2025%20%2F%20Express-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Inno Setup](https://img.shields.io/badge/Inno%20Setup-Installer-D500F9?style=for-the-badge)

**NEXUS** es un videojuego RPG táctico de supervivencia y plataforma didáctica desarrollado en **C# (.NET 10 / Windows Forms)** por **Sebastián Zubieta Quiroga** para la asignatura de **Programación II (Ingeniería de Sistemas — UNIFRANZ)**.

![Exploración táctica en NEXUS](docs/evidence/screenshots/04-exploration.png)

Documentos principales: [Despliegue](docs/deployment.md) · [Revisión de ingeniería](ENGINEERING_REVIEW.md) · [Arquitectura](docs/current-architecture.md) · [Modelo de datos](docs/data-model.md)

---

## 🚀 Release Candidate 1: guía rápida para QA

**Versión a evaluar:** [`v1.0.0-rc.1`](https://github.com/sebastianzq3/NEXUS/releases/tag/v1.0.0-rc.1) (versión interna del juego: 2.0.0). Notas: [docs/release-notes/v1.0.0-rc.1.md](docs/release-notes/v1.0.0-rc.1.md).

### Instalar y ejecutar (sin compilar)
1. Descarga **`NEXUS_Setup_v1.0.0-rc.1.exe`** desde [Releases](https://github.com/sebastianzq3/NEXUS/releases) (Windows 10/11 de 64 bits; incluye .NET, no hace falta instalar nada más).
2. Ejecútalo. Windows SmartScreen puede avisar porque el instalador no está firmado: **Más información → Ejecutar de todas formas**. Sin permisos de administrador elige *Instalar solo para mí*.
3. Abre NEXUS desde el menú Inicio. Alternativa sin instalar: descarga `NEXUS_v1.0.0-rc.1_portable_win-x64.zip`, descomprímelo y abre `NEXUS.exe`.

El instalador está **conectado a GitHub**: lo genera GitHub Actions al publicar cada Release, y el juego consulta GitHub Releases al iniciar y avisa en el pie de la pantalla de perfiles si hay una versión nueva.

### Datos de prueba
- **Modo JSON (predeterminado):** no necesita base de datos ni usuarios. Escribe un nombre en *Nuevo explorador* y completa la edad (mínimo 18) y regístralo. Las partidas se guardan en `%LocalAppData%\NEXUS\Saves`.
- **Modo SQL Server (opcional):** con SQL Server Express (`.\SQLEXPRESS`) ejecuta desde el código fuente `database\run_scripts.ps1` (ver la sección *Base de datos*). Crea `NexusDB` con las 28 preguntas; se entra con la cuenta de Windows, sin contraseña.
- No hay contraseñas en el repositorio. Las cuentas SQL de jugadores se crean con `create_player.ps1`, que pide la contraseña sin mostrarla.

### Guion sugerido de pruebas
1. Registra un explorador y entra en **Modo Exploración**. Muévete con `WASD`, flechas o clic.
2. Recoge restos y núcleos, pelea en un combate (ligero, pesado, bloqueo, escape) y responde una trivia de C#.
3. Usa inventario y tienda en el campamento; vuelve con `ESPACIO` sobre la Base.
4. **Guardar y continuar:** cierra la aplicación a mitad de una expedición, ábrela y carga el perfil: debes seguir en la misma casilla con el mismo mapa e inventario.
5. CRUD de perfiles: crear, cargar, registrar un nombre repetido (pide confirmación) y purgar un perfil (no reaparece al cerrar).
6. Abre el **Atlas de Realidades** y su **historial de incursiones**.
7. En modo SQL Server: **Administración de preguntas** (crear, editar y activar o desactivar preguntas).

### Juego en red local (SQL Server compartido): experimental
Un equipo con SQL Server sirve la base y cada jugador se conecta desde su PC. Requiere TCP 1433 habilitado, autenticación mixta y una cuenta por jugador (`database\create_player.ps1 -Usuario <nombre>`). En el juego, **Configurar cadena** con `Server=tcp:<IP-del-servidor>,1433;Database=NexusDB;User ID=<usuario>;Encrypt=True;TrustServerCertificate=True;` y la contraseña en su campo. Este escenario **no se ha probado** entre varios equipos (ver limitaciones).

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

**Publicación automática:** [`.github/workflows/release.yml`](.github/workflows/release.yml) ejecuta las pruebas en cada push. Al subir una etiqueta `v*` genera el instalador y el ZIP portátil y crea la Release en GitHub con sus huellas SHA-256:

```powershell
git tag v1.0.0-rc.1
```
```powershell
git push origin v1.0.0-rc.1
```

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
 ┣ 📂 .github/workflows/            # CI y publicación de Releases con instalador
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

## ⚠️ Errores y limitaciones conocidas
Los problemas abiertos están en [Issues](https://github.com/sebastianzq3/NEXUS/issues).

- El juego en red (varios equipos contra un SQL Server compartido), los scripts de Linux y la autenticación de SQL Server **no se han probado** en un servidor real.
- La instalación en un equipo limpio sigue pendiente de comprobar ([lista de pruebas](docs/clean-install-testing.md)).
- El instalador no está firmado: SmartScreen muestra una advertencia.
- Los jugadores que comparten una misma cuenta de base de datos ven los mismos perfiles: cada persona necesita su cuenta.
- Cada guardado en SQL Server envía el historial completo de incursiones.
- No hay actualización automática: el juego avisa de la nueva versión y abre la página de descarga.
- La etiqueta de la Release (`v1.0.0-rc.1`) no coincide con la versión interna del juego (2.0.0), que se mantiene por compatibilidad con la base de datos.
- La interfaz no tiene pruebas automatizadas y `Form1.cs` sigue concentrando los modales.

---

*Desarrollado por **Sebastián Zubieta Quiroga** — Ingeniería de Sistemas, UNIFRANZ Cochabamba. Asignatura: Programación II.*
