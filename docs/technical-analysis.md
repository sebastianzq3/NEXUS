# Análisis Técnico: Alternativas, Decisiones y Verificación Tecnológica

## 1. Introducción y Contexto del Problema
El proyecto **NEXUS** evolucionó desde su prototipo en consola (H3) hacia un videojuego gráfico animado en **C# (.NET 10 / Windows Forms)** con enfoque didáctico, instalador autónomo, persistencia en **JSON o Microsoft SQL Server**, interfaz propia a pantalla completa y sistema de sonido.

Este documento evalúa las alternativas analizadas, justifica las decisiones implementadas, recoge las fuentes de referencia y documenta la verificación crítica de la información obtenida con apoyo de Inteligencia Artificial.

---

## 2. Evaluación de Alternativas Técnicas

### 2.1. Capa de Presentación (Interfaz Gráfica)

| Alternativa Evaluada | Ventajas | Desventajas | Veredicto |
| :--- | :--- | :--- | :--- |
| **Windows Forms + GDI+ (`BufferedCanvas`)** | Integración nativa con .NET 10; control directo de pintado 2D (`PaintEventArgs`) ideal para grilla $40 \times 20$ y animaciones ligeras; cumple el requisito contractual de la asignatura. | Renderizado por CPU; requiere doble búfer explícito y gestión manual (`Dispose`) de pinceles, fuentes y temporizadores para evitar parpadeo y fugas de memoria. | **SELECCIONADA** |
| **WPF (Windows Presentation Foundation)** | Aceleración por hardware (DirectX) y separación declarativa con XAML/MVVM. | Curva de configuración mayor; no se alinea con el requerimiento específico de Windows Forms establecido para el proyecto. | **DESCARTADA** |
| **Consola Avanzada (`Spectre.Console`)** | Mantiene la estética retro original de H3 y es multiplataforma. | Sin interacción fluida por ratón, sin animaciones gráficas reales ni identidad visual mediante assets PNG/ICO. | **DESCARTADA** |

---

### 2.2. Estrategia de Animación 2D en Windows Forms

| Alternativa Evaluada | Ventajas | Desventajas | Veredicto |
| :--- | :--- | :--- | :--- |
| **Un `Timer` de UI a ~30 FPS (33 ms) + GDI+ en `BufferedCanvas`** | Movimiento interpolado suave, pulsos neón, *scanline* y partículas sin crear múltiples controles; cero parpadeo gracias a `DoubleBuffered = true`. | Requiere liberar recursos GDI+ con `using` en cada `OnPaint` y detener el temporizador en `FormClosing`. | **SELECCIONADA** |
| **Matriz de 800 `PictureBox` / `Button`** | Sencillo de conceptualizar inicialmente. | Agotamiento de manejadores de ventana (*GDI Handle exhaustion*), alto consumo de RAM y parpadeo severo al redibujar. | **DESCARTADA** |
| **Motor de Juegos Externo (MonoGame / Godot)** | Rendimiento gráfico superior por GPU. | Rompe la restricción de utilizar Windows Forms estándar y exige reescribir por completo los modales administrativos. | **DESCARTADA** |

---

### 2.3. Ruta de Almacenamiento Local y Estrategia de Persistencia

| Alternativa Evaluada | Ventajas | Desventajas | Veredicto |
| :--- | :--- | :--- | :--- |
| **JSON en `%LocalAppData%\NEXUS\Saves`** | Compatible con instalaciones en `C:\Program Files\NEXUS` (sin errores UAC); sin dependencias externas; migración automática desde `Saves/` local. | Sin soporte multiusuario concurrente ni consultas relacionales. | **IMPLEMENTADA** |
| **JSON en carpeta relativa `"Saves"` junto al `.exe`** | Fácil de ubicar en desarrollo dentro de `bin\Debug`. | Falla con `UnauthorizedAccessException` al instalar el software en `Program Files` como usuario estándar. | **DESCARTADA (Sustituida)** |
| **SQL Server + ADO.NET (`Microsoft.Data.SqlClient`)** | Integridad referencial en 3FN, transacciones ACID (`SqlTransaction`), control total de consultas parametrizadas y soporte para banco centralizado de preguntas C#. | Requiere servicio SQL Server activo; mayor volumen de código de mapeo frente a un ORM. | **IMPLEMENTADA (Hito 4)** |
| **Entity Framework Core (EF Core)** | Mapeo automático ORM y migraciones *Code-First*. | Mayor sobrecarga de memoria y abstracción menos transparente para demostrar control SQL y transacciones manuales en Programación II. | **DESCARTADA** |

---

### 2.4. Empaquetado y Distribución del Instalador (`.exe`)

| Alternativa Evaluada | Ventajas | Desventajas | Veredicto |
| :--- | :--- | :--- | :--- |
| **`dotnet publish` Self-Contained (`win-x64`, ReadyToRun) + Inno Setup** | Funciona en cualquier PC Windows limpia sin requerir .NET Runtime preinstalado; genera un único instalador profesional (`NEXUS_Setup_v2.0.0.exe`) con accesos directos, ícono y desinstalador limpio. | Tamaño mayor del ejecutable final al incluir el runtime embebido (~60–90 MB comprimido). | **SELECCIONADA** |
| **Publicación *Framework-Dependent* en archivo `.zip`** | Peso mínimo (pocos megabytes). | Falla si la PC destino no tiene instalado exactamente `.NET 10 Desktop Runtime`; experiencia menos profesional sin asistente ni desinstalador. | **DESCARTADA** |
| **ClickOnce / MSIX** | Integración directa con Visual Studio y actualizaciones automáticas. | Exige certificados de firma digital de confianza para evitar bloqueos en equipos limpios fuera de entorno corporativo. | **DESCARTADA** |

---

### 2.5. Barras, botones y ventana

| Alternativa Evaluada | Ventajas | Desventajas | Veredicto |
| :--- | :--- | :--- | :--- |
| **`ProgressBar` y botones nativos** | Sin código propio. | Colores y estilo impuestos por Windows; rompen la estética. | **DESCARTADA** |
| **Barras con paneles anidados (`NexusBar`) y botones pintados con GDI+** | Control total de color y tamaño; escalan con la ventana. | Código propio que mantener. | **SELECCIONADA** |
| **Ventana con borde nativo y tamaño fijo** | Comportamiento estándar sin código. | No ocupa toda la pantalla ni se adapta a otras resoluciones. | **DESCARTADA** |
| **`FormBorderStyle.None` con barra de título propia y diseño recalculado** | Pantalla completa coherente; se adapta desde 1024 × 600. | Hay que implementar arrastre, redimensionado y botones. | **SELECCIONADA** |

---

### 2.6. Sonido

| Alternativa Evaluada | Ventajas | Desventajas | Veredicto |
| :--- | :--- | :--- | :--- |
| **`System.Media.SoundPlayer`** | Incluido en .NET. | Un sonido a la vez y sin volumen propio. | **DESCARTADA** |
| **Mezclador propio sobre `waveOut` + MCI para MP3** | Superpone efectos, volumen y silencio, sin paquetes externos. | Usa interoperabilidad con `winmm.dll`. | **SELECCIONADA** |
| **Biblioteca externa de audio** | Más formatos y efectos. | Dependencia adicional en el instalador. | **DESCARTADA** |

---

## 3. Decisiones Arquitectónicas Recomendadas y Aplicadas
1. **Separación de Temporizadores y Ciclo de Vida Seguro:** `timerAnimacion` (33 ms) queda restringido al renderizado en `BufferedCanvas`, mientras `timerIris` (1200 ms) gestiona la amenaza y los modales (Combate y Trivia C#) manejan sus propios temporizadores efímeros con liberación obligatoria en `FormClosed`.
2. **Desacoplamiento del Módulo Didáctico:** La lógica de preguntas reside en `NEXUS.Core/Questions/CSharpQuestionBank.cs` con barajado **Fisher-Yates** y puede cargar el catálogo desde `T_Preguntas_CSharp` sin cambiar el modal.
3. **Resiliencia de Recursos Gráficos:** Todos los recursos de `Assets/` se cargan desde `AppContext.BaseDirectory` con captura segura de excepciones y respaldo dibujado en GDI+, evitando caídas si un archivo gráfico se mueve o elimina.
4. **Automatización de publicación:** `src/scripts/publish.ps1` → `src/installer/NEXUS_Setup.iss` → [clean-install-testing.md](clean-install-testing.md).
5. **Dominio separado y pruebas:** las reglas y la persistencia viven en `NEXUS.Core`, de modo que se prueban sin abrir ventanas.

---

## 3.1. Decisiones de la versión 2.0

| Necesidad | Alternativa descartada | Elegida | Motivo |
| :--- | :--- | :--- | :--- |
| No congelar la ventana al guardar | Guardar de forma síncrona con espera corta | Cola en segundo plano con copia local | No bloquea y no pierde cambios |
| Separar jugadores | Filtrar por un identificador enviado por el cliente | Dueño según `USER_NAME()` en el servidor | El cliente no puede suplantar a otro |
| Permisos mínimos | Permisos directos sobre tablas | Solo `EXECUTE` sobre procedimientos | Menor superficie |
| Pruebas | Marco externo (xUnit, MSTest) | Ejecutor propio | No añade descargas ni paquetes |

---

## 4. Fuentes Técnicas y Bibliografía de Referencia
1. **Microsoft Learn — Windows Forms & GDI+:** Documentación sobre `DoubleBuffered`, `ControlStyles.OptimizedDoubleBuffer`, `PaintEventArgs` y liberación de objetos `IDisposable` (`Pen`, `Brush`, `Font`).  
   URL: `https://learn.microsoft.com/dotnet/desktop/winforms/`
2. **Microsoft Learn — .NET Application Publishing (`dotnet publish`):** Guías oficiales sobre despliegues *self-contained*, identificadores de runtime (`win-x64`) y compilación *ReadyToRun*.  
   URL: `https://learn.microsoft.com/dotnet/core/deploying/`
3. **Microsoft Learn — ADO.NET (`Microsoft.Data.SqlClient`):** Buenas prácticas de ejecución asíncrona (`OpenAsync`, `ExecuteReaderAsync`) y manejo de transacciones `SqlTransaction`.  
   URL: `https://learn.microsoft.com/sql/connect/ado-net/`
4. **JRSoftware — Inno Setup Documentation:** Referencia oficial de directivas `[Setup]`, `[Files]`, `[Icons]`, `[Run]` y constante `{autopf}` para instaladores Windows de 64 bits.  
   URL: `https://jrsoftware.org/ishelp/`
5. **Martin, Robert C. — *Clean Architecture*:** Separación de intereses (SoC) y desacoplamiento entre presentación, lógica de dominio y persistencia.

---

## 5. Protocolo de Verificación de Información Obtenida con IA
Cada propuesta técnica asistida por IA fue sometida a validación práctica antes de integrarse al repositorio:

### 5.1. Verificación de Permisos de Escritura en `C:\Program Files`
- **Riesgo detectado:** El código original guardaba las partidas en `"Saves"` (ruta relativa junto al `.exe`), y una primera configuración del instalador no contemplaba restricciones UAC de Windows.
- **Prueba de verificación:** Al instalar en `{autopf}\NEXUS`, Windows restringe la escritura de usuarios estándar dentro de `Program Files`, provocando `UnauthorizedAccessException` al guardar perfiles JSON.
- **Corrección aplicada:** Se redirigió el almacenamiento a `Environment.SpecialFolder.LocalApplicationData` (`%LocalAppData%\NEXUS\Saves`) con migración automática de partidas locales y se incorporó su validación explícita en [clean-install-testing.md](clean-install-testing.md).

### 5.2. Verificación de Consumo de Memoria en Animación GDI+ a 30 FPS
- **Hallazgo de IA verificado:** Se propuso crear instancias de `SolidBrush`, `Pen` y `Font` en cada tick del `Paint` (30 veces por segundo) para partículas y textos flotantes.
- **Prueba de verificación:** Sin liberación explícita, GDI+ acumula manejadores nativos no administrados hasta degradar la interfaz.
- **Corrección aplicada:** Los pinceles y lápices del mapa se reutilizan y liberan en `GeometricRenderer`; los demás recursos usan `using`, y los temporizadores y el logo se liberan al cerrar.

### 5.3. Llamadas a SQL Server y Coherencia Relacional
- **Hallazgo de IA evaluado:** Usar consultas asíncronas y guardar el inventario como JSON dentro de una columna `NVARCHAR(MAX)`.
- **Resultado:** El JSON embebido se descartó porque incumple 3FN; se crearon `T_Inventarios` y `T_Observaciones` con claves foráneas (ver [data-model.md](data-model.md)). Desde la versión 2.0 todas las llamadas son **asíncronas** y el guardado ocurre en segundo plano. El inventario viaja como JSON hasta el procedimiento, pero se almacena en filas.

### 5.4. Verificación del rediseño de interfaz y audio (30/11/2026)
Comprobaciones automáticas ejecutadas en el equipo de desarrollo (el programa de prueba no forma parte del repositorio):
- Pintado del mapa a 1600 × 900: unos 14 ms por fotograma, por debajo de los 33 ms necesarios para 30 FPS, sin crecimiento de objetos GDI en 600 fotogramas.
- Revisión de controles fuera de su panel, solapados o con texto recortado en tamaños entre 1024 × 600 y 1600 × 900.
- En reposo no se reproduce ningún sonido; la alerta de I.R.I.S. suena una vez al despertar (antes se repetía de forma aleatoria mientras acechaba).
- Las partidas JSON creadas con la versión anterior se cargan sin cambios.

### 5.5. Verificación de la versión 2.0 (30/11/2026)
- 38 pruebas automatizadas correctas, incluidas 8 contra SQL Server en una base temporal.
- Escenarios sobre la interfaz: continuidad de partida, fallos anteriores, caída de la base durante el juego y recorrido de pantallas.
- Un bloqueo de unos 30 s observado en las pruebas resultó provocado por el programa de prueba (procesaba mensajes sin un bucle principal): con el bucle real de la aplicación no ocurre.
- Sin probar: scripts de Linux, conexión por red, autenticación de SQL Server e instalación en un equipo limpio.
