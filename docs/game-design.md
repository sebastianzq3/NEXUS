# Diseño del juego y experiencia de usuario: NEXUS (Windows Forms)

## 1. Visión del juego
**NEXUS** es un **RPG táctico de supervivencia con componente educativo** para Windows. El jugador es un Explorador que estabiliza realidades multiversales mientras evade a la IA desertora **I.R.I.S.**

1. **Riesgo y recompensa:** cada 3 pasos consumen 1 de Energía, lo que obliga a planificar rutas hacia restos, núcleos, enemigos y anomalías.
2. **Aprendizaje de C#:** recargar energía exige superar un **Filtro de Seguridad C#** con preguntas de programación.

---

## 2. Ciclo principal y estados
Al abrir `NEXUS.exe` aparece la pantalla de carga, después el **Gestor de perfiles** y por último el simulador, con dos estados excluyentes.

### 2.1. Modo Campamento (mapa congelado)
El mapa se muestra bajo un velo con un aviso. Acciones disponibles:
- **Explorar realidad:** repuebla el mapa según el nivel y asigna un objetivo.
- **Inventario y síntesis:** revisar y descartar objetos, sintetizar una pista (3 Fragmentos) o un objeto (3 Restos).
- **Recuperar energía:** abre la trivia de C#.
- **Tienda de proficiencia:** mejora mochila (+1), vida máxima (+20) o energía máxima (+2). Coste: 1, 1, 2, 3 y después 5 puntos.
- **Estado y manual** y **Atlas de realidades**, desde el que se abre el **historial de incursiones**.
- **Iniciar extracción total:** con 100 % de estabilidad otorga 100 EXP y asigna otra realidad.
- **Guardar y cambiar perfil.**

### 2.2. Modo Exploración
- Movimiento con `W A S D`, flechas o clic en una casilla adyacente.
- Cada 3 pasos se descuenta 1 de Energía; al llegar a 0 se vuelve al campamento.
- **Volver al campamento [ESPACIO]** solo se habilita sobre la Base o un Campamento temporal. El botón se resalta en verde y el cadete muestra un marco giratorio.

![Retorno disponible](evidence/screenshots/05-return-available.png)

---

## 3. Elementos del mapa (40 × 20)

| Elemento | Figura | Efecto | Cantidad por incursión |
| :--- | :--- | :--- | :---: |
| Cadete | Punta de flecha hexagonal orientada según el movimiento | — | 1 |
| Base | Bastión cian con cuatro torres | Permite volver al campamento | 1 |
| Campamento temporal | Tienda dorada con baliza | Permite volver; se consume al usarlo | 1–3 |
| Enemigo | Estrella de púas roja; pulsa más rápido al acercarse | Combate | según el nivel |
| Anomalía | Hexágono fracturado con anillos giratorios | Se sella con un objeto | 2–4 |
| Núcleo de energía | Octágono verde con halo | Abre la trivia | 4–7 |
| Restos | Engranaje naranja | +1 Resto | 4–6 |
| Salud | Cruz facetada carmesí | +20 a +35 de Vida | 2–4 |
| Evento | Rombo con signo de interrogación | Se convierte en otro elemento | 2–5 |
| Vacío cuántico | Bloques facetados | No se puede atravesar | borde |

Los enemigos van de `5 + nivel` a `7 + 2 × nivel`.

### 3.1. Color de las anomalías
Para que las pistas sigan teniendo sentido, la anomalía se ve **magenta** hasta que se sintetiza la primera pista de la realidad. Después muestra el color y la marca de su tipo:

| Tipo | Color | Marca |
| :--- | :--- | :--- |
| Tiempo | Lima | Manecillas |
| Espacio | Azul | Cuadrado |
| Mente | Dorado | Ojo |
| Silencio | Plata | Barra |

---

## 4. Reglas

### 4.1. Filtro de Seguridad C#
- Se abre desde el campamento o al pisar un núcleo.
- Una pregunta de un banco barajado (Fisher-Yates) de **28 preguntas**.
- **25 segundos**; la barra y el contador cambian a dorado a los 10 s y a rojo a los 5 s.
- Tras responder se resaltan la opción correcta y el error, con una **explicación didáctica**.
- Acierto: **+5 Energía**. Fallo o tiempo agotado: **+1 Energía** y, si la estabilidad es 50 % o menos, **−15 % de estabilidad**.

### 4.2. Combate
Enemigo con 40–60 de vida, 10–15 de daño y 30–80 % de probabilidad de escape.

| Acción | Coste | Efecto |
| :--- | :---: | :--- |
| Ataque ligero | 0 E | Daño base |
| Ataque pesado | 1 E | Daño base × 2,5 |
| Bloquear | 0 E | Recibe la mitad del daño |
| Escapar | 1 E | Según la probabilidad del enemigo |

El combate no se puede cerrar sin resolverlo; si se cierra el juego, se reanuda al cargar.

La victoria otorga 1 Fragmento. Si la vida llega a 0, se restauran vida y energía y se vuelve al selector de perfiles.

### 4.3. Anomalías y objetivos
- Usar un objeto sobre una anomalía cuesta 2 E. Si contrarresta su tipo: **+30 %** de estabilidad; si no, **−15 %**.
- Objetivo secundario por incursión: **Exterminador** (3 enemigos), **Curioso** (2 eventos) o **Chatarrero** (3 restos). Recompensa: 75 EXP.
- Cada 100 EXP suben un nivel y otorgan un punto de proficiencia.
- Cada incursión termina como **Evacuada** (regreso) o **Colapso** (sin energía, derrota o I.R.I.S.). Extraer una realidad se anota como **Extraída** y ocupa un sector fijo del Atlas.

### 4.4. I.R.I.S.
| Estabilidad | Estado | Aviso |
| :--- | :--- | :--- |
| Más de 50 % | Dormida | — |
| 21–50 % | Acechando | Borde naranja, mensajes en el registro y **un solo sonido al despertar** |
| 20 % o menos | Invasión crítica | Ventana obligatoria, cuando no hay otra abierta: purgar toda la energía (+15 %) o desconexión |

---

## 5. Pantallas

| Pantalla | Contenido | Captura |
| :--- | :--- | :--- |
| Carga | Logo, barra animada y créditos | [ver](evidence/screenshots/01-splash.png) |
| Perfiles | Tabla, registro, acciones, persistencia y audio | [ver](evidence/screenshots/02-profiles.png) |
| Campamento | HUD, mapa congelado y panel táctico | [ver](evidence/screenshots/03-camp.png) |
| Exploración | Mapa activo, leyenda y telemetría | [ver](evidence/screenshots/04-exploration.png) |
| Modales | Combate, trivia, inventario, tienda, Atlas, historial, manual y avisos | [ver todas](evidence/ui-wireframes.md) |
| Preguntas | Administración del catálogo (modo SQL, rol de editor) | [ver](evidence/screenshots/19-question-editor.png) |

---

## 6. Experiencia de usuario
- **Estética:** paleta táctica oscura, tipografía `Consolas` y colores con significado (verde = jugador o éxito, cian = sistema, magenta = anomalías, dorado = pistas y alertas, rojo = peligro).
- **Pantalla:** inicia a pantalla completa sin bordes. Restaurada se puede mover y redimensionar (mínimo 1024 × 600); la interfaz y los modales se reescalan.
- **Sonido:** cada acción relevante tiene un efecto; se puede silenciar o ajustar el volumen. En reposo el juego no emite sonidos repetitivos.
- **Prevención de errores:** botones bloqueados según el modo, confirmación al purgar, descartar o reemplazar un perfil, nombres de hasta 50 caracteres y decisiones obligatorias que no se pueden cerrar.
- **Continuidad:** la partida se reanuda con el mismo mapa, posición y objetivo.
