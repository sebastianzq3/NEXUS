# ENGINEERING REVIEW — NEXUS

**Jornada 01 — Engineering Review · ABC: Software Engineering Bootcamp 2026 (Lanzamiento)**
**Asignatura:** Programación II · **Fecha:** 30/11/2026 · **Autor:** Sebastián Zubieta Quiroga
**Producto revisado:** NEXUS 2.0.0 (`src/NEXUS.UI` y `src/NEXUS.Core`), correcciones posteriores al commit [`d9e30ec`](https://github.com/sebastianzq3/NEXUS/commit/d9e30ec)

---

## Resumen ejecutivo

La primera revisión se hizo sobre la versión 1.1 (commit `d9e30ec`) y encontró un cuelgue, fallos de perfiles y carencias para trabajar con un servidor. Este documento describe la versión 2.0, que los corrige.

| Área | Estado | Observación |
| :--- | :---: | :--- |
| Juego Windows Forms (.NET 10) | ✅ Funciona | Exploración, combate, trivia, inventario, tienda, Atlas, historial y sonido |
| Guardar y continuar (SQL Server y JSON) | ✅ Funciona | 25 de 25 datos iguales, incluidos mapa, posición y expedición en curso |
| Fallos de la primera revisión | ✅ Corregidos | Ver [qué se corrigió](#qué-se-corrigió) |
| Pruebas automatizadas | ✅ 38 de 38 | 30 sin base de datos y 8 contra SQL Server |
| Scripts de base de datos y copias | ✅ Probados en Windows | Actualización sin pérdida de datos y restauración comprobada |
| Instalador 2.0.0 | ⚠️ Generado | Falta probar la instalación en un equipo limpio |
| Servidor Linux y conexión por red | ❌ Sin probar | Los scripts solo pasaron la revisión de sintaxis |
| Infraestructura | 📝 Solicitada | 2 vCPU · 4 GB RAM · 40 GB, sujeta a autorización del docente |

**Conclusión:** NEXUS está preparado para instalarse en el servidor asignado y hacer la prueba de aceptación. No debe darse por desplegado hasta completar en ese servidor la [lista de aceptación](docs/deployment.md#7-lista-de-aceptación).

### Qué se corrigió

| Antes (versión 1.1) | Ahora (versión 2.0) |
| :--- | :--- |
| El Atlas colgaba la aplicación tras varios ciclos de cargar y salir | El Atlas se construye desde la partida y nunca busca celdas sin fin; abre en 127 ms tras 40 ciclos |
| Un perfil purgado reaparecía al cerrar | La sesión se descarta y guardar no vuelve a crear perfiles |
| Registrar un nombre repetido borraba el progreso | Pide confirmación (la respuesta por defecto es «No») |
| Nombres largos truncados y fusionados | Límite y validación de 50 caracteres |
| Guardar sin servidor congelaba la ventana 41,7 s y perdía el cambio | Guardado en segundo plano, copia local y sincronización posterior |
| No se guardaban el mapa ni la posición | La expedición se reanuda en la misma casilla |
| `T_Historial_Incursiones` sin uso | Historial registrado y visible en el juego |
| Preguntas editables solo con SQL | Pantalla de administración con permiso de editor |
| Cualquiera veía y eliminaba todos los perfiles | Cada usuario de base de datos ve solo los suyos |
| Contraseña visible y en texto plano | Oculta en pantalla y cifrada con DPAPI |
| Los scripts borraban las tablas | Son repetibles y conservan los datos |
| Dominio dentro de `Form1.cs`, sin pruebas | Biblioteca `NEXUS.Core` y 38 pruebas |
| Cerrar el combate o la trivia con `Alt+F4` evitaba la penalización | No se cierran sin resolver; el combate se reanuda al cargar |

### Alcance y método
- Solo cubre **NEXUS**; el proyecto semestral no forma parte de este documento.
- Las pruebas usaron bases temporales creadas con los scripts del repositorio (cambiando solo el nombre) y carpetas de datos temporales. La base `NexusDB` no se modificó.
- Un programa de prueba (no incluido en el repositorio) accionó los controles del juego y disparó sus clics por código. Para acortar las partidas fijó directamente algunos valores (vida, experiencia, fragmentos, puntos y casillas del mapa).
- Revisión y correcciones elaboradas con apoyo de IA (Claude Code); las pruebas se ejecutaron en el equipo del autor.

---

# MISIÓN 01 — Technical Assessment

| # | Conocimiento | Implementado | Fragmento |
| :-: | :--- | :---: | :--- |
| 1 | Lógica de programación | ✅ | Movimiento y consumo de energía |
| 2 | Arreglos y colecciones | ✅ | `List`, `Queue` y LINQ |
| 3 | Programación orientada a objetos | ✅ | Interfaz, herencia y polimorfismo |
| 4 | Formularios y eventos | ✅ | Suscripción de eventos y teclado |
| 5 | C# con SQL Server | ✅ | Guardado asíncrono y transaccional |

## 1. Lógica de programación: movimiento y energía

**Ubicación:** [`Expedition.cs`, líneas 49–57](src/NEXUS.Core/Domain/Expedition.cs#L49-L57) y [`Form1.cs`, líneas 435–451](src/NEXUS.UI/Form1.cs#L435-L451)

```csharp
public bool RegistrarPaso(Usuario cadete)
{
    ContadorPasos++;
    if (ContadorPasos < PasosPorEnergia) return false;

    cadete.Energia--;
    ContadorPasos = 0;
    return true;
}
```

```csharp
expedicion.X = nx;
expedicion.Y = ny;
expedicion.CombatePendiente = destino == 'Ж';
bool consumio = expedicion.RegistrarPaso(cadete);
Sonar(NexusSound.Step);

if (consumio && cadete.Energia <= 0 && destino != 'Φ')
{
    FinalizarExpedicion(ResultadoIncursion.Colapso);
    ActualizarHUD();
    canvasMapa.Invalidate();
    AgregarLog("¡ENERGÍA AGOTADA! Soporte vital colapsado. De vuelta en el campamento.", Color.Red);
    GuardarJuego();
    NexusDialog.Mostrar("¡ENERGÍA AGOTADA!\nEl soporte vital colapsó en medio de la exploración.\nSistemas de extracción de emergencia activados: has sido devuelto al campamento.",
        "SISTEMA DAÑADO", MessageBoxButtons.OK, MessageBoxIcon.Error);
    return;
}
```

**Qué hace:** al avanzar actualiza la posición, anota si hay un combate pendiente y cuenta el paso; cada tres resta un punto de energía. Si llega a cero (salvo que la casilla sea un núcleo, que permite recargar), cierra la expedición como colapso, guarda, avisa y sale del método.

**Por qué es importante:** es la regla central de riesgo y recompensa. La cuenta vive en el dominio, donde se prueba sin ventana, y la pantalla solo reacciona.

![Exploración del mapa](docs/evidence/screenshots/04-exploration.png)

## 2. Arreglos y colecciones: preguntas y mapa

**Ubicación:** [`CSharpQuestionBank.cs`, líneas 47–71](src/NEXUS.Core/Questions/CSharpQuestionBank.cs#L47-L71) y [`Reality.cs`, líneas 147–162](src/NEXUS.Core/Domain/Reality.cs#L147-L162)

```csharp
private void RellenarYBarajarCola()
{
    List<PreguntaCSharp> copia = new List<PreguntaCSharp>(todasLasPreguntas);

    // Algoritmo Fisher-Yates
    for (int i = copia.Count - 1; i > 0; i--)
    {
        int j = rnd.Next(i + 1);
        PreguntaCSharp temp = copia[i];
        copia[i] = copia[j];
        copia[j] = temp;
    }

    // Evitar repetición inmediata entre el final de una ronda y el inicio de la siguiente
    if (ultimaPregunta != null && copia.Count > 1 && ReferenceEquals(copia[0], ultimaPregunta))
    {
        PreguntaCSharp tmp = copia[0];
        copia[0] = copia[copia.Count - 1];
        copia[copia.Count - 1] = tmp;
    }

    colaBarajada.Clear();
    foreach (PreguntaCSharp p in copia)
        colaBarajada.Enqueue(p);
}
```

```csharp
// Casillas libres en orden aleatorio: si se agotan, se coloca lo que quepa.
Queue<(int X, int Y)> libres = new Queue<(int X, int Y)>(
    (from y in Enumerable.Range(3, Alto - 6)
     from x in Enumerable.Range(3, Ancho - 6)
     where MapaLocal[y, x] == '·'
     select (x, y))
    .OrderBy(_ => rnd.Next()));

void ColocarEntidad(char simbolo, int cantidad)
{
    for (int i = 0; i < cantidad && libres.Count > 0; i++)
    {
        var (x, y) = libres.Dequeue();
        MapaLocal[y, x] = simbolo;
    }
}
```

**Qué hace:** el primer fragmento copia una `List`, la mezcla con **Fisher-Yates** y la carga en una `Queue`. El segundo usa **LINQ** para obtener las casillas libres del arreglo bidimensional `char[,]`, las ordena al azar y reparte las entidades hasta agotar la cola.

**Por qué es importante:** aparecen todas las preguntas antes de repetir, y poblar el mapa termina siempre, con cualquier nivel (antes podía no encontrar casilla libre).

![Pregunta de C#](docs/evidence/screenshots/07-quiz.png)

## 3. Programación orientada a objetos

**Ubicación:** [`Entities.cs`, líneas 8–46](src/NEXUS.Core/Domain/Entities.cs#L8-L46) y [`Entities.cs`, líneas 117–125](src/NEXUS.Core/Domain/Entities.cs#L117-L125)

```csharp
public interface ICombatiente
{
    string Nombre { get; }
    int Vida { get; }
    bool EstaVivo { get; }

    /// <summary>Daño que produce un ataque del tipo indicado.</summary>
    int CalcularDaño(TipoAtaque tipo);

    /// <summary>Aplica un golpe y devuelve el daño realmente recibido.</summary>
    int RecibirDaño(int daño);
}

public abstract class Entidad : ICombatiente
{
    public string Nombre { get; set; }

    // VidaMax debe declararse antes que Vida: al leer un JSON se asignan en este orden.
    public int VidaMax { get; set; }
    private int _vida;
    public int Vida
    {
        get { return _vida; }
        set { _vida = value < 0 ? 0 : (value > VidaMax ? VidaMax : value); }
    }
    public int DañoBase { get; set; }

    [JsonIgnore]
    public bool EstaVivo => Vida > 0;

    public virtual int CalcularDaño(TipoAtaque tipo) => DañoBase;

    public virtual int RecibirDaño(int daño)
    {
        int aplicado = Math.Max(0, daño);
        Vida -= aplicado;
        return aplicado;
    }
}
```

```csharp
// En la clase Usuario : Entidad
public override int CalcularDaño(TipoAtaque tipo)
    => tipo == TipoAtaque.Pesado ? (int)(DañoBase * 2.5) : base.CalcularDaño(tipo);

public override int RecibirDaño(int daño)
{
    if (EnGuardia) daño /= 2;
    EnGuardia = false;
    return base.RecibirDaño(daño);
}
```

**Qué hace:** la interfaz `ICombatiente` define lo que sabe hacer un combatiente; la clase abstracta `Entidad` reúne los datos comunes y **encapsula** la vida dentro de su rango; `Usuario` y `Enemigo` **heredan** de ella. `Usuario` **redefine** el daño (golpe pesado) y la forma de recibirlo (guardia).

**Por qué es importante:** el motor de combate llama a los mismos métodos para ambos y cada clase responde a su manera.

![Combate entre Usuario y Enemigo](docs/evidence/screenshots/06-combat.png)

## 4. Formularios y eventos en Windows Forms

**Ubicación:** suscripciones en [`Form1.cs`, líneas 269–271](src/NEXUS.UI/Form1.cs#L269-L271) y [`Form1.cs`, línea 302](src/NEXUS.UI/Form1.cs#L302); manejador en [`Form1.cs`, líneas 368–387](src/NEXUS.UI/Form1.cs#L368-L387)

```csharp
// Suscripción de eventos (ConfigurarEventos)
this.btnCargarPerfil.Click += BtnCargarPerfil_Click;
this.btnCrearPerfil.Click += BtnCrearPerfil_Click;
this.btnPurgarPerfil.Click += BtnPurgarPerfil_Click;
// ...
this.KeyDown += Form1_KeyDown;
```

```csharp
private void Form1_KeyDown(object sender, KeyEventArgs e)
{
    if (!pnlJuego.Visible || !enExpedicion) return;

    int nx = px, ny = py;
    if (e.KeyCode == Keys.W || e.KeyCode == Keys.Up) ny--;
    else if (e.KeyCode == Keys.S || e.KeyCode == Keys.Down) ny++;
    else if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) nx--;
    else if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) nx++;
    else if (e.KeyCode == Keys.Space)
    {
        IntentarVolverAlCampamento();
        e.Handled = true;
        return;
    }
    else return;

    e.Handled = true;
    ProcesarMovimiento(nx, ny);
}
```

**Qué hace:** asocia los botones de perfiles y el teclado con sus manejadores. `Form1_KeyDown` solo actúa durante una expedición, traduce `W A S D` o las flechas a una casilla destino, usa `ESPACIO` para volver al campamento y marca la tecla como atendida.

**Por qué es importante:** es la entrada principal del jugador; las reglas quedan en métodos separados. La versión 2.0 añade el formulario de administración de preguntas, también basado en eventos.

![Administración de preguntas](docs/evidence/screenshots/19-question-editor.png)

## 5. Integración de C# con SQL Server

**Ubicación:** [`SqlGameRepository.cs`, líneas 211–212](src/NEXUS.Core/Persistence/SqlGameRepository.cs#L211-L212), [`SqlGameRepository.cs`, líneas 278–282](src/NEXUS.Core/Persistence/SqlGameRepository.cs#L278-L282) y el procedimiento en [`03_stored_procedures.sql`, líneas 158–169](database/03_stored_procedures.sql#L158-L169)

```csharp
await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_GuardarPartida");
// ... (parámetros tipados del jugador, la realidad y la expedición)
SqlParameter resultado = new SqlParameter("@Resultado", SqlDbType.Int) { Direction = ParameterDirection.Output };
comando.Parameters.Add(resultado);

await comando.ExecuteNonQueryAsync(cancelacion).ConfigureAwait(false);
return (ResultadoGuardado)Convert.ToInt32(resultado.Value);
```

```sql
BEGIN TRY
    BEGIN TRANSACTION;

    -- El bloqueo impide que dos guardados del mismo perfil se crucen.
    SELECT @JugadorId = j.PK_JugadorId, @RevisionActual = p.Revision
    FROM dbo.T_Jugadores j WITH (UPDLOCK, HOLDLOCK)
    LEFT JOIN dbo.T_Partidas_Activas p ON j.PK_JugadorId = p.FK_JugadorId
    WHERE j.Propietario = USER_NAME() AND j.Nombre = @Nombre;

    IF @Modo = 0 AND @JugadorId IS NULL SET @Resultado = 2;
    ELSE IF @Modo = 1 AND @JugadorId IS NOT NULL SET @Resultado = 3;
    ELSE IF @Modo = 0 AND ISNULL(@RevisionActual, 0) > @Revision SET @Resultado = 1;
-- ... (jugador, partida, inventario, pistas e historial)
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH
```

**Qué hace:** abre la conexión con ADO.NET de forma **asíncrona** y llama a un procedimiento con parámetros. El procedimiento bloquea el perfil, rechaza copias antiguas y guarda todo en **una transacción**; ante un error deshace los cambios.

**Por qué es importante:** la ventana no espera al servidor, no quedan partidas a medias y la aplicación no necesita permisos sobre las tablas.

![Partida recuperada desde SQL Server](docs/evidence/engineering-review/save-03-game-restored.png)

## Mejoras pendientes de la Misión 01

1. Dividir `Form1.cs`: los modales (combate, inventario, trivia, tienda) pueden ser formularios propios.
2. Las pruebas automatizadas cubren el dominio y la persistencia; la interfaz no tiene pruebas en el repositorio.
3. Mientras hay una operación en la pantalla de perfiles, sus rótulos se ven atenuados.
4. Automatizar compilación y pruebas al subir cambios.

---

# MISIÓN 02 — Database Assessment

**Motor:** Microsoft SQL Server 2025 Express 17.0.1000.7 · **Base:** `NexusDB`, esquema versión 2 · Scripts en [`database/`](database/)

## Tablas existentes

| Tabla | Contenido | Relación |
| :--- | :--- | :--- |
| `T_Jugadores` | Perfil, dueño, progreso y mejoras | Principal; único por `(Propietario, Nombre)` |
| `T_Partidas_Activas` | Vida, recursos, realidad, mapa, posición y expedición | 1:1 con el jugador |
| `T_Inventarios` | Objetos de la mochila | 1:N |
| `T_Observaciones` | Pistas de la realidad | 1:N |
| `T_Historial_Incursiones` | Incursiones terminadas | 1:N |
| `T_Preguntas_CSharp` | Catálogo del módulo didáctico (28 iniciales) | Independiente |
| `T_Version_Esquema` | Versión aplicada | Independiente |

Estructura leída de la base temporal:

```text
Tabla                     Columnas  CHECK  FK
T_Historial_Incursiones         11      2   1
T_Inventarios                    7      2   1
T_Jugadores                     18      7   0
T_Observaciones                  4      0   1
T_Partidas_Activas              26      8   1
T_Preguntas_CSharp              13      2   0
T_Version_Esquema                3      0   0
Procedimientos almacenados: 9
```

## Matriz CRUD

**Sí:** comprobado en esta revisión · **N/A:** no es necesario.

| Tabla | Create | Read | Update | Delete |
| :--- | :---: | :---: | :---: | :---: |
| `T_Jugadores` | Sí | Sí | Sí | Sí |
| `T_Partidas_Activas` | Sí | Sí | Sí | Sí (cascada) |
| `T_Inventarios` | Sí | Sí | N/A (se reemplaza) | Sí |
| `T_Observaciones` | Sí | Sí | N/A (se reemplaza) | Sí |
| `T_Historial_Incursiones` | Sí | Sí | N/A (no se modifica) | Sí (cascada) |
| `T_Preguntas_CSharp` | Sí (editor) | Sí | Sí (editor) | N/A (se desactiva) |
| `T_Version_Esquema` | Sí (script) | Sí | N/A | N/A |

## Operaciones

| Operación del juego | Implementación | Estado |
| :--- | :--- | :---: |
| Registrar explorador | `sp_GuardarPartida` (crear o reemplazar) | ✅ |
| Listar perfiles | `sp_ListarPerfiles` | ✅ |
| Continuar partida | `sp_CargarPartidaPorNombre` (4 conjuntos de resultados) | ✅ |
| Guardar partida | `sp_GuardarPartida` (actualizar), en segundo plano | ✅ |
| Purgar perfil | `sp_EliminarPerfil` con `ON DELETE CASCADE` | ✅ |
| Ver historial y Atlas | Datos cargados con la partida | ✅ |
| Migrar partidas JSON | Crea los perfiles; pregunta antes de reemplazar | ✅ |
| Leer preguntas | `sp_ObtenerPreguntasCSharp` (solo activas) | ✅ |
| Administrar preguntas | `sp_Admin...` (rol `nexus_editor`) | ✅ |

**Pendiente:** enviar solo las incursiones nuevas (hoy viaja el historial completo en cada guardado; el juego recorta su lista a 500, pero la base conserva todas las filas) y administrar cuentas desde una herramienta (hoy, con scripts).

**Retirado por innecesario:** `sp_GuardarPartidaCabecera`, las consultas directas del juego sobre las tablas y el guardado en cada paso (ahora se agrupa cada 4 segundos).

## Verificación especial: guardar y continuar una partida

**Procedimiento:** registrar un explorador, completar una incursión, comprar una mejora, responder una pregunta, sintetizar una pista y un objeto, iniciar **otra incursión y cerrar la aplicación a mitad del camino**; abrirla en un proceso nuevo, cargar el perfil y comparar dato por dato.

| Dato | Antes de cerrar | Al continuar | SQL | JSON |
| :--- | :--- | :--- | :---: | :---: |
| Nombre | Explorador Demo | Explorador Demo | ✅ | ✅ |
| Edad | 20 | 20 | ✅ | ✅ |
| Nivel | 1 | 1 | ✅ | ✅ |
| Experiencia | 40 | 40 | ✅ | ✅ |
| Vida / VidaMax | 72/100 | 72/100 | ✅ | ✅ |
| Energía / EnergíaMax | 10/12 | 10/12 | ✅ | ✅ |
| Daño base | 10 | 10 | ✅ | ✅ |
| Capacidad de mochila | 3 | 3 | ✅ | ✅ |
| Puntos de proficiencia | 2 | 2 | ✅ | ✅ |
| Mejoras (inv/vida/energía) | 0/0/1 | 0/0/1 | ✅ | ✅ |
| Trivia (respondidas/acertadas) | 1/0 | 1/0 | ✅ | ✅ |
| Fragmentos / Restos | 1/6 | 1/6 | ✅ | ✅ |
| Inventario (orden y fechas) | 2 objetos, con sus usos y fechas | 2 objetos, con sus usos y fechas | ✅ | ✅ |
| Observaciones (pistas) | La lluvia se detiene en el aire frente a tus ojos, congel… | La lluvia se detiene en el aire frente a tus ojos, congel… | ✅ | ✅ |
| Realidad | Servidor Místico | Servidor Místico | ✅ | ✅ |
| Estabilidad | 65 | 65 | ✅ | ✅ |
| Anomalía | Tiempo | Tiempo | ✅ | ✅ |
| Extraída / Cartografiada | False/False | False/False | ✅ | ✅ |
| Coordenadas del Atlas | -1,-1 | -1,-1 | ✅ | ✅ |
| Mapa de la expedición | 800 casillas | 800 casillas | ✅ | ✅ |
| Posición del cadete | 17,7 | 17,7 | ✅ | ✅ |
| Expedición en curso | True | True | ✅ | ✅ |
| Pasos hacia el consumo | 2 | 2 | ✅ | ✅ |
| Objetivo extra y avance | Exterminador 0/3 False | Exterminador 0/3 False | ✅ | ✅ |
| Historial de incursiones | Evacuada Servidor Místico 0 | Evacuada Servidor Místico 0 | ✅ | ✅ |

**Resultado:** en ambos modos coinciden los 25 datos.

### Evidencias

**1. Estado antes de cerrar (en plena expedición)**

![Antes de cerrar](docs/evidence/engineering-review/save-01-before-closing.png)

**2. Perfil visible al volver a abrir**

![Perfiles al reabrir](docs/evidence/engineering-review/save-02-profiles-after-restart.png)

**3. Expedición recuperada** — mismo mapa y posición (las animaciones y partículas pueden variar)

![Partida recuperada](docs/evidence/engineering-review/save-03-game-restored.png)

**4. Inventario, pistas e historial**

![Inventario recuperado](docs/evidence/engineering-review/save-04-inventory-restored.png)

![Historial](docs/evidence/engineering-review/save-05-history.png)

Filas del perfil al terminar la prueba en SQL: 1 jugador, 1 partida, 2 objetos, 1 pista y 2 incursiones.

<details>
<summary>Evidencia en modo JSON</summary>

![Partida JSON recuperada](docs/evidence/engineering-review/save-06-json-restored.png)

</details>

## Situaciones de fallo comprobadas

| Prueba | Resultado | Evidencia |
| :--- | :--- | :--- |
| Base de datos fuera de línea durante el juego | Aviso a los 4,2 s; la ventana siguió respondiendo | Imagen A |
| Vuelta del servidor | El siguiente guardado se sincronizó | Imagen B |
| Cerrar con la base fuera de línea | Cierre en 4,2 s con 1 copia pendiente; al reabrir llegó a la base | — |
| Servidor inexistente | Aviso a los 3,9 s y regreso a JSON | Imagen C |
| Nombre repetido (respondiendo «No») | Progreso conservado | Imagen D |
| Nombre de 58 caracteres | Rechazado; no se guarda truncado | — |
| Purgar y cerrar (SQL y JSON) | El perfil no reaparece; 0 filas relacionadas | Imagen E |
| Fechas de los objetos al volver a guardar | Sin cambios | — |
| Migrar un perfil que ya existe | Pregunta; con «No» conserva el del servidor | Imagen F |
| Archivo JSON dañado | Se recupera del respaldo | — |
| Cerrar con un combate pendiente | Se reanuda al cargar | Imagen G |
| Alta, edición y desactivación de una pregunta | 29 en la base, 28 activas | Imagen H |
| Contraseña de la conexión | Oculta en pantalla y cifrada en disco | Imagen I |

**A. Guardado pendiente**

![Guardado pendiente](docs/evidence/engineering-review/ops-09-pending-save.png)

**B. Sincronizado**

![Sincronizado](docs/evidence/engineering-review/ops-10-synced.png)

**C. Sin conexión**

![Sin conexión](docs/evidence/engineering-review/ops-08-no-connection.png)

**D. Nombre repetido**

![Nombre repetido](docs/evidence/engineering-review/ops-03-duplicate-name.png)

**E. Confirmación de purga**

![Purga](docs/evidence/engineering-review/ops-04-purge-confirm.png)

**F. Migración con perfil existente**

![Migración](docs/evidence/engineering-review/ops-02-migration-existing.png)

**G. Combate reanudado**

![Combate reanudado](docs/evidence/engineering-review/ops-11-combat-resumed.png)

**H. Editor de preguntas**

![Pregunta desactivada](docs/evidence/engineering-review/ops-06-question-inactive.png)

**I. Configuración de la conexión** (datos ficticios)

![Configuración](docs/evidence/engineering-review/ops-07-connection-settings.png)

## Actualización, permisos y copias

**Actualización desde la versión 1:** una base con el esquema anterior y datos se actualizó dos veces seguidas. Se conservaron el perfil, su inventario, su pista y una pregunta desactivada; el perfil quedó a nombre de `dbo`.

**Permisos mínimos** (pruebas con usuarios temporales sin inicio de sesión): un jugador no ve ni elimina perfiles de otro, no puede leer ni borrar tablas, ni modificar preguntas, ni administrarlas sin el rol de editor.

```text
Rol           Permisos
nexus_app     EXECUTE en 6 procedimientos del juego
nexus_editor  EXECUTE en 3 procedimientos de preguntas (incluye nexus_app)
Sin permisos directos sobre tablas
```

**Copia y restauración:** la copia se restauró en una base aparte (1 perfil, 28 preguntas, esquema 2) y también sobre la base temporal original.

**Pruebas automatizadas:** 38 correctas, 0 fallidas. Incluyen una transacción que falla a propósito sin dejar datos a medias. Código en [`tests/NEXUS.Tests`](tests/NEXUS.Tests).

## Principales mejoras pendientes de base de datos

| Prioridad | Mejora |
| :---: | :--- |
| 1 | Probar la conexión por red y con autenticación de SQL Server en el servidor real |
| 2 | Enviar solo las incursiones nuevas en cada guardado |
| 3 | Antes de salir de una red de confianza, poner una API: hoy cada jugador se conecta a la base y el servidor no valida las reglas del juego |
| 4 | Copiar los respaldos fuera de la máquina virtual y ensayar la recuperación |
| 5 | Facilitar el cambio de contraseñas y la baja de cuentas |

---

# MISIÓN 03 — Infrastructure Request

## Ficha de solicitud preliminar — NEXUS

| Campo | Solicitud |
| :--- | :--- |
| Plataforma | Máquina virtual en Proxmox VE |
| Nombre sugerido | `nexus-db` |
| Función | Servidor de base de datos del videojuego |
| Sistema operativo | Ubuntu Server 24.04 LTS (64 bits) |
| vCPU | **2** (1 socket × 2 núcleos) |
| Memoria RAM | **4 GB** |
| Almacenamiento | **40 GB** (disco VirtIO, sistema de archivos ext4) |
| Red | 1 interfaz VirtIO con dirección IP fija en la red académica |
| Base de datos | Microsoft SQL Server 2025 Express (17.x) |
| Puertos | TCP 1433 (clientes) y TCP 22 (solo administrador) |
| Estado | Pendiente de revisión y autorización del docente |

## 1. ¿Qué componentes necesitan instalarse en un servidor?

| Componente | ¿En el servidor? | Detalle |
| :--- | :---: | :--- |
| SQL Server y base `NexusDB` | Sí | Tablas, procedimientos, roles y preguntas |
| Copias de seguridad | Sí | Tarea diaria y copia fuera de la máquina virtual |
| Juego `NEXUS.exe` | No | Aplicación de escritorio en cada PC con Windows |
| Instalador | Opcional | Puede distribuirse por GitHub Releases o una carpeta compartida |

No se necesita servidor web ni API.

## 2. ¿Qué sistema operativo y software se necesitan?

**Servidor**
- Ubuntu Server 24.04 LTS.
- SQL Server 2025 Express, actualización acumulativa 1 o posterior ([compatibilidad con Ubuntu 24.04](https://ubuntu.com/blog/sql-server-2025-ubuntu-24-04-lts)).
- `mssql-tools18`, `openssh-server`, `ufw`, `qemu-guest-agent` y `cron` (Express no incluye SQL Server Agent).
- Instalación automatizada en [`deploy/linux`](deploy/linux).

**Equipos cliente:** Windows 10/11 de 64 bits con `NEXUS_Setup_v2.0.0.exe` (unos 48 MB; incluye .NET y ocupa unos 137 MB publicado).

**Alternativa:** Windows Server con SQL Server Express, con licencia o evaluación y más recursos (se estiman 60 GB de disco).

## 3. ¿Cuántos recursos se requieren?

| Recurso | Mínimo oficial | Solicitado | Motivo |
| :--- | :--- | :---: | :--- |
| CPU | 2 núcleos de 2 GHz | 2 vCPU | Express usa como máximo 1 socket o 4 núcleos |
| RAM | 2 GB | 4 GB | 2 560 MB para SQL Server y el resto para el sistema; Express limita su caché de datos a 1 410 MB |
| Disco | 6 GB (SQL Server) | 40 GB | Sistema, motor, datos, registros y 14 días de copias |

Fuentes: [requisitos de SQL Server en Linux](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-setup) y [límites de las ediciones](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025).

## 4. ¿Qué motor de base de datos y versión se utilizan?

| Dato | Valor |
| :--- | :--- |
| Motor | Microsoft SQL Server |
| Versión usada en desarrollo | **2025 Express, 17.0.1000.7 (RTM)** sobre Windows |
| Versión solicitada | 2025 Express sobre Linux |
| Nivel de compatibilidad | 170 |
| Modelo de recuperación | Simple |
| Intercalación | `Latin1_General_CI_AS` |
| Tamaño máximo por base en Express | 50 GB |

⚠️ Los scripts SQL se probaron en Windows. **El despliegue sobre Linux no se ha probado.**

## 5. ¿Cómo se conectarán los usuarios al servidor?

```mermaid
flowchart LR
    A["PC del jugador 1<br/>NEXUS.exe"] -->|"TCP 1433 cifrado"| F
    B["PC del jugador N<br/>NEXUS.exe"] -->|"TCP 1433 cifrado"| F
    subgraph P["Proxmox VE"]
        subgraph VM["VM nexus-db · Ubuntu 24.04"]
            F["Cortafuegos ufw"] --> S[("SQL Server 2025 Express<br/>NexusDB")]
            S --> C["Copia diaria"]
        end
    end
    D["Administrador"] -->|"SSH 22"| F
```

- Acceso **solo desde la red académica o VPN**; el puerto 1433 no se expone a internet.
- **Autenticación de SQL Server**, con **una cuenta por jugador** (`create_player.sh`), porque los equipos no comparten dominio y los perfiles se separan por cuenta.
- Certificado instalado con `configure_tls.sh`; los clientes deben confiar en él.
- En el juego, **Configurar cadena**; la contraseña va en un campo aparte:

```text
Server=tcp:<servidor>,1433;Database=NexusDB;User ID=<usuario>;Encrypt=True;TrustServerCertificate=False;
```

## 6. ¿Qué justifica los recursos solicitados?

Mediciones del 30/11/2026 en el equipo de desarrollo (4 núcleos lógicos, 7,5 GB de RAM; juego y base en la misma máquina). ⚠️ **Se tomaron con el guardado de la versión 1.1 y no se repitieron con la 2.0**, que envía además el mapa y el historial.

| Medición (versión 1.1) | Resultado |
| :--- | :--- |
| Un guardado (300 repeticiones) | mediana 3,6 ms · p95 6,1 ms · máximo 16,7 ms |
| 10 clientes guardando sin pausa | 1 158 guardados/s · p95 13 ms · 0 errores |
| 30 clientes | 1 088 guardados/s · p95 50 ms · 0 errores |
| 60 clientes | 1 138 guardados/s · p95 80 ms · 0 errores |
| Espacio por 1 000 perfiles | 1 240 KB |

- **CPU:** la versión 2.0 agrupa los guardados cada 4 segundos; 60 jugadores explorando generan unos 15 por segundo más los de cada acción importante, muy por debajo de lo medido.
- **RAM:** los datos son pequeños frente al límite de caché de Express.
- **Disco:** el mapa añade unos 1,6 KB por perfil (estimación). El historial gana una fila por incursión y el servidor no lo depura: es lo que más puede crecer y conviene vigilarlo. Con los usuarios de un curso se espera un uso muy inferior a los 40 GB.
- **Alcance:** hay que medir de nuevo en la máquina virtual, incluida la red.

## Requisitos previos

| Requisito | Estado |
| :--- | :---: |
| Corregir pérdida y duplicación de perfiles | ✅ |
| No mostrar ni guardar contraseñas en texto plano | ✅ |
| Cuentas con permisos mínimos, sin usar `sa` en el juego | ✅ preparado |
| Despliegue que no elimine datos | ✅ |
| Copia y restauración comprobadas | ✅ en Windows |
| Probar los scripts de Linux | ❌ requiere el servidor |
| Probar la instalación en un equipo limpio | ❌ pendiente |

## Criterios de aceptación de la máquina virtual

- [ ] `deploy_database.sh` termina con todas las comprobaciones en `OK`.
- [ ] Un equipo cliente se conecta, registra, guarda, cierra y continúa una partida.
- [ ] Una cuenta de jugador no ve perfiles ajenos ni puede borrar tablas.
- [ ] Una copia de seguridad se restaura correctamente.
- [ ] El puerto 1433 no es accesible fuera de la red autorizada.
