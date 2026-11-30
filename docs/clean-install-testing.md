# Protocolo de Pruebas de Instalación en Entorno Limpio — NEXUS

## 1. Objetivo
Validar que el instalador `NEXUS_Setup_v2.0.0.exe` funciona de manera autónoma (*self-contained*) en un equipo Windows limpio (sin Visual Studio, sin .NET SDK y sin Runtime de .NET preinstalado), verificando permisos de escritura, carga de recursos gráficos, módulo didáctico C# y desinstalación limpia.

> **Antes de probar:** genera el instalador con `src/scripts/publish.ps1` (necesita Inno Setup 6 o 7). Se compiló correctamente el 30/11/2026, pero las casillas siguientes están **sin ejecutar** para la versión 2.0.0.

## 2. Preparación del Entorno Limpio (Windows Sandbox)
1. Abrir **Activar o desactivar las características de Windows** y marcar **Espacio aislado de Windows (Windows Sandbox)** (o iniciar una máquina virtual Windows 10/11 recién instalada).
2. Reiniciar si Windows lo solicita y abrir **Windows Sandbox**.
3. Copiar únicamente el archivo `installer\output\NEXUS_Setup_v2.0.0.exe` dentro del escritorio de Windows Sandbox.
4. Verificar en PowerShell dentro del Sandbox que `dotnet --version` no está instalado (confirmando entorno limpio).

## 3. Checklist de Verificación (QA)

| # | Caso de Prueba | Pasos a Ejecutar | Resultado Esperado | Estado |
| :-: | :--- | :--- | :--- | :-: |
| **1** | **Instalación sin dependencias** | Ejecutar `NEXUS_Setup_v2.0.0.exe`, aceptar ruta por defecto (`C:\Program Files\NEXUS`), marcar acceso directo en Escritorio y finalizar. | El asistente finaliza sin errores y sin solicitar descarga de .NET Runtime. | [ ] |
| **2** | **Accesos directos e ícono** | Inspeccionar Escritorio, Menú Inicio y la carpeta `C:\Program Files\NEXUS`. | El ejecutable `NEXUS.exe` y los accesos directos muestran el ícono hexagonal neón (`nexus_icon.ico`). | [ ] |
| **3** | **Pantalla de carga y recursos** | Iniciar NEXUS desde el acceso directo. | La pantalla de carga ocupa toda la pantalla durante unos 2,5 s con logo y créditos; después se abre el gestor de perfiles. | [ ] |
| **4** | **Persistencia en `%LocalAppData%`** | Crear un nuevo explorador, entrar a una expedición, moverse, volver al campamento, cerrar la app y volver a abrirla. | No aparece `UnauthorizedAccessException`. El archivo `.json` se crea en `%LocalAppData%\NEXUS\Saves` y el perfil se recarga intacto. | [ ] |
| **5** | **Juego, combate y trivia** | Moverse con teclado y clic, recoger restos, combatir y abrir 3 veces **Recuperar energía** (acierto, fallo y tiempo agotado). | Figuras y animaciones correctas; barras de paneles actualizadas; +5 E al acertar, +1 E (y -15 % si la estabilidad es 50 % o menos) al fallar o expirar. | [ ] |
| **6** | **Ventana** | Minimizar, restaurar, arrastrar, redimensionar hasta el mínimo, maximizar y cerrar. | Los controles se reacomodan sin solaparse ni recortar texto; al cerrar se guarda la partida. | [ ] |
| **7** | **Sonido** | Jugar con el volumen activo, silenciar, reiniciar y dejar el juego en reposo un minuto. | Los efectos suenan; el silencio y el volumen se conservan; en reposo no hay sonidos repetitivos. | [ ] |
| **8** | **Desinstalación limpia** | Ir a *Configuración → Aplicaciones instaladas* y desinstalar NEXUS. | Se eliminan accesos directos y `C:\Program Files\NEXUS`; las partidas en `%LocalAppData%` permanecen. | [ ] |
| **9** | **Continuidad** | Cerrar a mitad de una expedición y volver a cargar. | Mismo mapa, posición, energía y objetivo. | [ ] |
| **10** | **Segunda copia** | Abrir NEXUS dos veces. | La segunda avisa que ya está abierto. | [ ] |

## 4. Evidencias Recomendadas para la Entrega
- Captura de `NEXUS_Setup_v2.0.0.exe` ejecutándose en Windows Sandbox.
- Captura de la pantalla de carga y de una trivia de C# con explicación didáctica visible.
- Captura del directorio `%LocalAppData%\NEXUS\Saves` mostrando el archivo `.json` generado.