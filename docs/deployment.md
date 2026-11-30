# Guía de despliegue de NEXUS 2.0

NEXUS es una aplicación de escritorio que se conecta directamente a SQL Server. No necesita servidor web ni API.

| Pieza | Dónde se instala |
| :--- | :--- |
| SQL Server y base `NexusDB` | Servidor (máquina virtual en Proxmox, o un equipo Windows) |
| `NEXUS_Setup_v2.0.0.exe` | Cada PC de jugador con Windows 10/11 de 64 bits |

> **Estado de verificación (30/11/2026):** los scripts SQL, `run_scripts.ps1`, las copias y la restauración se probaron en SQL Server 2025 Express sobre **Windows**. Los scripts de `deploy/linux` solo pasaron la revisión de sintaxis: **no se han ejecutado en un servidor Linux**.

---

## 1. Servidor en Ubuntu Server 24.04 (Proxmox)

### 1.1. Máquina virtual
2 vCPU (1 socket × 2 núcleos), 4 GB de RAM, 40 GB en disco VirtIO con ext4, red VirtIO con IP fija. La justificación está en [ENGINEERING_REVIEW.md](../ENGINEERING_REVIEW.md#misión-03--infrastructure-request).

### 1.2. Instalación
Copia el repositorio al servidor y, desde `deploy/linux`:

```bash
chmod +x *.sh
sudo RED_CLIENTES=192.168.1.0/24 RED_ADMIN=192.168.1.10 ./install_sqlserver.sh
./deploy_database.sh
sudo ./configure_tls.sh nexus-db.mi-red.local 192.168.1.50
./create_player.sh ana
sudo ./backup.sh --programar
```

Cambia las direcciones y el nombre por los de tu red.

| Script | Qué hace |
| :--- | :--- |
| `install_sqlserver.sh` | Repositorios de Microsoft, SQL Server 2025 Express, `sqlcmd` y cortafuegos `ufw`. Pide aceptar la licencia y la contraseña de `sa` |
| `deploy_database.sh` | Crea o actualiza `NexusDB` y ejecuta la comprobación final |
| `create_player.sh <usuario> [rol]` | Crea una cuenta de jugador (`nexus_app`) o editor (`nexus_editor`) |
| `configure_tls.sh` | Instala un certificado y exige cifrado |
| `backup.sh [--programar]` | Copia inmediata o diaria; conserva 14 días |
| `restore.sh [--comprobar] <archivo>` | Comprueba una copia en una base aparte, o restaura `NexusDB` |

Las órdenes de instalación siguen la [guía de Microsoft para Ubuntu](https://learn.microsoft.com/sql/linux/quickstart-install-connect-ubuntu). La compatibilidad de Ubuntu 24.04 con SQL Server 2025 requiere la actualización acumulativa 1 o posterior.

### 1.3. Certificado
Con el certificado autofirmado, `configure_tls.sh` deja `nexus-db.cer` en la carpeta del repositorio. Cada PC cliente debe importarlo en **Entidades de certificación raíz de confianza**. Para una prueba rápida se puede usar `TrustServerCertificate=True`, que cifra pero no verifica la identidad del servidor.

---

## 2. Alternativa: servidor o equipo único con Windows

```powershell
powershell -ExecutionPolicy Bypass -File .\database\run_scripts.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File .\database\create_player.ps1 -Usuario ana
```

```powershell
powershell -ExecutionPolicy Bypass -File .\deploy\windows\backup.ps1 -Comprobar
```

- Para aceptar conexiones de otros equipos hay que habilitar en SQL Server el protocolo **TCP/IP** con el puerto 1433, la **autenticación mixta** y una regla de entrada en el cortafuegos de Windows.
- Para programar la copia diaria usa el Programador de tareas con `backup.ps1`.
- Si la comprobación (`-Comprobar`) encuentra ya una base `NexusDB_Verificacion`, se detiene sin tocarla.

---

## 3. Actualizar desde la versión 1.x

1. Haz una copia de seguridad de `NexusDB`.
2. Ejecuta `run_scripts.ps1` (o `deploy_database.sh`). Los datos se conservan.
3. Instala NEXUS 2.0 en todos los equipos: la versión 1.x deja de funcionar contra el esquema 2.
4. Los perfiles anteriores quedan a nombre de **quien ejecutó el script** (normalmente `dbo`). Para entregar uno a la cuenta de un jugador, el administrador ejecuta:

```sql
UPDATE NexusDB.dbo.T_Jugadores SET Propietario = N'ana' WHERE Nombre = N'Nombre del explorador';
```

Las partidas JSON de la versión 1.x se cargan sin cambios.

---

## 4. Equipos cliente

1. Genera el instalador en el equipo de desarrollo:

```powershell
powershell -ExecutionPolicy Bypass -File .\src\scripts\publish.ps1
```

2. Distribuye `src/installer/output/NEXUS_Setup_v2.0.0.exe` junto con su SHA-256. No está firmado: Windows puede mostrar un aviso de SmartScreen.
3. En el juego abre **Configurar cadena** e introduce:

```text
Server=tcp:<servidor>,1433;Database=NexusDB;User ID=<usuario>;Encrypt=True;TrustServerCertificate=False;
```

La contraseña va en su propio campo. Se guarda cifrada (DPAPI) en `%LocalAppData%\NEXUS\sql_connection.dat`.

4. Selecciona **SQL Server relacional** y pulsa **Probar conexión**.

---

## 5. Seguridad

- No uses `sa` en el juego: solo para administrar.
- Cada persona necesita su cuenta: los perfiles se separan por usuario de base de datos.
- `nexus_app` solo ejecuta los procedimientos del juego; no puede leer ni modificar tablas directamente.
- No expongas el puerto 1433 a internet. Usa la red académica o una VPN.
- Copia los archivos `.bak` fuera de la máquina virtual.

---

## 6. Datos y diagnóstico en el cliente

| Ruta (`%LocalAppData%\NEXUS`) | Contenido |
| :--- | :--- |
| `Saves\` | Partidas JSON y sus respaldos `.bak` |
| `Pending\` | Guardados aún sin confirmar; se envían al volver a conectar |
| `Logs\` | Errores, un archivo por mes |
| `sql_connection.dat` | Conexión cifrada |
| `audio.json` | Volumen y silencio |

La variable de entorno `NEXUS_DATA_DIR` permite usar otra carpeta de datos.

| Mensaje | Qué revisar |
| :--- | :--- |
| «La base de datos usa un esquema anterior» o «no está actualizada o faltan permisos» | Ejecutar el despliegue y comprobar el rol de la cuenta |
| Error de red o instancia | Servicio activo, puerto 1433, cortafuegos y nombre del servidor |
| Error de certificado | Importar el certificado o revisar el nombre usado en la conexión |
| «Guardado pendiente» | El juego sigue; se sincroniza en el siguiente guardado o al reabrir |

---

## 7. Lista de aceptación

- [ ] `deploy_database.sh` termina con todas las comprobaciones en `OK`.
- [ ] Un equipo cliente registra, guarda, cierra y continúa una partida.
- [ ] Dos cuentas distintas no ven los perfiles de la otra.
- [ ] Una cuenta de jugador no puede abrir el editor de preguntas.
- [ ] `restore.sh --comprobar` restaura una copia.
- [ ] El puerto 1433 no responde fuera de la red autorizada.
- [ ] Se completa la [prueba de instalación limpia](clean-install-testing.md).
