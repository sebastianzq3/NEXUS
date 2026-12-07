using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Nexus.Core;
using Nexus.Core.Persistence;
using Nexus.UI.Audio;
using Nexus.UI.Controls;
using Nexus.UI.Rendering;

namespace Nexus.UI
{
    public partial class Form1 : Form
    {
        // --- PERSISTENCIA ---
        private readonly JsonGameRepository repositorioJson = new JsonGameRepository(NexusPaths.Partidas);
        private readonly SaveCoordinator guardador = new SaveCoordinator(NexusPaths.Pendientes);
        private SqlGameRepository repositorioSql;
        private List<ResumenPerfil> perfiles = new List<ResumenPerfil>();

        // Alternativa de Persistencia: JSON Local o SQL Server Relacional
        public enum ModoPersistencia
        {
            JsonLocal,
            SqlServer
        }

        private ModoPersistencia modoActualPersistencia = ModoPersistencia.JsonLocal;
        private string cadenaConexionSql = ConnectionSettings.Obtener();

        // --- PARTIDA EN CURSO (null en la pantalla de perfiles) ---
        private DatosPartida partida;
        private IGameRepository repositorioSesion;
        private Usuario cadete => partida?.Jugador;
        private Realidad realidadAsignada => partida?.RealidadActual;

        private Queue<EntidadIris> enjambreIris = new Queue<EntidadIris>();
        private EntidadIris irisActual = null;
        private bool parpadeoAlerta = false;
        private bool mostrandoDialogoIris = false;

        // --- ESTADO DE LA EXPEDICIÓN ACTUAL (MAPA 40x20), guardado con la partida ---
        private bool enExpedicion => partida?.Expedicion.Activa == true;
        private int px => partida.Expedicion.X;
        private int py => partida.Expedicion.Y;

        // --- ANIMACIÓN EN TIEMPO REAL (~30 FPS), PARTÍCULAS Y TEXTOS FLOTANTES ---
        private System.Windows.Forms.Timer timerAnimacion;
        private float visualPx = 0f;
        private float visualPy = 0f;
        private float faseAnimacion = 0f;
        private float scanlineY = 0f;
        private readonly List<Particula> particulas = new List<Particula>();
        private readonly List<TextoFlotante> textosFlotantes = new List<TextoFlotante>();
        private readonly Random rndAnim = new Random();

        // --- RECURSOS VISUALES Y AUDIO ---
        private Image logoPerfilesImg = null;
        private PictureBox picLogo;
        private Label lblCreditosPie;
        private AudioControl audioPerfiles;
        private readonly GeometricRenderer renderizador = new GeometricRenderer();
        private float anguloJugador = 0f;   // Orientación visual del cadete (0 = arriba)
        private float anguloObjetivo = 0f;
        private bool modoExploracionAnterior = false; // Detecta cambios Campamento <-> Exploración
        private EstadoIris estadoIrisAnterior = EstadoIris.Dormida;

        // --- MÓDULO DIDÁCTICO C# ---
        private readonly CSharpQuestionBank bancoPreguntas = new CSharpQuestionBank();

        // Objetivo secundario de expedición (en el orden de ObjetivoExpedicion)
        private readonly string[] nombresObj = { "Exterminador (Mata Enemigos)", "Curioso (Visita Eventos)", "Chatarrero (Recoge Restos)" };

        private class Particula
        {
            public float X, Y, Vx, Vy, Vida, VidaMax, Radio;
            public Color Color;
        }

        private class TextoFlotante
        {
            public float X, Y, Vida, VidaMax;
            public string Texto;
            public Color Color;
        }

        public Form1()
        {
            InitializeComponent();
            ConfigurarIdentidadVisual();
            ConfigurarEventos();
            InicializarAnimacionMapa();
            InicializarSistemaPerfiles();
            ConfigurarVentana();
            AplicarDiseno();
        }

        // =====================================================================
        // 0. IDENTIDAD VISUAL, ASSETS, CRÉDITOS Y ANIMACIÓN BASE
        // =====================================================================
        private void ConfigurarIdentidadVisual()
        {
            this.Text = "NEXUS — Simulador Multiversal | Por Sebastián Zubieta Quiroga";

            // Ícono de ventana desde Assets
            try
            {
                string rutaIco = Path.Combine(AppContext.BaseDirectory, "Assets", "nexus_icon.ico");
                if (File.Exists(rutaIco))
                {
                    this.Icon = new Icon(rutaIco);
                }
            }
            catch { }

            // Cargar logo panorámico desde Assets (con fallback GDI+ si no existe)
            try
            {
                string rutaLogo = Path.Combine(AppContext.BaseDirectory, "Assets", "nexus_logo.png");
                if (File.Exists(rutaLogo))
                {
                    using FileStream fs = new FileStream(rutaLogo, FileMode.Open, FileAccess.Read);
                    logoPerfilesImg = Image.FromStream(fs);
                }
            }
            catch
            {
                logoPerfilesImg = null;
            }

            barraTitulo.Icono = this.Icon;

            // Selector de audio, logo y pie de créditos de la pantalla de perfiles
            audioPerfiles = new AudioControl();
            pnlPerfiles.Controls.Add(audioPerfiles);

            picLogo = new PictureBox
            {
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = pnlPerfiles.BackColor
            };

            if (logoPerfilesImg != null)
            {
                picLogo.Image = logoPerfilesImg;
            }
            else
            {
                picLogo.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using Pen p = new Pen(Color.Cyan, 1.5f);
                    using StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    e.Graphics.DrawRectangle(p, 1, 1, picLogo.Width - 3, picLogo.Height - 3);
                    e.Graphics.DrawString("N E X U S", NexusTheme.Fuente(26f, FontStyle.Bold), Brushes.Cyan, picLogo.ClientRectangle, sf);
                };
            }
            pnlPerfiles.Controls.Add(picLogo);

            lblCreditosPie = new Label
            {
                Text = "Desarrollado por Sebastián Zubieta Quiroga — Ingeniería de Sistemas",
                Dock = DockStyle.Bottom,
                Height = 24,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(135, 165, 195),
                BackColor = Color.FromArgb(10, 12, 18)
            };
            pnlPerfiles.Controls.Add(lblCreditosPie);

            Shown += async (s, e) => await AvisarActualizacionAsync();
        }

        /// <summary>
        /// Si GitHub Releases tiene una versión distinta a la instalada, el pie de la
        /// pantalla de perfiles lo indica y abre la página de descarga al hacer clic.
        /// </summary>
        private async Task AvisarActualizacionAsync()
        {
            var nueva = await UpdateChecker.BuscarAsync();
            if (nueva == null || IsDisposed || lblCreditosPie.IsDisposed) return;

            var (etiqueta, url) = nueva.Value;
            lblCreditosPie.Text = $"Versión publicada en GitHub: {etiqueta} (instalada: {UpdateChecker.EtiquetaActual}) — haz clic para descargarla";
            lblCreditosPie.ForeColor = Color.FromArgb(0, 229, 255);
            lblCreditosPie.Cursor = Cursors.Hand;
            lblCreditosPie.Click += (s, e) =>
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (Exception ex) { Log.Escribir("Abrir página de descarga", ex); }
            };
        }

        private void InicializarAnimacionMapa()
        {
            timerAnimacion = new System.Windows.Forms.Timer { Interval = 33 };
            timerAnimacion.Tick += TimerAnimacion_Tick;
        }

        private void TimerAnimacion_Tick(object sender, EventArgs e)
        {
            if (!pnlJuego.Visible || realidadAsignada == null) return;

            faseAnimacion += 0.14f;
            if (faseAnimacion > Math.PI * 200) faseAnimacion -= (float)(Math.PI * 200);

            // Giro suave del cadete por el camino más corto
            float diferencia = ((anguloObjetivo - anguloJugador) % 360f + 540f) % 360f - 180f;
            anguloJugador += diferencia * 0.4f;

            // Interpolación suave de la posición del jugador
            visualPx += (px - visualPx) * 0.35f;
            visualPy += (py - visualPy) * 0.35f;
            if (Math.Abs(px - visualPx) < 0.01f) visualPx = px;
            if (Math.Abs(py - visualPy) < 0.01f) visualPy = py;

            // Scanline táctico
            if (canvasMapa.ClientSize.Height > 0)
                scanlineY = (scanlineY + 2.2f) % canvasMapa.ClientSize.Height;

            // Actualizar partículas
            for (int i = particulas.Count - 1; i >= 0; i--)
            {
                Particula p = particulas[i];
                p.X += p.Vx;
                p.Y += p.Vy;
                p.Vx *= 0.94f;
                p.Vy *= 0.94f;
                p.Vida -= 0.033f;
                if (p.Vida <= 0f) particulas.RemoveAt(i);
            }

            // Actualizar textos flotantes
            for (int i = textosFlotantes.Count - 1; i >= 0; i--)
            {
                TextoFlotante tf = textosFlotantes[i];
                tf.Y -= 0.9f;
                tf.Vida -= 0.033f;
                if (tf.Vida <= 0f) textosFlotantes.RemoveAt(i);
            }

            canvasMapa.Invalidate();
        }

        private void GenerarEfectoCelda(int gx, int gy, Color color, string texto, int cantidadParticulas = 12)
        {
            if (realidadAsignada == null || canvasMapa.ClientSize.Width <= 0 || canvasMapa.ClientSize.Height <= 0) return;

            float cellW = (float)canvasMapa.ClientSize.Width / realidadAsignada.AnchoMapa;
            float cellH = (float)canvasMapa.ClientSize.Height / realidadAsignada.AltoMapa;
            float cx = (gx + 0.5f) * cellW;
            float cy = (gy + 0.5f) * cellH;

            for (int i = 0; i < cantidadParticulas; i++)
            {
                double ang = rndAnim.NextDouble() * Math.PI * 2.0;
                float vel = 1.0f + (float)rndAnim.NextDouble() * 2.8f;
                particulas.Add(new Particula
                {
                    X = cx,
                    Y = cy,
                    Vx = (float)(Math.Cos(ang) * vel),
                    Vy = (float)(Math.Sin(ang) * vel),
                    Vida = 0.75f,
                    VidaMax = 0.75f,
                    Radio = 2.0f + (float)rndAnim.NextDouble() * 2.5f,
                    Color = color
                });
            }

            if (!string.IsNullOrEmpty(texto))
            {
                textosFlotantes.Add(new TextoFlotante
                {
                    X = cx,
                    Y = cy - 6f,
                    Vida = 0.85f,
                    VidaMax = 0.85f,
                    Texto = texto,
                    Color = color
                });
            }
        }

        private void ConfigurarEventos()
        {
            // Eventos de Perfiles y Persistencia Dual
            this.btnCargarPerfil.Click += BtnCargarPerfil_Click;
            this.btnCrearPerfil.Click += BtnCrearPerfil_Click;
            this.btnPurgarPerfil.Click += BtnPurgarPerfil_Click;

            this.rbPersistenciaJson.CheckedChanged += (s, e) =>
            {
                if (this.rbPersistenciaJson.Checked)
                    CambiarModoPersistencia(ModoPersistencia.JsonLocal);
            };
            this.rbPersistenciaSql.CheckedChanged += (s, e) =>
            {
                if (this.rbPersistenciaSql.Checked)
                    CambiarModoPersistencia(ModoPersistencia.SqlServer);
            };
            this.btnProbarSql.Click += BtnProbarSql_Click;
            this.btnConfigSql.Click += BtnConfigSql_Click;
            this.btnMigrarJsonASql.Click += BtnMigrarJsonASql_Click;
            this.btnAdminPreguntas.Click += BtnAdminPreguntas_Click;

            // Eventos de Comandos del Panel Táctico
            this.btnExtraerSector.Click += (s, e) => IntentarVolverAlCampamento();
            this.btnNuevaIncursion.Click += (s, e) => IniciarIncursion();
            this.btnInventario.Click += (s, e) => AbrirModalInventario(false);
            this.btnRecargarEnergia.Click += (s, e) => AbrirModalSoporteVital(false);
            this.btnTienda.Click += (s, e) => AbrirModalTienda();
            this.btnManualEstado.Click += (s, e) => AbrirModalManualYEstado();
            this.btnAtlas.Click += (s, e) => AbrirModalAtlas();
            this.btnExtraerRealidad.Click += (s, e) => IniciarExtraccionRealidad();
            this.btnDesconectar.Click += (s, e) => DesconectarYVolverAPerfiles();

            // Eventos del Mapa (Pintado GDI+, Teclado y Ratón)
            this.canvasMapa.Paint += CanvasMapa_Paint;
            this.canvasMapa.MouseClick += CanvasMapa_MouseClick;
            this.KeyDown += Form1_KeyDown;

            // Timer de I.R.I.S. y cierre limpio
            this.timerIris.Tick += TimerIris_Tick;
            this.FormClosing += Form1_FormClosing;
        }

        private NexusButton CrearBotonInteractivo(string texto, Rectangle bounds, Color colorFondo)
        {
            NexusButton btn = CrearBotonEstilizado(texto, bounds, colorFondo);
            btn.Enfocable = true; // En las ventanas modales se conserva el foco de teclado.
            return btn;
        }

        private DialogResult MostrarModal(NexusForm modal, NexusSound apertura = NexusSound.ModalOpen, int retardoMs = 0)
        {
            // El modal acompaña la escala de la ventana sin salirse de ella.
            float cabe = Math.Min((ClientSize.Width - 40f) / modal.Width, (ClientSize.Height - 20f) / modal.Height);
            modal.Escalar(Math.Clamp(Math.Min(escalaUi, cabe), 0.8f, 1.35f));
            NexusAudioService.Actual.Reproducir(apertura, retardoMs);
            DialogResult resultado = modal.ShowDialog(this);
            NexusAudioService.Actual.Reproducir(NexusSound.ModalClose);
            return resultado;
        }

        private static void Sonar(NexusSound sonido, int retardoMs = 0)
            => NexusAudioService.Actual.Reproducir(sonido, retardoMs);

        // =====================================================================
        // 2. EXPLORACIÓN TÁCTICA EN GRILLA 40x20 Y EVENTOS DE CASILLA
        // =====================================================================
        private void IniciarIncursion()
        {
            if (enExpedicion) return;

            if (cadete.Energia <= 0)
            {
                NexusDialog.Mostrar("No puedes iniciar una exploración con 0 de Energía.\nUtiliza 'Recuperar energía' en el campamento primero.",
                    "SIN ENERGÍA VITAL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            realidadAsignada.RellenarEntidadesLocales(cadete.Nivel);
            partida.Expedicion.Iniciar(realidadAsignada, Random.Shared);
            visualPx = px;
            visualPy = py;
            anguloJugador = anguloObjetivo = 0f;

            GenerarEfectoCelda(px, py, Color.Cyan, "DESPLIEGUE", 16);
            AgregarLog($"Desplegado en '{realidadAsignada.Nombre}'. Objetivo extra: {nombresObj[(int)partida.Expedicion.Objetivo]}.", Color.Cyan);
            ActualizarHUD();
            canvasMapa.Invalidate();
            GuardarJuego();
            this.Focus();
        }

        /// <summary>Cierra la incursión en curso y la anota en el historial.</summary>
        private void FinalizarExpedicion(ResultadoIncursion resultado)
        {
            if (!enExpedicion) return;

            partida.RegistrarIncursion(resultado);
            partida.Expedicion.Activa = false;
            partida.Expedicion.CombatePendiente = false;
        }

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

        private void CanvasMapa_MouseClick(object sender, MouseEventArgs e)
        {
            if (!enExpedicion || realidadAsignada == null) return;

            float cellW = (float)canvasMapa.ClientSize.Width / realidadAsignada.AnchoMapa;
            float cellH = (float)canvasMapa.ClientSize.Height / realidadAsignada.AltoMapa;

            int clickX = (int)(e.X / cellW);
            int clickY = (int)(e.Y / cellH);

            if (Math.Abs(clickX - px) + Math.Abs(clickY - py) == 1)
            {
                ProcesarMovimiento(clickX, clickY);
            }
            this.Focus();
        }

        private void ProcesarMovimiento(int nx, int ny)
        {
            if (!enExpedicion) return;
            if (nx < 0 || nx >= realidadAsignada.AnchoMapa || ny < 0 || ny >= realidadAsignada.AltoMapa)
                return;

            Expedicion expedicion = partida.Expedicion;
            char destino = realidadAsignada.MapaLocal[ny, nx];

            if (destino == '?')
            {
                char[] opcionesRnd = { '♡', '▤', 'Ж', 'Φ', '಄', '☖' };
                destino = opcionesRnd[Random.Shared.Next(opcionesRnd.Length)];
                realidadAsignada.MapaLocal[ny, nx] = destino;
                GenerarEfectoCelda(nx, ny, Color.Gold, NombreElemento(destino).ToUpper(), 14);
                Sonar(NexusSound.Event);
                AgregarLog($"¡El evento sorpresa resultó ser: {NombreElemento(destino)}!", Color.Gold);
                expedicion.AvanzarObjetivo(ObjetivoExpedicion.Curioso);
            }

            anguloObjetivo = nx > px ? 90f : nx < px ? 270f : ny > py ? 180f : 0f;

            if (GeometricRenderer.EsMuro(destino))
            {
                Sonar(NexusSound.Error);
                AgregarLog("El vacío cuántico es denso. No puedes avanzar por ahí.", Color.LightCoral);
                return;
            }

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

            if (destino == 'Φ')
            {
                realidadAsignada.MapaLocal[py, px] = '·';
                Sonar(NexusSound.PickupCore);
                AgregarLog("Núcleo de Energía detectado. Iniciando filtro de seguridad C#...", Color.SpringGreen);
                ActualizarHUD();
                canvasMapa.Invalidate();
                AbrirModalSoporteVital(true);
            }
            else if (destino == '♡')
            {
                int cura = Random.Shared.Next(20, 36);
                cadete.Vida += cura;
                realidadAsignada.MapaLocal[py, px] = '·';
                GenerarEfectoCelda(px, py, Color.SpringGreen, $"+{cura} HP", 14);
                Sonar(NexusSound.PickupHealth);
                AgregarLog($"Regeneración biológica aplicada (+{cura} Vida).", Color.SpringGreen);
            }
            else if (destino == '▤')
            {
                cadete.Restos++;
                realidadAsignada.MapaLocal[py, px] = '·';
                GenerarEfectoCelda(px, py, Color.Orange, "+1 RESTOS", 12);
                Sonar(NexusSound.PickupScrap);
                AgregarLog("Has recolectado Restos Tecnológicos (+1).", Color.Orange);
                expedicion.AvanzarObjetivo(ObjetivoExpedicion.Chatarrero);
            }
            else if (destino == '☖')
            {
                AgregarLog("Campamento temporal alcanzado. Puedes 'Volver al campamento' [ESPACIO].", Color.SpringGreen);
            }
            else if (destino == '☗')
            {
                AgregarLog("Ancla Base alcanzada. Puedes 'Volver al campamento' [ESPACIO].", Color.SpringGreen);
            }
            else if (destino == '಄')
            {
                AgregarLog("¡Fisura de Anomalía detectada! Selecciona un objeto para intentar sellarla.", Color.Violet);
                ActualizarHUD();
                canvasMapa.Invalidate();
                AbrirModalInventario(true);
            }
            else if (destino == 'Ж')
            {
                AgregarLog("¡Emboscada viral! Entrando en combate táctico...", Color.Red);
                ActualizarHUD();
                canvasMapa.Invalidate();
                GuardarJuego(); // Queda constancia del combate antes de empezarlo.
                AbrirModalCombate(nx, ny);
            }

            // Un modal puede haber terminado la partida (derrota o invasión de I.R.I.S.).
            if (partida == null) return;

            RevisarObjetivo();

            if (enExpedicion && cadete.Energia <= 0)
            {
                FinalizarExpedicion(ResultadoIncursion.Colapso);
                AgregarLog("Sin energía restante tras el protocolo. De vuelta al campamento.", Color.Red);
                GuardarJuego();
            }

            VerificarTurnoIris();
            if (partida == null) return;

            ActualizarHUD();
            canvasMapa.Invalidate();
            MarcarCambios();
        }

        private void RevisarObjetivo()
        {
            if (!partida.Expedicion.IntentarCompletarObjetivo()) return;

            cadete.Experiencia += 75;
            GenerarEfectoCelda(px, py, Color.Gold, "+75 EXP", 18);
            Sonar(NexusSound.PickupFragment, 150);
            AgregarLog("¡OBJETIVO EXTRA DE EXPEDICIÓN COMPLETADO! (+75 EXP).", Color.SpringGreen);
        }

        private void IntentarVolverAlCampamento()
        {
            if (!enExpedicion) return;

            char tileActual = realidadAsignada.MapaLocal[py, px];
            if (tileActual == '☗')
            {
                FinalizarExpedicion(ResultadoIncursion.Evacuada);
                AgregarLog("Has vuelto al Campamento Base. Mapa congelado y sistemas de gestión habilitados.", Color.SpringGreen);
                ActualizarHUD();
                canvasMapa.Invalidate();
                GuardarConSonido(450);
            }
            else if (tileActual == '☖')
            {
                realidadAsignada.MapaLocal[py, px] = '·';
                FinalizarExpedicion(ResultadoIncursion.Evacuada);
                AgregarLog("Has vuelto al campamento usando un Campamento Temporal. Mapa congelado.", Color.SpringGreen);
                ActualizarHUD();
                canvasMapa.Invalidate();
                GuardarConSonido(450);
            }
            else
            {
                AgregarLog("Interferencia: Solo puedes volver al campamento desde una Base o un Campamento.", Color.Gold);
            }
            this.Focus();
        }

        // =====================================================================
        // 3. RENDERIZADO GDI+ ANIMADO DEL MAPA 40x20
        // =====================================================================
        private void CanvasMapa_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(NexusTheme.Fondo);

            if (partida == null || realidadAsignada.MapaLocal == null) return;

            int cols = realidadAsignada.AnchoMapa;
            int rows = realidadAsignada.AltoMapa;
            float cellW = (float)canvasMapa.ClientSize.Width / cols;
            float cellH = (float)canvasMapa.ClientSize.Height / rows;

            float pulso = (float)((Math.Sin(faseAnimacion) + 1.0) * 0.5); // [0..1]

            ContextoFigura contexto = new ContextoFigura
            {
                Fase = faseAnimacion,
                RetornoActivo = enExpedicion,
                // El color por tipo solo se revela tras sintetizar la primera pista de esta realidad.
                AnomaliaIdentificada = cadete?.Observaciones?.Count > 0 ? realidadAsignada.Anomalia : (Anomalia?)null
            };

            // Primera pasada: suelo y muros (así los halos no quedan recortados)
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    RectangleF rect = new RectangleF(x * cellW, y * cellH, cellW, cellH);
                    char tile = realidadAsignada.MapaLocal[y, x];

                    if (GeometricRenderer.EsMuro(tile))
                    {
                        renderizador.DibujarCasilla(g, tile, rect, contexto);
                        continue;
                    }

                    g.DrawRectangle(renderizador.Lapiz(Color.FromArgb(20, 26, 36)), rect.X, rect.Y, rect.Width, rect.Height);
                    if (tile == '·') renderizador.DibujarCasilla(g, tile, rect, contexto);
                }
            }

            // Segunda pasada: entidades
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    char tile = realidadAsignada.MapaLocal[y, x];
                    if (tile == '·' || GeometricRenderer.EsMuro(tile)) continue;

                    int distancia = Math.Abs(x - px) + Math.Abs(y - py);
                    contexto.Cercania = enExpedicion ? Math.Clamp(1f - (distancia - 1) / 7f, 0f, 1f) : 0f;
                    renderizador.DibujarCasilla(g, tile, new RectangleF(x * cellW, y * cellH, cellW, cellH), contexto);
                }
            }

            // Cadete con interpolación suave, orientación y aura pulsante
            RectangleF playerRect = new RectangleF(visualPx * cellW, visualPy * cellH, cellW, cellH);
            renderizador.DibujarJugador(g, playerRect, anguloJugador, faseAnimacion, enExpedicion);

            char bajoElCadete = realidadAsignada.MapaLocal[py, px];
            if (enExpedicion && (bajoElCadete == '☗' || bajoElCadete == '☖'))
                renderizador.DibujarMarcoRetorno(g, playerRect, faseAnimacion);

            // Partículas neón
            foreach (Particula p in particulas)
            {
                int a = Math.Max(0, Math.Min(255, (int)(255 * (p.Vida / p.VidaMax))));
                g.FillEllipse(renderizador.Pincel(Color.FromArgb(a, p.Color)), p.X - p.Radio, p.Y - p.Radio, p.Radio * 2, p.Radio * 2);
            }

            using StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // Textos flotantes
            Font fontFlotante = F(9F, FontStyle.Bold);
            foreach (TextoFlotante tf in textosFlotantes)
            {
                int a = Math.Max(0, Math.Min(255, (int)(255 * (tf.Vida / tf.VidaMax))));
                RectangleF rTxt = new RectangleF(tf.X - P(90), tf.Y - P(10), P(180), P(20));
                g.DrawString(tf.Texto, fontFlotante, renderizador.Pincel(Color.FromArgb(a, 0, 0, 0)), new RectangleF(rTxt.X + 1, rTxt.Y + 1, rTxt.Width, rTxt.Height), sf);
                g.DrawString(tf.Texto, fontFlotante, renderizador.Pincel(Color.FromArgb(a, tf.Color)), rTxt, sf);
            }

            // Scanline táctico sutil
            g.FillRectangle(renderizador.Pincel(Color.FromArgb(18, 0, 255, 255)), 0, scanlineY, canvasMapa.ClientSize.Width, 6f);

            // Velo en modo Campamento
            if (!enExpedicion)
            {
                g.FillRectangle(renderizador.Pincel(Color.FromArgb(115, 8, 12, 20)), 0, 0, canvasMapa.ClientSize.Width, canvasMapa.ClientSize.Height);

                int bw = Math.Min(P(580), canvasMapa.ClientSize.Width - 40);
                Rectangle bannerRect = new Rectangle((canvasMapa.ClientSize.Width - bw) / 2, canvasMapa.ClientSize.Height / 2 - P(34), bw, P(68));
                using GraphicsPath banner = NexusTheme.Biselado(bannerRect, 12);
                g.FillPath(renderizador.Pincel(Color.FromArgb(230, 16, 24, 38)), banner);
                g.DrawPath(renderizador.Lapiz(Color.FromArgb(140 + (int)(pulso * 115), 0, 229, 255), 2F), banner);

                g.DrawString("EN CAMPAMENTO // MAPA CONGELADO\nPulsa 'Explorar realidad' en el Panel Táctico para desplegarte",
                    NexusTheme.FuenteAjustada(g, "Pulsa 'Explorar realidad' en el Panel Táctico para desplegarte", F(11F, FontStyle.Bold), new Size(bw - 16, P(30))),
                    renderizador.Pincel(Color.Cyan), bannerRect, sf);
            }

            // Borde de alerta si I.R.I.S. está acechando o invadiendo
            if (parpadeoAlerta && irisActual != null && irisActual.EstadoActual != EstadoIris.Dormida)
            {
                Color cAlerta = irisActual.EstadoActual == EstadoIris.InvasionCritica ? Color.Red : Color.OrangeRed;
                g.DrawRectangle(renderizador.Lapiz(cAlerta, 3F), 1, 1, canvasMapa.ClientSize.Width - 3, canvasMapa.ClientSize.Height - 3);
            }
        }

        private static string NombreElemento(char codigo) => codigo switch
        {
            '♡' => "Regeneración",
            '▤' => "Restos",
            'Ж' => "Enemigo",
            'Φ' => "Núcleo",
            '಄' => "Anomalía",
            '☖' => "Campamento",
            '☗' => "Base",
            _ => "Señal"
        };

        // =====================================================================
        // 4. MODAL DE COMBATE TÁCTICO CON FLASH Y MICRO-SACUDIDA (SCREEN SHAKE)
        // =====================================================================
        private void ReanudarCombate()
        {
            if (!enExpedicion) return;
            AgregarLog("El enemigo sigue aquí. Reanudando el combate...", Color.Red);
            AbrirModalCombate(px, py);
            if (partida == null) return;
            RevisarObjetivo();
            VerificarTurnoIris();
            if (partida == null) return;
            ActualizarHUD();
            canvasMapa.Invalidate();
            GuardarJuego();
        }

        private void AbrirModalCombate(int enemX, int enemY)
        {
            Enemigo enemigo = new Enemigo();
            bool resuelto = false;
            Color fondoNormal = Color.FromArgb(18, 14, 22);

            using NexusForm frmCombate = new NexusForm
            {
                Text = $"ALERTA DE COMBATE // {enemigo.Nombre.ToUpper()}",
                AreaContenido = new Size(544, 401),
                PermitirCerrar = false,
                BackColor = fondoNormal,
                ForeColor = Color.White,
                Font = new Font("Consolas", 10F)
            };

            // El combate solo termina escapando, venciendo o cayendo (ni siquiera con Alt+F4).
            frmCombate.FormClosing += (s, e) =>
            {
                if (!resuelto && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            };

            Label lblEnemigo = new Label { Bounds = new Rectangle(25, 20, 500, 26), ForeColor = Color.FromArgb(255, 90, 90), Font = new Font("Consolas", 12F, FontStyle.Bold) };
            NexusBar pbEnemigo = new NexusBar { Bounds = new Rectangle(25, 50, 495, 22), Maximum = enemigo.VidaMax, Value = enemigo.Vida, FillColor = NexusTheme.Rojo };

            Label lblCadete = new Label { Bounds = new Rectangle(25, 88, 500, 26), ForeColor = Color.SpringGreen, Font = new Font("Consolas", 11F, FontStyle.Bold) };
            NexusBar pbCadete = new NexusBar { Bounds = new Rectangle(25, 118, 495, 22), Maximum = cadete.VidaMax, Value = cadete.Vida, FillColor = NexusTheme.Verde };

            RichTextBox rtbCombate = new RichTextBox
            {
                Bounds = new Rectangle(25, 155, 495, 120),
                BackColor = Color.FromArgb(10, 10, 15),
                ForeColor = Color.Cyan,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                Text = $"¡Un {enemigo.Nombre} hostil bloquea tu paso!\nPoder ofensivo enemigo: {enemigo.DañoBase} | Probabilidad de escape: {enemigo.ProbabilidadEscape}%"
            };

            NexusButton btnLigero = CrearBotonInteractivo("Ataque Ligero (0 E)", new Rectangle(25, 290, 240, 42), Color.FromArgb(0, 120, 140));
            NexusButton btnPesado = CrearBotonInteractivo("Ataque Pesado (1 E)", new Rectangle(280, 290, 240, 42), Color.FromArgb(160, 50, 60));
            NexusButton btnBloquear = CrearBotonInteractivo("Bloquear (0 E | -50% Daño)", new Rectangle(25, 342, 240, 42), Color.FromArgb(70, 90, 130));
            NexusButton btnEscapar = CrearBotonInteractivo($"Escapar (1 E | {enemigo.ProbabilidadEscape}%)", new Rectangle(280, 342, 240, 42), Color.FromArgb(140, 110, 30));

            // Cada orden de combate tiene su propio efecto de sonido
            foreach (NexusButton orden in new[] { btnLigero, btnPesado, btnBloquear, btnEscapar })
                orden.SonidoClic = null;

            // Timer para flash + screen shake breve
            System.Windows.Forms.Timer timerFx = new System.Windows.Forms.Timer { Interval = 25 };
            Point origenVentana = Point.Empty;
            int framesFx = 0;
            bool sacudir = false;
            Color colorFlash = fondoNormal;
            Random rndShake = new Random();

            timerFx.Tick += (s, e) =>
            {
                if (framesFx <= 0)
                {
                    timerFx.Stop();
                    frmCombate.BackColor = fondoNormal;
                    if (origenVentana != Point.Empty) frmCombate.Location = origenVentana;
                    return;
                }
                framesFx--;
                frmCombate.BackColor = (framesFx % 2 == 0) ? colorFlash : fondoNormal;
                if (sacudir && origenVentana != Point.Empty)
                {
                    frmCombate.Location = new Point(
                        origenVentana.X + rndShake.Next(-6, 7),
                        origenVentana.Y + rndShake.Next(-4, 5));
                }
            };

            void DispararFx(Color flash, bool conSacudida)
            {
                if (framesFx <= 0) origenVentana = frmCombate.Location;
                colorFlash = flash;
                sacudir = conSacudida;
                framesFx = 7;
                timerFx.Start();
            }

            frmCombate.FormClosed += (s, e) =>
            {
                timerFx.Stop();
                timerFx.Dispose();
            };

            void RefrescarBarrasCombate()
            {
                lblEnemigo.Text = $"ENEMIGO: {enemigo.Nombre} (VIDA: {enemigo.Vida}/{enemigo.VidaMax} | DAÑO: {enemigo.DañoBase})";
                pbEnemigo.Value = Math.Max(0, Math.Min(enemigo.VidaMax, enemigo.Vida));
                lblCadete.Text = $"CADETE: {cadete.Nombre} (VIDA: {cadete.Vida}/{cadete.VidaMax} | ENERGÍA: {cadete.Energia}/{cadete.EnergiaMax})";
                pbCadete.Value = Math.Max(0, Math.Min(cadete.VidaMax, cadete.Vida));
            }

            void Terminar()
            {
                resuelto = true;
                partida.Expedicion.CombatePendiente = false;
                frmCombate.Close();
            }

            void EjecutarTurno(AccionCombate accion)
            {
                if (resuelto) return;

                TurnoCombate turno = Combate.ResolverTurno(cadete, enemigo, accion, Random.Shared);
                bool golpePesado = accion == AccionCombate.Pesado && !turno.SinEnergia;
                string msj;

                if (turno.Resultado == ResultadoTurno.Escape)
                {
                    Sonar(NexusSound.Escape);
                    AgregarLog($"Lograste escapar del {enemigo.Nombre}.", Color.Gold);
                    Terminar();
                    return;
                }

                switch (accion)
                {
                    case AccionCombate.Ligero:
                        Sonar(NexusSound.LightAttack);
                        msj = $"Ejecutas un ataque ligero causando {turno.DañoCausado} de daño.";
                        break;
                    case AccionCombate.Pesado:
                        Sonar(turno.SinEnergia ? NexusSound.Error : NexusSound.HeavyAttack);
                        msj = turno.SinEnergia
                            ? "Sin energía para ataque pesado. Pierdes el turno."
                            : $"¡Golpe pesado y contundente causando {turno.DañoCausado} de daño!";
                        break;
                    case AccionCombate.Bloquear:
                        Sonar(NexusSound.Block);
                        msj = "Levantas tu guardia, preparándote para el impacto.";
                        break;
                    default:
                        Sonar(NexusSound.Error);
                        msj = turno.SinEnergia
                            ? "Sin energía suficiente para escapar."
                            : "Intentaste escapar, pero el enemigo te acorraló.";
                        break;
                }

                if (turno.Resultado == ResultadoTurno.Victoria)
                {
                    cadete.BolsaFragmentos++;
                    partida.Expedicion.FragmentosObtenidos++;
                    realidadAsignada.MapaLocal[enemY, enemX] = '·';
                    partida.Expedicion.AvanzarObjetivo(ObjetivoExpedicion.Exterminador);
                    RefrescarBarrasCombate();
                    GenerarEfectoCelda(enemX, enemY, Color.SpringGreen, "+1 FRAG", 18);
                    AgregarLog($"¡{enemigo.Nombre} eliminado! Has ganado +1 Fragmento de Realidad.", Color.SpringGreen);
                    resuelto = true;
                    NexusDialog.Mostrar($"¡El {enemigo.Nombre} colapsa!\nHas ganado +1 Fragmento de Realidad.", "VICTORIA TÁCTICA", MessageBoxButtons.OK, MessageBoxIcon.Information, NexusSound.Victory);
                    Terminar();
                    return;
                }

                Sonar(NexusSound.Hit, 260);
                if (turno.Bloqueado)
                {
                    msj += $"\nEl enemigo ataca, pero tu bloqueo reduce el impacto a {turno.DañoRecibido} de daño.";
                    DispararFx(Color.FromArgb(20, 65, 90), false);
                }
                else
                {
                    msj += $"\nEl enemigo te golpea causando {turno.DañoRecibido} de daño.";
                    DispararFx(golpePesado ? Color.FromArgb(20, 95, 55) : Color.FromArgb(110, 22, 30), true);
                }

                rtbCombate.Text = msj;
                RefrescarBarrasCombate();

                if (turno.Resultado == ResultadoTurno.Derrota)
                {
                    resuelto = true;
                    NexusDialog.Mostrar("¡TUS SIGNOS VITALES HAN COLAPSADO!\nConexión neuronal terminada.", "GAME OVER", MessageBoxButtons.OK, MessageBoxIcon.Error, NexusSound.Defeat);
                    FinalizarExpedicion(ResultadoIncursion.Colapso);
                    cadete.Vida = cadete.VidaMax;
                    cadete.Energia = cadete.EnergiaMax;
                    Terminar();
                    DesconectarYVolverAPerfiles();
                }
                else
                {
                    MarcarCambios();
                }
            }

            btnLigero.Click += (s, e) => EjecutarTurno(AccionCombate.Ligero);
            btnPesado.Click += (s, e) => EjecutarTurno(AccionCombate.Pesado);
            btnBloquear.Click += (s, e) => EjecutarTurno(AccionCombate.Bloquear);
            btnEscapar.Click += (s, e) => EjecutarTurno(AccionCombate.Escapar);

            RefrescarBarrasCombate();
            frmCombate.Contenido.Controls.AddRange(new Control[] { lblEnemigo, pbEnemigo, lblCadete, pbCadete, rtbCombate, btnLigero, btnPesado, btnBloquear, btnEscapar });
            MostrarModal(frmCombate);
        }

        // =====================================================================
        // 5. MODAL DE INVENTARIO, CRAFTEO Y SELLADO DE ANOMALÍAS
        // =====================================================================
        private void AbrirModalInventario(bool sobreAnomalia)
        {
            if (!sobreAnomalia && enExpedicion) return;

            using NexusForm frmInv = new NexusForm
            {
                Text = sobreAnomalia ? "INTERFAZ DE MANIPULACIÓN // SELLAR ANOMALÍA" : "SISTEMA DE GESTIÓN Y SÍNTESIS (INVENTARIO)",
                AreaContenido = new Size(744, 471),
                BackColor = Color.FromArgb(16, 20, 28),
                ForeColor = Color.White,
                Font = new Font("Consolas", 10F)
            };

            Label lblRec = new Label { Bounds = new Rectangle(20, 15, 705, 25), ForeColor = Color.Cyan, Font = new Font("Consolas", 11F, FontStyle.Bold) };

            ListBox lstObjetos = new ListBox
            {
                Bounds = new Rectangle(20, 50, 320, 220),
                BackColor = Color.FromArgb(24, 30, 42),
                ForeColor = Color.SpringGreen,
                BorderStyle = BorderStyle.FixedSingle
            };

            RichTextBox rtbDetalle = new RichTextBox
            {
                Bounds = new Rectangle(355, 50, 370, 155),
                BackColor = Color.FromArgb(12, 15, 22),
                ForeColor = Color.White,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle
            };

            bool hayAnomaliaActiva = sobreAnomalia || (enExpedicion && realidadAsignada.MapaLocal[py, px] == '಄');

            Button btnUsarAnomalia = CrearBotonInteractivo(
                hayAnomaliaActiva ? "USAR EN ANOMALÍA (-2 E)" : "USAR (Solo en Anomalía)",
                new Rectangle(355, 218, 235, 52),
                Color.FromArgb(140, 40, 160));

            Button btnDescartar = CrearBotonInteractivo("DESCARTAR", new Rectangle(600, 218, 125, 52), Color.FromArgb(160, 45, 45));

            Label lblPistasTitulo = new Label { Text = "=== OBSERVACIONES (PISTAS DE LA REALIDAD ACTUAL) ===", Bounds = new Rectangle(20, 282, 700, 22), ForeColor = Color.Gold };
            ListBox lstPistas = new ListBox
            {
                Bounds = new Rectangle(20, 308, 705, 85),
                BackColor = Color.FromArgb(24, 30, 42),
                ForeColor = Color.Gold,
                BorderStyle = BorderStyle.FixedSingle
            };

            Button btnCraftPista = CrearBotonInteractivo("Craftear Pista (Coste: 3 Fragmentos)", new Rectangle(20, 408, 340, 42), Color.FromArgb(0, 120, 150));
            Button btnCraftObjeto = CrearBotonInteractivo("Craftear Objeto (Coste: 3 Restos)", new Rectangle(385, 408, 340, 42), Color.FromArgb(180, 110, 20));

            bool actualizandoLista = false;

            void ActualizarDetalleSeleccion()
            {
                int idx = lstObjetos.SelectedIndex;
                if (idx >= 0 && idx < cadete.Inventario.Count)
                {
                    Objeto sel = cadete.Inventario[idx];
                    rtbDetalle.Text =
                        $"=== ANÁLISIS DE EQUIPO ===\n" +
                        $"Nombre:   {sel.Nombre}\n" +
                        $"Usos:     {sel.Usos} restantes\n" +
                        $"Afinidad: Contrarresta [{sel.Contrarresta}]\n\n" +
                        $"Info: {sel.Descripcion}";

                    ConfigurarEstadoBoton(btnDescartar, true, Color.FromArgb(160, 45, 45));
                    ConfigurarEstadoBoton(btnUsarAnomalia, hayAnomaliaActiva, Color.FromArgb(140, 40, 160));
                }
                else
                {
                    rtbDetalle.Text = cadete.Inventario.Count == 0
                        ? "Tu mochila está vacía.\nRecolecta 3 Restos Tecnológicos para ensamblar un nuevo objeto."
                        : "Haz clic sobre un objeto de la lista izquierda para analizarlo, descartarlo o utilizarlo.";

                    ConfigurarEstadoBoton(btnDescartar, false, Color.FromArgb(160, 45, 45));
                    ConfigurarEstadoBoton(btnUsarAnomalia, false, Color.FromArgb(140, 40, 160));
                }
            }

            void RecargarListasInventario(int indiceDeseado = 0)
            {
                actualizandoLista = true;
                lblRec.Text = $"FRAGMENTOS: {cadete.BolsaFragmentos}  |  RESTOS: {cadete.Restos}  |  MOCHILA: {cadete.Inventario.Count}/{cadete.CapacidadInventario}  |  ENERGÍA: {cadete.Energia}";

                lstObjetos.Items.Clear();
                for (int i = 0; i < cadete.Inventario.Count; i++)
                    lstObjetos.Items.Add($"{i + 1}. {cadete.Inventario[i].Nombre} (Usos: {cadete.Inventario[i].Usos})");

                lstPistas.Items.Clear();
                if (cadete.Observaciones.Count == 0)
                    lstPistas.Items.Add("No tienes pistas registradas de esta realidad.");
                else
                    foreach (string p in cadete.Observaciones) lstPistas.Items.Add($"• {p}");

                if (cadete.Inventario.Count > 0)
                {
                    int idxValido = Math.Max(0, Math.Min(indiceDeseado, cadete.Inventario.Count - 1));
                    lstObjetos.SelectedIndex = idxValido;
                }

                actualizandoLista = false;
                ActualizarDetalleSeleccion();
            }

            lstObjetos.SelectedIndexChanged += (s, e) =>
            {
                if (!actualizandoLista) ActualizarDetalleSeleccion();
            };

            btnCraftPista.Click += (s, e) =>
            {
                if (cadete.BolsaFragmentos < 3)
                {
                    NexusDialog.Mostrar("No tienes suficientes Fragmentos de Anomalía (Necesitas 3).", "ERROR DE SÍNTESIS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                cadete.BolsaFragmentos -= 3;
                string[] pistasTiempo = { "Miras tu reloj y las manecillas giran frenéticamente en reversa.", "La lluvia se detiene en el aire frente a tus ojos, congelada.", "Una planta brota y se convierte en polvo en un solo parpadeo." };
                string[] pistasEspacio = { "Caminas diez metros en línea recta y regresas a tu origen.", "Un pilar a lo lejos se encoge hasta caber en tu mano al acercarte.", "El camino se bifurca en tres direcciones que llevan a la misma roca." };
                string[] pistasMente = { "Un recuerdo de infancia aflora, pero le pertenece a otra persona.", "Las sombras en tu visión toman formas humanoides decepcionadas.", "Las letras del menú parpadean y se vuelven símbolos arcanos." };
                string[] pistasSilencio = { "Pisas una rama seca. Se rompe, pero el crujido es un vacío absoluto.", "Gritas con todas tus fuerzas, pero no sale sonido de tu garganta.", "La quietud es tan antinatural que sientes presión en los oídos." };

                Random rndP = new Random();
                string pistaSel = realidadAsignada.Anomalia switch
                {
                    Anomalia.Tiempo => pistasTiempo[rndP.Next(pistasTiempo.Length)],
                    Anomalia.Espacio => pistasEspacio[rndP.Next(pistasEspacio.Length)],
                    Anomalia.Mente => pistasMente[rndP.Next(pistasMente.Length)],
                    _ => pistasSilencio[rndP.Next(pistasSilencio.Length)]
                };
                cadete.Observaciones.Add(pistaSel);
                Sonar(NexusSound.PickupFragment);
                canvasMapa.Invalidate();
                AgregarLog($"Nueva pista sintetizada: \"{pistaSel}\"", Color.Gold);
                RecargarListasInventario(lstObjetos.SelectedIndex);
                ActualizarHUD();
            };

            btnCraftObjeto.Click += (s, e) =>
            {
                if (cadete.Restos < 3)
                {
                    NexusDialog.Mostrar("No tienes suficientes Restos Tecnológicos (Necesitas 3).", "ERROR DE INGENIERÍA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (cadete.Inventario.Count >= cadete.CapacidadInventario)
                {
                    NexusDialog.Mostrar("Tu mochila está llena. Descarta un objeto o amplía tu inventario en la Tienda.", "INVENTARIO LLENO", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                cadete.Restos -= 3;
                Objeto nuevo = new Objeto();
                cadete.RecogerObjeto(nuevo);
                Sonar(NexusSound.PickupScrap);
                AgregarLog($"Objeto ensamblado: {nuevo.Nombre} (Contrarresta {nuevo.Contrarresta}).", Color.SpringGreen);
                RecargarListasInventario(cadete.Inventario.Count - 1);
                ActualizarHUD();
            };

            btnDescartar.Click += (s, e) =>
            {
                int idx = lstObjetos.SelectedIndex;
                if (idx < 0 || idx >= cadete.Inventario.Count) return;

                Objeto obj = cadete.Inventario[idx];
                if (NexusDialog.Mostrar($"¿Descartar y destruir '{obj.Nombre}'?", "CONFIRMAR", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    cadete.DescartarObjeto(obj);
                    AgregarLog($"{obj.Nombre} fue destruido y descartado del inventario.", Color.LightCoral);
                    RecargarListasInventario(idx - 1);
                    ActualizarHUD();
                }
            };

            btnUsarAnomalia.Click += (s, e) =>
            {
                int idx = lstObjetos.SelectedIndex;
                if (idx < 0 || idx >= cadete.Inventario.Count)
                {
                    NexusDialog.Mostrar("Selecciona primero un objeto de la lista.", "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (cadete.Energia < 2)
                {
                    NexusDialog.Mostrar("Energía insuficiente para manipular la anomalía (Requiere 2 E).", "NEXUS ADVIERTE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                cadete.Energia -= 2;
                Objeto objUsado = cadete.Inventario[idx];
                objUsado.Usos--;

                if (objUsado.Contrarresta == realidadAsignada.Anomalia)
                {
                    realidadAsignada.Estabilidad += 30;
                    realidadAsignada.MapaLocal[py, px] = '·';
                    GenerarEfectoCelda(px, py, Color.Magenta, "+30% EST", 20);
                    AgregarLog($"[ÉXITO]: '{objUsado.Nombre}' resonó con la anomalía. Fisura sellada (+30% Estabilidad).", Color.SpringGreen);
                    NexusDialog.Mostrar($"[ÉXITO]: La frecuencia de '{objUsado.Nombre}' resuena perfectamente.\nLa fisura cuántica se cierra (+30% Estabilidad).", "FISURA SELLADA", MessageBoxButtons.OK, MessageBoxIcon.Information, NexusSound.PickupFragment);
                }
                else
                {
                    realidadAsignada.Estabilidad -= 15;
                    GenerarEfectoCelda(px, py, Color.Red, "-15% EST", 14);
                    AgregarLog($"[INEFICAZ]: '{objUsado.Nombre}' no corresponde a esta anomalía (-15% Estabilidad).", Color.Red);
                    NexusDialog.Mostrar($"[INEFICAZ]: ¡Error! Tu interferencia con '{objUsado.Nombre}' empeoró la situación (-15% Estabilidad).", "INTERFERENCIA FALLIDA", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                if (objUsado.Usos <= 0)
                {
                    cadete.DescartarObjeto(objUsado);
                    AgregarLog($"El límite de integridad de '{objUsado.Nombre}' llegó a cero y se desintegró.", Color.Gold);
                    NexusDialog.Mostrar($"El límite de integridad de '{objUsado.Nombre}' llegó a cero. Se ha desintegrado.", "SISTEMA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                ActualizarHUD();
                canvasMapa.Invalidate();
                frmInv.Close();
            };

            RecargarListasInventario(0);

            frmInv.Contenido.Controls.AddRange(new Control[]
            {
                lblRec, lstObjetos, rtbDetalle, btnUsarAnomalia, btnDescartar,
                lblPistasTitulo, lstPistas, btnCraftPista, btnCraftObjeto
            });
            MostrarModal(frmInv);
            GuardarJuego();
            this.Focus();
        }

        // =====================================================================
        // 6. MODAL DIDÁCTICO DE SOPORTE VITAL — FILTRO DE SEGURIDAD C#
        // =====================================================================
        private void AbrirModalSoporteVital(bool desdeCasillaMapa)
        {
            if (!desdeCasillaMapa && enExpedicion) return;

            if (!desdeCasillaMapa && cadete.Energia >= cadete.EnergiaMax)
            {
                NexusDialog.Mostrar("Los niveles de energía ya están al máximo.", "SOPORTE VITAL", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            PreguntaCSharp preg = bancoPreguntas.ObtenerSiguientePregunta();
            bool tieneCodigo = !string.IsNullOrWhiteSpace(preg.CodigoEjemplo);
            bool respondida = false;
            int segundosRestantes = 25;

            using NexusForm frmTrivia = new NexusForm
            {
                Text = "SOPORTE VITAL // FILTRO DE SEGURIDAD C#",
                AreaContenido = new Size(664, (tieneCodigo ? 610 : 525) - 39),
                PermitirCerrar = false,
                BackColor = Color.FromArgb(14, 18, 28),
                ForeColor = Color.White,
                Font = new Font("Consolas", 10F)
            };

            Label lblMeta = new Label
            {
                Text = $"CATEGORÍA: {preg.Categoria.ToUpper()}\nDIFICULTAD: {preg.Dificultad.ToUpper()}",
                Bounds = new Rectangle(22, 3, 470, 37),
                ForeColor = Color.Cyan,
                Font = new Font("Consolas", 9F, FontStyle.Bold)
            };

            Label lblTiempo = new Label
            {
                Text = "TIEMPO: 25s",
                Bounds = new Rectangle(500, 14, 145, 24),
                ForeColor = Color.SpringGreen,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Consolas", 10.5F, FontStyle.Bold)
            };

            NexusBar pbTiempo = new NexusBar
            {
                Bounds = new Rectangle(22, 42, 620, 14),
                Maximum = 25,
                Value = 25,
                FillColor = NexusTheme.Verde
            };

            Label lblEnunciado = new Label
            {
                Text = preg.Enunciado,
                Bounds = new Rectangle(22, 66, 620, 52),
                ForeColor = Color.Gold,
                Font = new Font("Consolas", 10.5F, FontStyle.Bold)
            };

            int yActual = 122;
            RichTextBox rtbCodigo = null;
            if (tieneCodigo)
            {
                rtbCodigo = new RichTextBox
                {
                    Bounds = new Rectangle(22, yActual, 620, 78),
                    BackColor = Color.FromArgb(8, 11, 17),
                    ForeColor = Color.FromArgb(140, 235, 255),
                    Font = new Font("Consolas", 10F),
                    ReadOnly = true,
                    BorderStyle = BorderStyle.FixedSingle,
                    Text = preg.CodigoEjemplo
                };
                yActual += 90;
            }

            string[] letras = { "A", "B", "C", "D" };
            NexusButton[] botonesOpciones = new NexusButton[4];

            for (int i = 0; i < 4; i++)
            {
                NexusButton btnOpc = CrearBotonInteractivo(
                    $"{letras[i]})  {preg.Opciones[i]}",
                    new Rectangle(22, yActual + (i * 48), 620, 40),
                    Color.FromArgb(30, 42, 66));
                btnOpc.SonidoClic = null; // Suena el resultado de la respuesta
                btnOpc.TextAlign = ContentAlignment.MiddleLeft;
                btnOpc.Padding = new Padding(12, 0, 8, 0);
                botonesOpciones[i] = btnOpc;
            }

            yActual += (4 * 48) + 8;

            RichTextBox rtbExplicacion = new RichTextBox
            {
                Bounds = new Rectangle(22, yActual, 620, 92),
                BackColor = Color.FromArgb(10, 14, 22),
                ForeColor = Color.LightGray,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                Text = "Selecciona la opción correcta antes de que se agote el tiempo para extraer +5 de Energía."
            };

            Button btnContinuar = CrearBotonInteractivo(
                "CONTINUAR",
                new Rectangle(220, yActual + 102, 225, 42),
                Color.FromArgb(0, 145, 115));
            ConfigurarEstadoBoton(btnContinuar, false, Color.FromArgb(0, 145, 115));

            System.Windows.Forms.Timer timerTrivia = new System.Windows.Forms.Timer { Interval = 1000 };

            void ResolverTrivia(int indiceElegido, bool porTiempoAgotado)
            {
                if (respondida) return;
                respondida = true;
                timerTrivia.Stop();

                cadete.PreguntasCSharpRespondidas++;
                bool acerto = !porTiempoAgotado && (indiceElegido == preg.IndiceCorrecto);

                // Bloquear botones y resaltar respuesta correcta / incorrecta
                for (int i = 0; i < 4; i++)
                {
                    botonesOpciones[i].Enabled = false;
                    if (i == preg.IndiceCorrecto)
                        botonesOpciones[i].Resultado = EstadoResultado.Correcto;
                    else if (i == indiceElegido && !acerto)
                        botonesOpciones[i].Resultado = EstadoResultado.Incorrecto;
                }

                Sonar(acerto ? NexusSound.TriviaCorrect
                    : porTiempoAgotado ? NexusSound.TriviaTimeout
                    : NexusSound.TriviaWrong);

                string encabezadoResultado;
                if (acerto)
                {
                    cadete.PreguntasCSharpAcertadas++;
                    cadete.Energia += 5;
                    encabezadoResultado = "[AUTORIZACIÓN ACEPTADA] ¡Respuesta correcta! (+5 Energía recuperada).";
                    rtbExplicacion.ForeColor = Color.SpringGreen;
                    AgregarLog("[SOPORTE VITAL C#]: Respuesta correcta (+5 Energía recuperada).", Color.SpringGreen);
                    if (desdeCasillaMapa) GenerarEfectoCelda(px, py, Color.SpringGreen, "+5 E", 16);
                }
                else if (realidadAsignada.Estabilidad > 50)
                {
                    cadete.Energia += 1;
                    encabezadoResultado = porTiempoAgotado
                        ? "[TIEMPO AGOTADO] Extracción mínima (+1 Energía). La realidad resistió el impacto."
                        : "[DENEGADO] Respuesta incorrecta. Extracción mínima (+1 Energía).";
                    rtbExplicacion.ForeColor = Color.Gold;
                    AgregarLog("[SOPORTE VITAL C#]: Fallo de filtro. Extracción mínima (+1 Energía).", Color.Gold);
                    if (desdeCasillaMapa) GenerarEfectoCelda(px, py, Color.Gold, "+1 E", 10);
                }
                else
                {
                    cadete.Energia += 1;
                    realidadAsignada.Estabilidad -= 15;
                    encabezadoResultado = porTiempoAgotado
                        ? "[CRÍTICO - TIEMPO AGOTADO] Falla grave: -15% Estabilidad (+1 Energía)."
                        : "[CRÍTICO] Falla grave en sector inestable: -15% Estabilidad (+1 Energía).";
                    rtbExplicacion.ForeColor = Color.LightCoral;
                    AgregarLog("[CRÍTICO C#]: Falla en soporte vital drenó la estabilidad (-15% Estabilidad, +1 Energía).", Color.Red);
                    if (desdeCasillaMapa) GenerarEfectoCelda(px, py, Color.Red, "-15% EST", 14);
                }

                rtbExplicacion.Text = $"{encabezadoResultado}\n\nEXPLICACIÓN DIDÁCTICA:\n{preg.Explicacion}";
                ConfigurarEstadoBoton(btnContinuar, true, Color.FromArgb(0, 145, 115));
                frmTrivia.AcceptButton = btnContinuar;
                btnContinuar.Focus();
            }

            for (int i = 0; i < 4; i++)
            {
                int opcionIdx = i;
                botonesOpciones[i].Click += (s, e) => ResolverTrivia(opcionIdx, false);
            }

            timerTrivia.Tick += (s, e) =>
            {
                segundosRestantes--;
                pbTiempo.Value = Math.Max(0, segundosRestantes);
                lblTiempo.Text = $"TIEMPO: {segundosRestantes:D2}s";

                if (segundosRestantes <= 5) lblTiempo.ForeColor = Color.Red;
                else if (segundosRestantes <= 10) lblTiempo.ForeColor = Color.Gold;
                if (segundosRestantes <= 10) pbTiempo.FillColor = segundosRestantes <= 5 ? NexusTheme.Rojo : NexusTheme.Oro;

                if (segundosRestantes <= 0)
                    ResolverTrivia(-1, true);
            };

            btnContinuar.Click += (s, e) => frmTrivia.Close();

            // La pregunta debe responderse (o agotarse el tiempo) antes de cerrar.
            frmTrivia.FormClosing += (s, e) =>
            {
                if (!respondida && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            };

            frmTrivia.FormClosed += (s, e) =>
            {
                timerTrivia.Stop();
                timerTrivia.Dispose();
            };

            frmTrivia.Contenido.Controls.Add(lblMeta);
            frmTrivia.Contenido.Controls.Add(lblTiempo);
            frmTrivia.Contenido.Controls.Add(pbTiempo);
            frmTrivia.Contenido.Controls.Add(lblEnunciado);
            if (rtbCodigo != null) frmTrivia.Contenido.Controls.Add(rtbCodigo);
            frmTrivia.Contenido.Controls.AddRange(botonesOpciones);
            frmTrivia.Contenido.Controls.Add(rtbExplicacion);
            frmTrivia.Contenido.Controls.Add(btnContinuar);

            timerTrivia.Start();
            MostrarModal(frmTrivia, NexusSound.TriviaStart, desdeCasillaMapa ? 300 : 0);

            VerificarTurnoIris();
            if (partida == null) return;
            ActualizarHUD();
            GuardarJuego();
            this.Focus();
        }

        // =====================================================================
        // 7. MODAL DE TIENDA DE PROFICIENCIA
        // =====================================================================
        private void AbrirModalTienda()
        {
            if (enExpedicion) return;

            using NexusForm frmTienda = new NexusForm
            {
                Text = "TIENDA DE PROFICIENCIA NEXUS // MERCADO DE SOFTWARE",
                AreaContenido = new Size(604, 301),
                BackColor = Color.FromArgb(20, 18, 30),
                ForeColor = Color.White,
                Font = new Font("Consolas", 10F)
            };

            Label lblPts = new Label
            {
                Bounds = new Rectangle(25, 20, 560, 30),
                ForeColor = Color.Violet,
                Font = new Font("Consolas", 12F, FontStyle.Bold)
            };

            Button btnUpInv = CrearBotonInteractivo("", new Rectangle(25, 65, 555, 55), Color.FromArgb(50, 80, 130));
            Button btnUpVida = CrearBotonInteractivo("", new Rectangle(25, 135, 555, 55), Color.FromArgb(130, 45, 70));
            Button btnUpEne = CrearBotonInteractivo("", new Rectangle(25, 205, 555, 55), Color.FromArgb(30, 120, 100));

            void ActualizarTextosTienda()
            {
                int cInv = cadete.CalcularCosto(cadete.UpgradesInv);
                int cVida = cadete.CalcularCosto(cadete.UpgradesVida);
                int cEne = cadete.CalcularCosto(cadete.UpgradesEnergia);

                lblPts.Text = $"PUNTOS DE PROFICIENCIA DISPONIBLES: {cadete.PuntosProficiencia} PTS";
                btnUpInv.Text = $"Módulo de Almacenamiento (Inv. Max +1) | Nv: {cadete.UpgradesInv} | Coste: {cInv} pts";
                btnUpVida.Text = $"Refuerzo de Biomasa (Vida Max +20)     | Nv: {cadete.UpgradesVida} | Coste: {cVida} pts";
                btnUpEne.Text = $"Batería Cuántica (Energía Max +2)      | Nv: {cadete.UpgradesEnergia} | Coste: {cEne} pts";
            }

            btnUpInv.Click += (s, e) =>
            {
                int c = cadete.CalcularCosto(cadete.UpgradesInv);
                if (cadete.PuntosProficiencia >= c)
                {
                    cadete.PuntosProficiencia -= c;
                    cadete.UpgradesInv++;
                    cadete.CapacidadInventario++;
                    Sonar(NexusSound.PickupFragment, 90);
                    AgregarLog($"Mejora adquirida: Capacidad de Mochila aumentada a {cadete.CapacidadInventario}.", Color.SpringGreen);
                    ActualizarTextosTienda();
                    ActualizarHUD();
                }
                else NexusDialog.Mostrar("Puntos de proficiencia insuficientes.", "TRANSACCIÓN RECHAZADA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };

            btnUpVida.Click += (s, e) =>
            {
                int c = cadete.CalcularCosto(cadete.UpgradesVida);
                if (cadete.PuntosProficiencia >= c)
                {
                    cadete.PuntosProficiencia -= c;
                    cadete.UpgradesVida++;
                    cadete.VidaMax += 20;
                    cadete.Vida += 20;
                    Sonar(NexusSound.PickupFragment, 90);
                    AgregarLog($"Mejora adquirida: Vida Máxima aumentada a {cadete.VidaMax}.", Color.SpringGreen);
                    ActualizarTextosTienda();
                    ActualizarHUD();
                }
                else NexusDialog.Mostrar("Puntos de proficiencia insuficientes.", "TRANSACCIÓN RECHAZADA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };

            btnUpEne.Click += (s, e) =>
            {
                int c = cadete.CalcularCosto(cadete.UpgradesEnergia);
                if (cadete.PuntosProficiencia >= c)
                {
                    cadete.PuntosProficiencia -= c;
                    cadete.UpgradesEnergia++;
                    cadete.EnergiaMax += 2;
                    cadete.Energia += 2;
                    Sonar(NexusSound.PickupFragment, 90);
                    AgregarLog($"Mejora adquirida: Energía Máxima aumentada a {cadete.EnergiaMax}.", Color.SpringGreen);
                    ActualizarTextosTienda();
                    ActualizarHUD();
                }
                else NexusDialog.Mostrar("Puntos de proficiencia insuficientes.", "TRANSACCIÓN RECHAZADA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };

            ActualizarTextosTienda();
            frmTienda.Contenido.Controls.AddRange(new Control[] { lblPts, btnUpInv, btnUpVida, btnUpEne });
            MostrarModal(frmTienda);
            GuardarJuego();
            this.Focus();
        }

        // =====================================================================
        // 8. MODAL DE ESTADO Y MANUAL DEL SIMULADOR
        // =====================================================================
        private void AbrirModalManualYEstado()
        {
            if (enExpedicion) return;

            string eval = realidadAsignada.Estabilidad >= 80 ? "ESTABLE" : "INESTABLE";
            double precisionCSharp = cadete.PreguntasCSharpRespondidas > 0
                ? (cadete.PreguntasCSharpAcertadas * 100.0) / cadete.PreguntasCSharpRespondidas
                : 0.0;

            string texto =
                $"=== ESTADO DEL SISTEMA ===\n" +
                $"• Explorador: {cadete.Nombre} ({cadete.Edad} años)\n" +
                $"• Nivel del Cadete: {cadete.Nivel} (Experiencia: {cadete.Experiencia}/100)\n" +
                $"• Evaluación de la realidad ({realidadAsignada.Nombre}): {eval} ({realidadAsignada.Estabilidad}%)\n" +
                $"• Precisión Módulo Didáctico C#: {cadete.PreguntasCSharpAcertadas}/{cadete.PreguntasCSharpRespondidas} ({precisionCSharp:F1}%)\n\n" +
                $"=== BASE DE DATOS: MANUAL DE SUPERVIVENCIA 2.0 ===\n\n" +
                $"1. SUPERVIVENCIA Y EXTRACCIÓN:\n" +
                $"Cada 3 pasos consumes 1 de Energía. Si llega a cero, tu soporte vital colapsa. Recarga energía superando trivias de C# al pisar Núcleos de Energía o desde el Campamento. Para congelar el mapa, sitúate sobre la Base o un Campamento y presiona ESPACIO.\n\n" +
                $"2. RECOLECCIÓN Y SÍNTESIS:\n" +
                $"Encuentra Restos Tecnológicos y gasta 3 en el Inventario para ensamblar un Objeto. Elimina Enemigos para obtener Fragmentos y gasta 3 para decodificar una Pista Sensorial.\n\n" +
                $"3. COMBATE TÁCTICO:\n" +
                $"Usa Ataques Ligeros (0 E), Golpes Pesados (1 E), Bloquear (reduce daño a la mitad) o Escapar (1 E).\n\n" +
                $"4. SELLANDO LA ANOMALÍA:\n" +
                $"Pisa las Fisuras Cuánticas (anomalías) y usa el Objeto que contrarreste la anomalía de esta realidad (Tiempo, Espacio, Mente o Silencio). Si aciertas, la Estabilidad sube +30%. Al llegar a 100%, puedes Extraer el universo entero (+100 EXP). Las anomalías se ven magenta hasta que sintetizas tu primera pista; después muestran el color de su tipo.\n\n" +
                $"NEXUS v2.0 — Desarrollado por Sebastián Zubieta Quiroga";

            NexusDialog.Mostrar(texto, "ESTADO Y MANUAL DEL SIMULADOR 2.0", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Focus();
        }

        // =====================================================================
        // 9. MODAL DEL ATLAS DE REALIDADES (18x12 CUADRANTES)
        // =====================================================================
        private void AbrirModalAtlas()
        {
            if (enExpedicion) return;

            AtlasRealidades atlas = AtlasRealidades.Construir(partida, Random.Shared);

            using GeometricRenderer dibujoAtlas = new GeometricRenderer();

            using NexusForm frmAtlas = new NexusForm
            {
                Text = "ATLAS MULTIVERSAL DE REALIDADES [18 Filas x 12 Columnas]",
                AreaContenido = new Size(664, 625),
                BackColor = Color.FromArgb(14, 16, 24),
                ForeColor = Color.White,
                Font = new Font("Consolas", 9.5F)
            };

            BufferedCanvas canvasAtlas = new BufferedCanvas
            {
                Bounds = new Rectangle(20, 12, 625, 470),
                BackColor = NexusTheme.Fondo,
                BorderStyle = BorderStyle.FixedSingle
            };

            static EstadoSector Estado(string simbolo)
                => simbolo == AtlasRealidades.Extraido ? EstadoSector.Extraido
                 : simbolo == AtlasRealidades.Inestable ? EstadoSector.Inestable : EstadoSector.Vacio;

            canvasAtlas.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(NexusTheme.Fondo);

                float k = Math.Min(canvasAtlas.ClientSize.Width / 623f, canvasAtlas.ClientSize.Height / 468f);
                int cellW = (int)(44 * k), cellH = (int)(24 * k);
                int offsetX = (canvasAtlas.ClientSize.Width - cellW * AtlasRealidades.Ancho + (int)(32 * k)) / 2;
                int offsetY = (int)(28 * k);
                Font f = NexusTheme.Escalada(9.5F, k, FontStyle.Bold);

                for (int c = 0; c < AtlasRealidades.Ancho; c++)
                    TextRenderer.DrawText(g, $"{c:D2}", f, new Rectangle(offsetX + c * cellW, 4, cellW, offsetY - 6), Color.Cyan, TextFormatFlags.HorizontalCenter);

                for (int r = 0; r < AtlasRealidades.Alto; r++)
                {
                    TextRenderer.DrawText(g, $"{r:D2}", f, new Rectangle(offsetX - (int)(44 * k), offsetY + r * cellH, (int)(40 * k), cellH), Color.Cyan, TextFormatFlags.VerticalCenter);
                    for (int c = 0; c < AtlasRealidades.Ancho; c++)
                    {
                        dibujoAtlas.DibujarSector(g,
                            new RectangleF(offsetX + c * cellW, offsetY + r * cellH, cellW, cellH),
                            Estado(atlas.ObtenerSimbolo(r, c)),
                            NexusTheme.ColorAnomalia(AtlasRealidades.Dominio(r, c)));
                    }
                }

                // Ejes que separan los cuatro cuadrantes
                Pen eje = dibujoAtlas.Lapiz(Color.FromArgb(150, NexusTheme.Cian), 2F);
                int medioX = offsetX + AtlasRealidades.Ancho / 2 * cellW;
                int medioY = offsetY + AtlasRealidades.Alto / 2 * cellH;
                g.DrawLine(eje, medioX, offsetY, medioX, offsetY + AtlasRealidades.Alto * cellH);
                g.DrawLine(eje, offsetX, medioY, offsetX + AtlasRealidades.Ancho * cellW, medioY);
            };

            BufferedCanvas leyendaAtlas = new BufferedCanvas { Bounds = new Rectangle(20, 488, 625, 26) };
            leyendaAtlas.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float k = leyendaAtlas.ClientSize.Width / 625f;
                int x = 0;

                void Entrada(string nombre, EstadoSector estado, Color color, int ancho)
                {
                    int alto = leyendaAtlas.ClientSize.Height - 4;
                    dibujoAtlas.DibujarSector(g, new RectangleF(x, 2, 24 * k, alto), estado, color);
                    TextRenderer.DrawText(g, nombre, NexusTheme.Escalada(8.5F, k, FontStyle.Bold),
                        new Rectangle(x + (int)(27 * k), 2, (int)((ancho - 27) * k), alto), Color.LightGray, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    x += (int)(ancho * k);
                }

                foreach (Anomalia a in new[] { Anomalia.Tiempo, Anomalia.Espacio, Anomalia.Mente, Anomalia.Silencio })
                    Entrada(a.ToString(), EstadoSector.Vacio, NexusTheme.ColorAnomalia(a), 100);
                Entrada("Inestable", EstadoSector.Inestable, Color.Gray, 112);
                Entrada("Extraída", EstadoSector.Extraido, NexusTheme.Cian, 112);
            };

            NexusNumeric numFila = new NexusNumeric { Bounds = new Rectangle(125, 524, 96, 28), Minimum = 0, Maximum = AtlasRealidades.Alto - 1, ForeColor = Color.Cyan };
            NexusNumeric numCol = new NexusNumeric { Bounds = new Rectangle(366, 524, 96, 28), Minimum = 0, Maximum = AtlasRealidades.Ancho - 1, ForeColor = Color.Cyan };
            Label lF = new Label { Text = "Fila (0-17):", Bounds = new Rectangle(20, 524, 104, 28), TextAlign = ContentAlignment.MiddleLeft };
            Label lC = new Label { Text = "Columna (0-11):", Bounds = new Rectangle(237, 524, 128, 28), TextAlign = ContentAlignment.MiddleLeft };
            NexusButton btnEscanear = CrearBotonInteractivo("ESCANEAR SECTOR", new Rectangle(480, 520, 165, 36), Color.FromArgb(0, 130, 160));

            btnEscanear.Click += (s, e) =>
            {
                int f = numFila.Value;
                int c = numCol.Value;
                string estado = Estado(atlas.ObtenerSimbolo(f, c)) switch
                {
                    EstadoSector.Extraido => "Realidad extraída",
                    EstadoSector.Inestable => "Señal inestable",
                    _ => "Sin registro"
                };
                NexusDialog.Mostrar($"Coordenadas [{f:D2}, {c:D2}] analizadas.\nDominio Cuántico: {AtlasRealidades.Dominio(f, c)}\nEstado de Celda: {estado}", "ESCÁNER DEL ATLAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            NexusButton btnHistorial = CrearBotonInteractivo("HISTORIAL DE INCURSIONES", new Rectangle(20, 570, 625, 38), Color.FromArgb(70, 70, 120));
            btnHistorial.Click += (s, e) => AbrirModalHistorial();

            frmAtlas.Contenido.Controls.AddRange(new Control[] { canvasAtlas, leyendaAtlas, lF, numFila, lC, numCol, btnEscanear, btnHistorial });
            MostrarModal(frmAtlas);
            this.Focus();
        }

        private void AbrirModalHistorial()
        {
            List<RegistroIncursion> registros = partida.Historial.OrderByDescending(r => r.FechaFin).ToList();

            using NexusForm frmHistorial = new NexusForm
            {
                Text = "BITÁCORA DE INCURSIONES",
                AreaContenido = new Size(764, 421),
                BackColor = Color.FromArgb(14, 16, 24),
                ForeColor = Color.White,
                Font = new Font("Consolas", 9.5F)
            };

            string resumen = registros.Count == 0
                ? "Todavía no hay incursiones registradas."
                : $"Total: {registros.Count}   |   " + string.Join("   |   ", registros
                    .GroupBy(r => r.Resultado)
                    .OrderBy(g => g.Key)
                    .Select(g => $"{NombreResultado(g.Key)}: {g.Count()}")) +
                  $"   |   Fragmentos: {registros.Sum(r => r.FragmentosObtenidos)}";

            Label lblResumen = new Label { Text = resumen, Bounds = new Rectangle(20, 12, 724, 24), ForeColor = Color.Cyan };

            ListBox lista = new ListBox
            {
                Bounds = new Rectangle(20, 68, 724, 335),
                BackColor = Color.FromArgb(22, 26, 35),
                ForeColor = Color.SpringGreen,
                BorderStyle = BorderStyle.FixedSingle,
                HorizontalScrollbar = true,
                IntegralHeight = false
            };

            const string formato = "{0,-17}{1,-34}{2,-10}{3,4}%{4,6}";
            Label lblCabecera = new Label
            {
                Text = string.Format(formato, "FECHA", "REALIDAD", "RESULTADO", "EST", "FRAG"),
                Bounds = new Rectangle(20, 42, 724, 22),
                ForeColor = Color.Gold
            };

            foreach (RegistroIncursion r in registros)
            {
                string nombre = r.NombreRealidad.Length > 32 ? r.NombreRealidad.Substring(0, 31) + "…" : r.NombreRealidad;
                lista.Items.Add(string.Format(formato, r.FechaFin.ToString("dd/MM/yy HH:mm"), nombre,
                    NombreResultado(r.Resultado), r.EstabilidadFinal, r.FragmentosObtenidos));
            }

            frmHistorial.Contenido.Controls.AddRange(new Control[] { lblResumen, lblCabecera, lista });
            MostrarModal(frmHistorial);
        }

        private static string NombreResultado(ResultadoIncursion resultado) => resultado switch
        {
            ResultadoIncursion.Extraida => "Extraída",
            ResultadoIncursion.Evacuada => "Evacuada",
            _ => "Colapso"
        };

        // =====================================================================
        // 10. EXTRACCIÓN DE REALIDAD (100% ESTABILIDAD) Y TURNO DE I.R.I.S.
        // =====================================================================
        private void IniciarExtraccionRealidad()
        {
            if (enExpedicion) return;

            if (realidadAsignada.Estabilidad < 100)
            {
                NexusDialog.Mostrar($"Estabilidad actual: {realidadAsignada.Estabilidad}%.\nSe requiere alcanzar el 100% de Estabilidad sellando fisuras para extraer la realidad.",
                    "ESTABILIDAD INSUFICIENTE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            cadete.Experiencia += 100;
            cadete.LimpiarObservaciones();
            realidadAsignada.Extraida = true;

            var (fila, columna) = AtlasRealidades.AsignarSector(partida.Historial, realidadAsignada.Anomalia, Random.Shared);
            realidadAsignada.CoordenadaX = fila;
            realidadAsignada.CoordenadaY = columna;
            partida.Expedicion.Reiniciar(realidadAsignada);
            partida.RegistrarIncursion(ResultadoIncursion.Extraida, fila, columna);

            string anterior = realidadAsignada.Nombre;
            partida.RealidadActual = new Realidad();
            partida.Expedicion.Reiniciar(realidadAsignada);
            visualPx = px;
            visualPy = py;

            ActualizarHUD();
            canvasMapa.Invalidate();
            GuardarJuego();

            AgregarLog($"¡MATRIZ '{anterior}' ESTABILIZADA Y EXTRAÍDA! (+100 EXP). Nueva realidad asignada: {realidadAsignada.Nombre}.", Color.SpringGreen);
            NexusDialog.Mostrar($"¡Matriz '{anterior}' estabilizada con éxito!\n+100 EXP otorgados.\n\nSincronizando nueva realidad en Campamento: {realidadAsignada.Nombre}",
                "EXTRACCIÓN MULTIVERSAL EXITOSA", MessageBoxButtons.OK, MessageBoxIcon.Information, NexusSound.Extraction);
            this.Focus();
        }

        private void TimerIris_Tick(object sender, EventArgs e)
        {
            if (!pnlJuego.Visible || partida == null || irisActual == null) return;

            parpadeoAlerta = !parpadeoAlerta;
            irisActual.EscanearVulnerabilidad(realidadAsignada, out string alertaSombra);

            if (!string.IsNullOrEmpty(alertaSombra))
                AgregarLog(alertaSombra, Color.Gold);

            // La alerta suena una sola vez, cuando I.R.I.S. despierta; los avisos periódicos son solo texto.
            if (estadoIrisAnterior == EstadoIris.Dormida && irisActual.EstadoActual == EstadoIris.Acechando)
                Sonar(NexusSound.IrisAlert);
            estadoIrisAnterior = irisActual.EstadoActual;

            ActualizarHUD();
            canvasMapa.Invalidate();

            // La invasión espera a que se cierre la ventana abierta (combate, trivia, tienda...).
            bool hayModal = Application.OpenForms.Cast<Form>().Any(f => f != this && f.Modal);
            if (irisActual.EstadoActual == EstadoIris.InvasionCritica && !mostrandoDialogoIris && !hayModal)
            {
                VerificarTurnoIris();
            }
        }

        private void VerificarTurnoIris()
        {
            if (irisActual == null || partida == null || mostrandoDialogoIris) return;

            irisActual.EscanearVulnerabilidad(realidadAsignada, out _);
            if (irisActual.EstadoActual != EstadoIris.InvasionCritica) return;

            mostrandoDialogoIris = true;
            timerIris.Stop();

            DialogResult res = NexusDialog.Mostrar(
                $"----------------------------------------\n" +
                $"       ALERTA DE INTERFERENCIA\n" +
                $"----------------------------------------\n" +
                $"La estabilidad ha colapsado ({realidadAsignada.Estabilidad}%).\n\n" +
                $"{irisActual.NombreFragmento}: \"TE HE ENCONTRADO, EXPLORADOR. ESTA REALIDAD ME PERTENECE AHORA.\"\n\n" +
                $"NEXUS: ¿Transferir toda tu energía ({cadete.Energia}) para forzar un reinicio y repeler a {irisActual.NombreFragmento}?",
                "SISTEMA COMPROMETIDO // INVASIÓN DE I.R.I.S.",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Error,
                NexusSound.IrisAlert);

            if (res == DialogResult.Yes)
            {
                cadete.Energia = 0;
                realidadAsignada.Estabilidad += 15;
                irisActual.Repeler();
                FinalizarExpedicion(ResultadoIncursion.Colapso);
                AgregarLog($"[NEXUS]: Purga de emergencia exitosa. {irisActual.NombreFragmento} repelido (+15% Estabilidad, Energía en 0).", Color.SpringGreen);
                ActualizarHUD();
                canvasMapa.Invalidate();
                GuardarJuego();
                mostrandoDialogoIris = false;
                timerIris.Start();
            }
            else
            {
                NexusDialog.Mostrar($"{irisActual.NombreFragmento}: \"ENTONCES DESAPARECE EN LA NADA.\"\n\n[SISTEMA NEXUS]: Conexión cortada remotamente.",
                    "SIMULACIÓN ABORTADA", MessageBoxButtons.OK, MessageBoxIcon.Stop, NexusSound.Defeat);
                mostrandoDialogoIris = false;
                FinalizarExpedicion(ResultadoIncursion.Colapso);
                DesconectarYVolverAPerfiles();
            }
        }

        // =====================================================================
        // 11. ACTUALIZACIÓN DE HUD, BOTONES CONTEXTUALES Y LOG
        // =====================================================================
        private void ConfigurarEstadoBoton(Button btn, bool habilitado, Color colorActivo)
        {
            if (btn is NexusButton tactico) tactico.ColorBase = colorActivo;
            btn.Enabled = habilitado;
        }

        private void ActualizarHUD()
        {
            if (partida == null) return;

            lblExploradorInfo.Text = $"EXPLORADOR: {cadete.Nombre} | NIVEL: {cadete.Nivel} (EXP: {cadete.Experiencia}/100)";
            lblRealidadInfo.Text = $"REALIDAD: {realidadAsignada.Nombre}";

            pbVida.Maximum = cadete.VidaMax;
            pbVida.Value = Math.Max(0, Math.Min(cadete.VidaMax, cadete.Vida));
            lblVidaVal.Text = $"{cadete.Vida}/{cadete.VidaMax}";

            pbEnergia.Maximum = cadete.EnergiaMax;
            pbEnergia.Value = Math.Max(0, Math.Min(cadete.EnergiaMax, cadete.Energia));
            lblEnergiaVal.Text = $"{cadete.Energia}/{cadete.EnergiaMax}";

            pbEstabilidad.Maximum = 100;
            pbEstabilidad.Value = Math.Max(0, Math.Min(100, realidadAsignada.Estabilidad));
            lblEstabilidadVal.Text = $"{realidadAsignada.Estabilidad}%";

            if (enExpedicion)
            {
                Expedicion e = partida.Expedicion;
                string estadoObj = e.ObjetivoCompletado ? "COMPLETADO (+75 EXP)" : $"{e.Progreso}/{e.Meta}";
                lblObjetivoInfo.Text = $"OBJETIVO: {nombresObj[(int)e.Objetivo]} [{estadoObj}]";
                lblObjetivoInfo.ForeColor = e.ObjetivoCompletado ? Color.SpringGreen : Color.Gold;
            }
            else
            {
                lblObjetivoInfo.Text = "ESTADO: EN CAMPAMENTO (Mapa congelado - Gestión habilitada)";
                lblObjetivoInfo.ForeColor = Color.Cyan;
            }

            lblRecursosVal.Text = $"FRAGMENTOS: {cadete.BolsaFragmentos} | RESTOS: {cadete.Restos} | PROFICIENCIA: {cadete.PuntosProficiencia} | MOCHILA: {cadete.Inventario.Count}/{cadete.CapacidadInventario}";

            if (irisActual != null)
            {
                lblIrisEstado.Text = $"I.R.I.S.: {irisActual.EstadoActual.ToString().ToUpper()} ({irisActual.NivelAmenaza}%)";
                lblIrisEstado.ForeColor = irisActual.EstadoActual == EstadoIris.Dormida ? Color.Cyan :
                                          (irisActual.EstadoActual == EstadoIris.Acechando ? Color.Gold : Color.Red);
            }

            char tileActual = realidadAsignada.MapaLocal[py, px];
            bool sobreCampamentoOBase = enExpedicion && (tileActual == '☗' || tileActual == '☖');

            ConfigurarEstadoBoton(btnExtraerSector, sobreCampamentoOBase, Color.FromArgb(0, 185, 85));

            bool enCampamento = !enExpedicion;
            ConfigurarEstadoBoton(btnNuevaIncursion, enCampamento, Color.FromArgb(0, 120, 160));
            ConfigurarEstadoBoton(btnInventario, enCampamento, Color.FromArgb(60, 70, 110));
            ConfigurarEstadoBoton(btnRecargarEnergia, enCampamento, Color.FromArgb(30, 130, 80));
            ConfigurarEstadoBoton(btnTienda, enCampamento, Color.FromArgb(120, 50, 140));
            ConfigurarEstadoBoton(btnManualEstado, enCampamento, Color.FromArgb(55, 65, 85));
            ConfigurarEstadoBoton(btnAtlas, enCampamento, Color.FromArgb(45, 95, 125));
            ConfigurarEstadoBoton(btnExtraerRealidad, enCampamento,
                realidadAsignada.Estabilidad >= 100 ? Color.FromArgb(210, 155, 0) : Color.FromArgb(110, 85, 20));
            ConfigurarEstadoBoton(btnDesconectar, enCampamento, Color.FromArgb(150, 40, 45));

            // Resaltado de las acciones clave cuando están disponibles
            btnExtraerSector.Destacado = sobreCampamentoOBase;
            btnExtraerRealidad.Destacado = enCampamento && realidadAsignada.Estabilidad >= 100;

            if (enExpedicion != modoExploracionAnterior)
            {
                modoExploracionAnterior = enExpedicion;
                Sonar(enExpedicion ? NexusSound.ExplorationMode : NexusSound.CampMode);
            }
        }

        private void AgregarLog(string mensaje, Color color)
        {
            rtbLog.SelectionStart = rtbLog.TextLength;
            rtbLog.SelectionLength = 0;
            rtbLog.SelectionColor = color;
            rtbLog.AppendText($"[{DateTime.Now:HH:mm:ss}] > {mensaje}\n");
            rtbLog.ScrollToCaret();
        }
    }
}
