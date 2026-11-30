# Sonidos personalizados de NEXUS

Mientras un evento no tenga archivo aquí, el juego genera su sonido por código.
Para reemplazarlo, copia un archivo con **el nombre exacto** de la tabla en esta carpeta
(`src/Interfaz/Assets/Audio/`), vuelve a compilar y abre el juego.

- **`.wav` (recomendado):** PCM de 8, 16, 24 o 32 bits, o flotante de 32 bits. Mono o estéreo,
  cualquier frecuencia habitual. Máximo 20 MB. Permite superponer efectos.
- **`.mp3`:** usa el reproductor nativo de Windows. Puede tener algo más de retraso y, si el mismo
  efecto se repite, reinicia en lugar de superponerse.
- Si existen `nombre.wav` y `nombre.mp3`, se usa el `.wav`.
- Un archivo dañado o con formato no admitido se ignora y suena el efecto generado.

| Archivo (sin extensión) | Cuándo suena |
| :--- | :--- |
| `arranque` | Pantalla de carga |
| `clic` | Pulsar un botón |
| `hover` | Pasar el cursor sobre un botón |
| `paso` | Movimiento en el mapa |
| `recoger_restos` | Recoger restos tecnológicos o ensamblar un objeto |
| `recoger_fragmento` | Ganar un fragmento, sintetizar una pista o comprar una mejora |
| `recoger_nucleo` | Pisar un núcleo de energía |
| `recoger_salud` | Recoger regeneración |
| `evento` | Casilla de evento sorpresa |
| `modal_abrir` | Abrir una ventana o aviso |
| `modal_cerrar` | Cerrar una ventana |
| `modo_exploracion` | Pasar de Campamento a Exploración |
| `modo_campamento` | Volver a Campamento |
| `ataque_ligero` | Combate: ataque ligero |
| `ataque_pesado` | Combate: ataque pesado |
| `bloqueo` | Combate: bloqueo |
| `impacto` | Combate: daño recibido |
| `victoria` | Combate ganado |
| `huida` | Escape del combate |
| `derrota` | Signos vitales colapsados |
| `trivia_inicio` | Comienza la pregunta de C# |
| `trivia_correcta` | Respuesta correcta |
| `trivia_incorrecta` | Respuesta incorrecta |
| `trivia_tiempo` | Tiempo agotado |
| `alerta_iris` | I.R.I.S. observa o invade |
| `extraccion` | Realidad extraída |
| `guardado` | Partida guardada al volver al campamento o cambiar de perfil |
| `error` | Acción no permitida o aviso de error |

El volumen y el silencio se guardan en `%LocalAppData%\NEXUS\audio.json`.
La publicación (`src/scripts/publish.ps1`) copia esta carpeta junto al ejecutable.
