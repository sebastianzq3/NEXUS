using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;
using Nexus.UI.Audio;
using Nexus.UI.Controls;
using Nexus.UI.Rendering;

namespace Nexus.UI
{
    public partial class Form1 : Form
    {
        // --- ESTADO GLOBAL DE LA SESIÓN ---
        private readonly string directorioSaves = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NEXUS",
            "Saves");

        private List<(string Ruta, DatosPartida Datos)> perfilesCargados = new List<(string, DatosPartida)>();

        // Alternativa de Persistencia: JSON Local o SQL Server Relacional
        public enum ModoPersistencia
        {
            JsonLocal,
            SqlServer
        }

        private ModoPersistencia modoActualPersistencia = ModoPersistencia.JsonLocal;
        private string cadenaConexionSql = NexusSqlService.ObtenerCadenaConexion();

        private Usuario cadete = null;
        private Realidad realidadAsignada = null;
        private string rutaGuardadoActual = "";

        private Queue<EntidadIris> enjambreIris = new Queue<EntidadIris>();
        private EntidadIris irisActual = null;
        private bool parpadeoAlerta = false;
        private bool mostrandoDialogoIris = false;

        // --- ESTADO DE LA EXPEDICIÓN ACTUAL (MAPA 40x20) ---
        private bool enExpedicion = false;
        private int px = 0;
        private int py = 0;
        private int contadorPasos = 0;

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
        private readonly GeometricRenderer renderizador = new GeometricRenderer();
        private float anguloJugador = 0f;   // Orientación visual del cadete (0 = arriba)
        private float anguloObjetivo = 0f;
        private bool modoExploracionAnterior = false; // Detecta cambios Campamento <-> Exploración
        private EstadoIris estadoIrisAnterior = EstadoIris.Dormida;

        // --- MÓDULO DIDÁCTICO C# ---
        private readonly CSharpQuestionBank bancoPreguntas = new CSharpQuestionBank();

        // Objetivo secundario de expedición
        private readonly string[] nombresObj = { "Exterminador (Mata Enemigos)", "Curioso (Visita Eventos)", "Chatarrero (Recoge Restos)" };
        private int tipoObj = 0;
        private int metaObj = 3;
        private int progresoObj = 0;
        private bool objCompletado = false;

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

            // Selector de audio en la pantalla de perfiles
            pnlPerfiles.Controls.Add(new AudioControl { Bounds = new Rectangle(1010, 12, 190, 30) });

            // Integrar logo y pie de créditos en pnlPerfiles sin duplicar controles
            if (pnlPerfiles != null && pnlPerfiles.Controls["picLogoNexus"] == null)
            {
                const int alturaBanner = 88;

                PictureBox picLogo = new PictureBox
                {
                    Name = "picLogoNexus",
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = pnlPerfiles.BackColor,
                    Size = new Size(340, alturaBanner - 8),
                    Location = new Point(Math.Max(10, (pnlPerfiles.ClientSize.Width - 340) / 2), 8),
                    Anchor = AnchorStyles.Top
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
                        using Font f = new Font("Consolas", 26f, FontStyle.Bold);
                        using Pen p = new Pen(Color.Cyan, 1.5f);
                        using StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        e.Graphics.DrawRectangle(p, 1, 1, picLogo.Width - 3, picLogo.Height - 3);
                        e.Graphics.DrawString("N E X U S", f, Brushes.Cyan, picLogo.ClientRectangle, sf);
                    };
                }

                pnlPerfiles.Controls.Add(picLogo);
                picLogo.BringToFront();

                Label lblPie = new Label
                {
                    Name = "lblCreditosPie",
                    Text = "Desarrollado por Sebastián Zubieta Quiroga — Ingeniería de Sistemas",
                    Dock = DockStyle.Bottom,
                    Height = 24,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.FromArgb(135, 165, 195),
                    BackColor = Color.FromArgb(10, 12, 18),
                    Font = new Font("Consolas", 8.5f, FontStyle.Regular)
                };
                pnlPerfiles.Controls.Add(lblPie);
                lblPie.BringToFront();
            }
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

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            timerAnimacion?.Stop();
            timerAnimacion?.Dispose();
            timerIris?.Stop();
            GuardarJuego();
            logoPerfilesImg?.Dispose();
            renderizador.Dispose();
        }

        private NexusButton CrearBotonInteractivo(string texto, Rectangle bounds, Color colorFondo)
        {
            NexusButton btn = CrearBotonEstilizado(texto, bounds, colorFondo);
            btn.Enfocable = true; // En las ventanas modales se conserva el foco de teclado.
            return btn;
        }

        private DialogResult MostrarModal(Form modal, NexusSound apertura = NexusSound.ModalOpen, int retardoMs = 0)
        {
            NexusAudioService.Actual.Reproducir(apertura, retardoMs);
            DialogResult resultado = modal.ShowDialog(this);
            NexusAudioService.Actual.Reproducir(NexusSound.ModalClose);
            return resultado;
        }

        private static void Sonar(NexusSound sonido, int retardoMs = 0)
            => NexusAudioService.Actual.Reproducir(sonido, retardoMs);

        // =====================================================================
        // 1. GESTIÓN DE PERFILES Y GUARDADO MULTI-SLOT (JSON EN %LocalAppData%)
        // =====================================================================
        private void InicializarSistemaPerfiles()
        {
            if (!Directory.Exists(directorioSaves))
                Directory.CreateDirectory(directorioSaves);

            MigrarSavesLocalesSiExisten();

            dgvPerfiles.Columns.Clear();
            dgvPerfiles.Columns.Add("ColNombre", "DESIGNACIÓN (CADETE)");
            dgvPerfiles.Columns.Add("ColEdad", "EDAD");
            dgvPerfiles.Columns.Add("ColNivel", "NIVEL");
            dgvPerfiles.Columns.Add("ColVida", "VIDA");
            dgvPerfiles.Columns.Add("ColEnergia", "ENERGÍA");
            dgvPerfiles.Columns.Add("ColRealidad", "SECTOR ACTUAL");
            dgvPerfiles.Columns.Add("ColEstabilidad", "ESTABILIDAD");

            // Reparto de anchos para que cabeceras y sectores se lean completos
            int[] pesos = { 190, 80, 120, 85, 90, 210, 125 };
            for (int i = 0; i < pesos.Length; i++)
                dgvPerfiles.Columns[i].FillWeight = pesos[i];

            RefrescarTablaPerfiles();
        }

        private void MigrarSavesLocalesSiExisten()
        {
            string[] posiblesOrigenes =
            {
                Path.Combine(AppContext.BaseDirectory, "Saves"),
                Path.Combine(Directory.GetCurrentDirectory(), "Saves")
            };

            foreach (string origen in posiblesOrigenes)
            {
                try
                {
                    if (!Directory.Exists(origen)) continue;
                    if (string.Equals(Path.GetFullPath(origen), Path.GetFullPath(directorioSaves), StringComparison.OrdinalIgnoreCase))
                        continue;

                    foreach (string archivo in Directory.GetFiles(origen, "*.json"))
                    {
                        string destino = Path.Combine(directorioSaves, Path.GetFileName(archivo));
                        if (!File.Exists(destino))
                            File.Copy(archivo, destino);
                    }
                }
                catch { }
            }
        }

        private void CambiarModoPersistencia(ModoPersistencia nuevoModo)
        {
            if (nuevoModo == ModoPersistencia.SqlServer)
            {
                bool ok = NexusSqlService.ProbarConexion(cadenaConexionSql, out string msg);
                if (!ok)
                {
                    NexusDialog.Mostrar(
                        $"No se pudo establecer conexión con Microsoft SQL Server.\n\nDetalle técnico:\n{msg}\n\n" +
                        "Verifica que el servicio SQL Server esté activo o ejecuta el script 'database/run_scripts.ps1' para desplegar NexusDB.",
                        "CONEXIÓN SQL SERVER",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    rbPersistenciaJson.Checked = true;
                    return;
                }

                modoActualPersistencia = ModoPersistencia.SqlServer;
                lblEstadoSql.Text = "ESTADO: SQL Server Activo | Conectado a NexusDB (Persistencia Relacional ACID)";
                lblEstadoSql.ForeColor = Color.SpringGreen;

                // Cargar preguntas desde base de datos si están disponibles
                try
                {
                    var preguntasSql = NexusSqlService.CargarPreguntasDesdeSql(cadenaConexionSql);
                    if (preguntasSql.Count > 0)
                        bancoPreguntas.CargarPreguntasDesdeLista(preguntasSql);
                }
                catch { }
            }
            else
            {
                modoActualPersistencia = ModoPersistencia.JsonLocal;
                lblEstadoSql.Text = "ESTADO: Modo JSON Activo (%LocalAppData%\\NEXUS\\Saves)";
                lblEstadoSql.ForeColor = Color.Cyan;
            }

            RefrescarTablaPerfiles();
        }

        private void BtnProbarSql_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                bool ok = NexusSqlService.ProbarConexion(cadenaConexionSql, out string msg);
                if (ok)
                {
                    NexusDialog.Mostrar(
                        $"Conexión exitosa a Microsoft SQL Server.\n\nCadena: {cadenaConexionSql}\nRespuesta: {msg}",
                        "VERIFICACIÓN DE CONEXIÓN SQL",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
                else
                {
                    NexusDialog.Mostrar(
                        $"No se pudo conectar a SQL Server.\n\nDetalle:\n{msg}\n\nCadena actual: {cadenaConexionSql}",
                        "ERROR DE CONEXIÓN SQL",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnConfigSql_Click(object sender, EventArgs e)
        {
            using Form frmConfig = new Form
            {
                Text = "CONFIGURACIÓN DE CONEXIÓN SQL SERVER",
                Size = new Size(620, 240),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.FromArgb(20, 24, 32),
                ForeColor = Color.White
            };

            Label lbl = new Label
            {
                Text = "Cadena de conexión ADO.NET para Microsoft SQL Server:",
                Bounds = new Rectangle(20, 15, 560, 25),
                ForeColor = Color.Cyan,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold)
            };

            TextBox txtCadena = new TextBox
            {
                Text = cadenaConexionSql,
                Bounds = new Rectangle(20, 45, 560, 28),
                BackColor = Color.FromArgb(30, 36, 48),
                ForeColor = Color.SpringGreen,
                Font = new Font("Consolas", 9.5F)
            };

            NexusButton btnDefecto = CrearBotonInteractivo("RESTAURAR DEFECTO", new Rectangle(20, 95, 170, 35), Color.FromArgb(50, 60, 75));
            btnDefecto.Click += (s, ev) => txtCadena.Text = NexusSqlService.CadenaPorDefecto;

            NexusButton btnGuardar = CrearBotonInteractivo("GUARDAR Y APLICAR", new Rectangle(390, 95, 190, 35), Color.FromArgb(0, 160, 110));
            btnGuardar.Click += (s, ev) =>
            {
                if (string.IsNullOrWhiteSpace(txtCadena.Text))
                {
                    NexusDialog.Mostrar("La cadena de conexión no puede estar vacía.", "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                cadenaConexionSql = txtCadena.Text.Trim();
                NexusSqlService.GuardarCadenaConexion(cadenaConexionSql);
                lblDetalleMotor.Text = $"Conexión objetivo: {cadenaConexionSql}";
                frmConfig.DialogResult = DialogResult.OK;
                frmConfig.Close();
            };

            frmConfig.Controls.AddRange(new Control[] { lbl, txtCadena, btnDefecto, btnGuardar });
            if (MostrarModal(frmConfig) == DialogResult.OK)
            {
                if (modoActualPersistencia == ModoPersistencia.SqlServer)
                    RefrescarTablaPerfiles();
            }
        }

        private void BtnMigrarJsonASql_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                bool ok = NexusSqlService.ProbarConexion(cadenaConexionSql, out string msg);
                if (!ok)
                {
                    NexusDialog.Mostrar($"No se puede migrar: SQL Server no está disponible.\nDetalle: {msg}", "ERROR SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string[] archivos = Directory.GetFiles(directorioSaves, "*.json");
                if (archivos.Length == 0)
                {
                    NexusDialog.Mostrar("No se encontraron archivos JSON de guardado en el almacenamiento local.", "MIGRACIÓN", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int migrados = 0;
                int errores = 0;
                foreach (string arch in archivos)
                {
                    try
                    {
                        string json = File.ReadAllText(arch);
                        DatosPartida dp = JsonSerializer.Deserialize<DatosPartida>(json);
                        if (dp != null && dp.Jugador != null && dp.RealidadActual != null)
                        {
                            dp.RealidadActual.InicializarMapaSiNoExiste();
                            NexusSqlService.GuardarPartidaCompleta(cadenaConexionSql, dp.Jugador, dp.RealidadActual);
                            migrados++;
                        }
                    }
                    catch
                    {
                        errores++;
                    }
                }

                NexusDialog.Mostrar(
                    $"Migración completada exitosamente.\n\nPartidas importadas a SQL Server: {migrados}\nArchivos con errores u omitidos: {errores}\n\nPuedes alternar al 'Modo SQL Server' para continuar jugando con la BD relacional.",
                    "SINCRONIZACIÓN MULTIVERSAL",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                if (modoActualPersistencia == ModoPersistencia.SqlServer)
                    RefrescarTablaPerfiles();
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void RefrescarTablaPerfiles()
        {
            dgvPerfiles.Rows.Clear();
            perfilesCargados.Clear();

            if (modoActualPersistencia == ModoPersistencia.SqlServer)
            {
                try
                {
                    var perfilesSql = NexusSqlService.ListarPerfiles(cadenaConexionSql);
                    foreach (var (nombre, dp) in perfilesSql)
                    {
                        dp.RealidadActual.InicializarMapaSiNoExiste();
                        perfilesCargados.Add(($"[SQL]:{nombre}", dp));
                        dgvPerfiles.Rows.Add(
                            dp.Jugador.Nombre + " [SQL]",
                            $"{dp.Jugador.Edad} años",
                            $"Nv. {dp.Jugador.Nivel} ({dp.Jugador.Experiencia}/100)",
                            $"{dp.Jugador.Vida}/{dp.Jugador.VidaMax}",
                            $"{dp.Jugador.Energia}/{dp.Jugador.EnergiaMax}",
                            dp.RealidadActual.Nombre,
                            $"{dp.RealidadActual.Estabilidad}%"
                        );
                    }
                }
                catch (Exception ex)
                {
                    dgvPerfiles.Rows.Add($"[ERROR SQL: {ex.Message}]", "-", "-", "-", "-", "-", "-");
                }
            }
            else
            {
                string[] archivos = Directory.GetFiles(directorioSaves, "*.json");
                foreach (string archivo in archivos)
                {
                    try
                    {
                        DatosPartida dp = JsonSerializer.Deserialize<DatosPartida>(File.ReadAllText(archivo));
                        if (dp != null && dp.Jugador != null && dp.RealidadActual != null)
                        {
                            dp.RealidadActual.InicializarMapaSiNoExiste();
                            perfilesCargados.Add((archivo, dp));
                            dgvPerfiles.Rows.Add(
                                dp.Jugador.Nombre,
                                $"{dp.Jugador.Edad} años",
                                $"Nv. {dp.Jugador.Nivel} ({dp.Jugador.Experiencia}/100)",
                                $"{dp.Jugador.Vida}/{dp.Jugador.VidaMax}",
                                $"{dp.Jugador.Energia}/{dp.Jugador.EnergiaMax}",
                                dp.RealidadActual.Nombre,
                                $"{dp.RealidadActual.Estabilidad}%"
                            );
                        }
                    }
                    catch
                    {
                        perfilesCargados.Add((archivo, null));
                        dgvPerfiles.Rows.Add($"[CORRUPTO: {Path.GetFileName(archivo)}]", "-", "-", "-", "-", "-", "-");
                    }
                }
            }
        }

        private void BtnCargarPerfil_Click(object sender, EventArgs e)
        {
            if (dgvPerfiles.SelectedRows.Count == 0)
            {
                NexusDialog.Mostrar("Selecciona un perfil en la tabla para cargarlo.", "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int idx = dgvPerfiles.SelectedRows[0].Index;
            var seleccionado = perfilesCargados[idx];
            if (seleccionado.Datos == null)
            {
                NexusDialog.Mostrar("El registro seleccionado está dañado y no puede sincronizarse.", "ERROR DE DATOS", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (modoActualPersistencia == ModoPersistencia.SqlServer || (seleccionado.Ruta != null && seleccionado.Ruta.StartsWith("[SQL]:")))
            {
                try
                {
                    string nombreLimpio = seleccionado.Datos.Jugador.Nombre;
                    DatosPartida dpCompleta = NexusSqlService.CargarPartidaCompleta(cadenaConexionSql, nombreLimpio);
                    if (dpCompleta != null)
                    {
                        cadete = dpCompleta.Jugador;
                        realidadAsignada = dpCompleta.RealidadActual;
                    }
                    else
                    {
                        cadete = seleccionado.Datos.Jugador;
                        realidadAsignada = seleccionado.Datos.RealidadActual;
                    }
                }
                catch (Exception ex)
                {
                    NexusDialog.Mostrar($"Error al recuperar estado desde SQL Server: {ex.Message}", "ERROR SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            else
            {
                cadete = seleccionado.Datos.Jugador;
                realidadAsignada = seleccionado.Datos.RealidadActual;
            }

            realidadAsignada.InicializarMapaSiNoExiste();
            if (!Realidad.ListaRealidades.Contains(realidadAsignada))
                Realidad.ListaRealidades.Add(realidadAsignada);

            rutaGuardadoActual = seleccionado.Ruta;
            string motorOrigen = (rutaGuardadoActual != null && rutaGuardadoActual.StartsWith("[SQL]:")) ? "SQL Server" : "JSON Local";
            EntrarAlSimulador($"[SISTEMA]: Perfil de {cadete.Nombre} recuperado exitosamente vía {motorOrigen}. Modo Campamento activo.");
        }

        private void BtnCrearPerfil_Click(object sender, EventArgs e)
        {
            string nombre = txtNuevoNombre.Text.Trim();
            if (string.IsNullOrWhiteSpace(nombre))
            {
                NexusDialog.Mostrar("Ingrese una designación (Nombre) válida para el explorador.", "VERIFICACIÓN BIOMÉTRICA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int edad = (int)numNuevaEdad.Value;
            cadete = new Usuario(nombre, edad);
            realidadAsignada = new Realidad();

            if (modoActualPersistencia == ModoPersistencia.SqlServer)
            {
                rutaGuardadoActual = $"[SQL]:{nombre}";
                try
                {
                    NexusSqlService.GuardarPartidaCompleta(cadenaConexionSql, cadete, realidadAsignada);
                }
                catch (Exception ex)
                {
                    NexusDialog.Mostrar($"Error al registrar perfil en SQL Server: {ex.Message}", "ERROR SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            else
            {
                string nombreSeguro = string.Join("_", nombre.Split(Path.GetInvalidFileNameChars()));
                rutaGuardadoActual = Path.Combine(directorioSaves, $"{nombreSeguro}.json");
                GuardarJuego();
            }

            txtNuevoNombre.Clear();
            EntrarAlSimulador($"[ACCESO CONCEDIDO]: Bienvenido, Explorador {cadete.Nombre} ({cadete.Edad} años). Anclaje establecido en {realidadAsignada.Nombre} (Persistencia: {modoActualPersistencia}).");
            Sonar(NexusSound.Save, 150);
        }

        private void BtnPurgarPerfil_Click(object sender, EventArgs e)
        {
            if (dgvPerfiles.SelectedRows.Count == 0) return;

            int idx = dgvPerfiles.SelectedRows[0].Index;
            string ruta = perfilesCargados[idx].Ruta;
            string nombrePerfil = perfilesCargados[idx].Datos?.Jugador?.Nombre ?? Path.GetFileNameWithoutExtension(ruta);

            if (NexusDialog.Mostrar($"¿Confirmas la purga definitiva del registro de '{nombrePerfil}' del multiverso?",
                "PURGA DE DATOS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                if (modoActualPersistencia == ModoPersistencia.SqlServer || (ruta != null && ruta.StartsWith("[SQL]:")))
                {
                    try
                    {
                        NexusSqlService.EliminarPerfil(cadenaConexionSql, nombrePerfil);
                    }
                    catch (Exception ex)
                    {
                        NexusDialog.Mostrar($"Error al purgar registro de SQL Server: {ex.Message}", "ERROR SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                else
                {
                    if (File.Exists(ruta))
                        File.Delete(ruta);
                }

                RefrescarTablaPerfiles();
            }
        }

        private void GuardarConSonido(int retardoMs = 0)
        {
            if (GuardarJuego()) Sonar(NexusSound.Save, retardoMs);
        }

        private bool GuardarJuego()
        {
            if (cadete == null || realidadAsignada == null) return false;

            if (modoActualPersistencia == ModoPersistencia.SqlServer || (rutaGuardadoActual != null && rutaGuardadoActual.StartsWith("[SQL]:")))
            {
                try
                {
                    NexusSqlService.GuardarPartidaCompleta(cadenaConexionSql, cadete, realidadAsignada);
                    return true;
                }
                catch (Exception ex)
                {
                    AgregarLog($"[ADVERTENCIA SQL]: Error al sincronizar memoria persistente: {ex.Message}", Color.Coral);
                    return false;
                }
            }
            else
            {
                if (string.IsNullOrEmpty(rutaGuardadoActual)) return false;
                if (!Directory.Exists(directorioSaves))
                    Directory.CreateDirectory(directorioSaves);

                DatosPartida datos = new DatosPartida { Jugador = cadete, RealidadActual = realidadAsignada };
                var opciones = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(rutaGuardadoActual, JsonSerializer.Serialize(datos, opciones));
                return true;
            }
        }

        private void EntrarAlSimulador(string mensajeInicial)
        {
            enjambreIris.Clear();
            enjambreIris.Enqueue(new EntidadIris("Cazador-Alfa"));
            enjambreIris.Enqueue(new EntidadIris("Purificador-Omega"));
            irisActual = enjambreIris.Peek();

            pnlPerfiles.Visible = false;
            pnlJuego.Visible = true;
            rtbLog.Clear();
            AgregarLog(mensajeInicial, Color.SpringGreen);

            realidadAsignada.InicializarMapaSiNoExiste();
            px = realidadAsignada.CadeteStartX;
            py = realidadAsignada.CadeteStartY;
            visualPx = px;
            visualPy = py;
            particulas.Clear();
            textosFlotantes.Clear();
            enExpedicion = false;
            anguloJugador = anguloObjetivo = 0f;
            modoExploracionAnterior = false;
            // Cargar un perfil con I.R.I.S. ya despierta no dispara la alerta.
            estadoIrisAnterior = realidadAsignada.Estabilidad > 50 ? EstadoIris.Dormida : EstadoIris.Acechando;

            ActualizarHUD();
            canvasMapa.Invalidate();
            timerIris.Start();
            timerAnimacion.Start();
            this.Focus();
        }

        private void DesconectarYVolverAPerfiles()
        {
            if (enExpedicion) return;
            GuardarConSonido();
            timerIris.Stop();
            timerAnimacion.Stop();
            enExpedicion = false;
            pnlJuego.Visible = false;
            pnlPerfiles.Visible = true;
            RefrescarTablaPerfiles();
        }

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
            px = realidadAsignada.CadeteStartX;
            py = realidadAsignada.CadeteStartY;
            visualPx = px;
            visualPy = py;
            contadorPasos = 0;
            anguloJugador = anguloObjetivo = 0f;

            Random rnd = new Random();
            tipoObj = rnd.Next(3);
            metaObj = tipoObj == 1 ? 2 : 3;
            progresoObj = 0;
            objCompletado = false;
            enExpedicion = true;

            GenerarEfectoCelda(px, py, Color.Cyan, "DESPLIEGUE", 16);
            AgregarLog($"Desplegado en '{realidadAsignada.Nombre}'. Objetivo extra: {nombresObj[tipoObj]}.", Color.Cyan);
            ActualizarHUD();
            canvasMapa.Invalidate();
            this.Focus();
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

            char destino = realidadAsignada.MapaLocal[ny, nx];

            if (destino == '?')
            {
                char[] opcionesRnd = { '♡', '▤', 'Ж', 'Φ', '಄', '☖' };
                destino = opcionesRnd[new Random().Next(opcionesRnd.Length)];
                realidadAsignada.MapaLocal[ny, nx] = destino;
                GenerarEfectoCelda(nx, ny, Color.Gold, NombreElemento(destino).ToUpper(), 14);
                Sonar(NexusSound.Event);
                AgregarLog($"¡El evento sorpresa resultó ser: {NombreElemento(destino)}!", Color.Gold);
                if (tipoObj == 1 && !objCompletado) progresoObj++;
            }

            anguloObjetivo = nx > px ? 90f : nx < px ? 270f : ny > py ? 180f : 0f;

            if (GeometricRenderer.EsMuro(destino))
            {
                Sonar(NexusSound.Error);
                AgregarLog("El vacío cuántico es denso. No puedes avanzar por ahí.", Color.LightCoral);
                return;
            }

            px = nx;
            py = ny;
            contadorPasos++;
            Sonar(NexusSound.Step);

            if (contadorPasos >= 3)
            {
                cadete.Energia--;
                contadorPasos = 0;

                if (cadete.Energia <= 0 && destino != 'Φ')
                {
                    enExpedicion = false;
                    ActualizarHUD();
                    canvasMapa.Invalidate();
                    AgregarLog("¡ENERGÍA AGOTADA! Soporte vital colapsado. De vuelta en el campamento.", Color.Red);
                    NexusDialog.Mostrar("¡ENERGÍA AGOTADA!\nEl soporte vital colapsó en medio de la exploración.\nSistemas de extracción de emergencia activados: has sido devuelto al campamento.",
                        "SISTEMA DAÑADO", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    GuardarJuego();
                    return;
                }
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
                int cura = new Random().Next(20, 36);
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
                if (tipoObj == 2 && !objCompletado) progresoObj++;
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
                AbrirModalCombate(nx, ny);
            }

            if (progresoObj >= metaObj && !objCompletado)
            {
                objCompletado = true;
                cadete.Experiencia += 75;
                GenerarEfectoCelda(px, py, Color.Gold, "+75 EXP", 18);
                Sonar(NexusSound.PickupFragment, 150);
                AgregarLog("¡OBJETIVO EXTRA DE EXPEDICIÓN COMPLETADO! (+75 EXP).", Color.SpringGreen);
            }

            if (enExpedicion && cadete.Energia <= 0)
            {
                enExpedicion = false;
                AgregarLog("Sin energía restante tras el protocolo. De vuelta al campamento.", Color.Red);
            }

            VerificarTurnoIris();
            ActualizarHUD();
            canvasMapa.Invalidate();
            GuardarJuego();
        }

        private void IntentarVolverAlCampamento()
        {
            if (!enExpedicion) return;

            char tileActual = realidadAsignada.MapaLocal[py, px];
            if (tileActual == '☗')
            {
                enExpedicion = false;
                AgregarLog("Has vuelto al Campamento Base. Mapa congelado y sistemas de gestión habilitados.", Color.SpringGreen);
                ActualizarHUD();
                canvasMapa.Invalidate();
                GuardarConSonido(450);
            }
            else if (tileActual == '☖')
            {
                realidadAsignada.MapaLocal[py, px] = '·';
                enExpedicion = false;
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

            if (realidadAsignada == null || realidadAsignada.MapaLocal == null) return;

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
            Font fontFlotante = NexusTheme.Fuente(9F, FontStyle.Bold);
            foreach (TextoFlotante tf in textosFlotantes)
            {
                int a = Math.Max(0, Math.Min(255, (int)(255 * (tf.Vida / tf.VidaMax))));
                RectangleF rTxt = new RectangleF(tf.X - 80, tf.Y - 10, 160, 20);
                g.DrawString(tf.Texto, fontFlotante, renderizador.Pincel(Color.FromArgb(a, 0, 0, 0)), new RectangleF(rTxt.X + 1, rTxt.Y + 1, rTxt.Width, rTxt.Height), sf);
                g.DrawString(tf.Texto, fontFlotante, renderizador.Pincel(Color.FromArgb(a, tf.Color)), rTxt, sf);
            }

            // Scanline táctico sutil
            g.FillRectangle(renderizador.Pincel(Color.FromArgb(18, 0, 255, 255)), 0, scanlineY, canvasMapa.ClientSize.Width, 6f);

            // Velo en modo Campamento
            if (!enExpedicion)
            {
                g.FillRectangle(renderizador.Pincel(Color.FromArgb(115, 8, 12, 20)), 0, 0, canvasMapa.ClientSize.Width, canvasMapa.ClientSize.Height);

                int bw = Math.Min(560, canvasMapa.ClientSize.Width - 40);
                Rectangle bannerRect = new Rectangle((canvasMapa.ClientSize.Width - bw) / 2, canvasMapa.ClientSize.Height / 2 - 32, bw, 64);
                using GraphicsPath banner = NexusTheme.Biselado(bannerRect, 12);
                g.FillPath(renderizador.Pincel(Color.FromArgb(230, 16, 24, 38)), banner);
                g.DrawPath(renderizador.Lapiz(Color.FromArgb(140 + (int)(pulso * 115), 0, 229, 255), 2F), banner);

                g.DrawString("EN CAMPAMENTO // MAPA CONGELADO\nPulsa 'Explorar realidad' en el Panel Táctico para desplegarte",
                    NexusTheme.Fuente(11F, FontStyle.Bold), renderizador.Pincel(Color.Cyan), bannerRect, sf);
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
        private void AbrirModalCombate(int enemX, int enemY)
        {
            Enemigo enemigo = new Enemigo();
            bool bloqueoActivo = false;
            Color fondoNormal = Color.FromArgb(18, 14, 22);

            using Form frmCombate = new Form
            {
                Text = $"ALERTA DE COMBATE // {enemigo.Nombre.ToUpper()}",
                Size = new Size(560, 440),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ControlBox = false,
                BackColor = fondoNormal,
                ForeColor = Color.White,
                Font = new Font("Consolas", 10F)
            };

            Label lblEnemigo = new Label { Bounds = new Rectangle(25, 20, 500, 26), ForeColor = Color.FromArgb(255, 90, 90), Font = new Font("Consolas", 12F, FontStyle.Bold) };
            ProgressBar pbEnemigo = new ProgressBar { Bounds = new Rectangle(25, 50, 495, 22), Maximum = enemigo.VidaMax, Value = enemigo.Vida };

            Label lblCadete = new Label { Bounds = new Rectangle(25, 88, 500, 26), ForeColor = Color.SpringGreen, Font = new Font("Consolas", 11F, FontStyle.Bold) };
            ProgressBar pbCadete = new ProgressBar { Bounds = new Rectangle(25, 118, 495, 22), Maximum = cadete.VidaMax, Value = cadete.Vida };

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

            void EjecutarTurno(string cmd)
            {
                bool turnoEnemigo = true;
                string msj = "";
                bool golpePesado = false;

                if (cmd == "1")
                {
                    int dmg = cadete.DañoBase;
                    enemigo.Vida -= dmg;
                    Sonar(NexusSound.LightAttack);
                    msj = $"Ejecutas un ataque ligero causando {dmg} de daño.";
                }
                else if (cmd == "2")
                {
                    if (cadete.Energia >= 1)
                    {
                        cadete.Energia--;
                        int dmg = (int)(cadete.DañoBase * 2.5);
                        enemigo.Vida -= dmg;
                        golpePesado = true;
                        Sonar(NexusSound.HeavyAttack);
                        msj = $"¡Golpe pesado y contundente causando {dmg} de daño!";
                    }
                    else
                    {
                        Sonar(NexusSound.Error);
                        msj = "Sin energía para ataque pesado. Pierdes el turno.";
                    }
                }
                else if (cmd == "3")
                {
                    bloqueoActivo = true;
                    Sonar(NexusSound.Block);
                    msj = "Levantas tu guardia, preparándote para el impacto.";
                }
                else if (cmd == "4")
                {
                    if (cadete.Energia >= 1)
                    {
                        cadete.Energia--;
                        if (new Random().Next(0, 100) < enemigo.ProbabilidadEscape)
                        {
                            Sonar(NexusSound.Escape);
                            AgregarLog($"Lograste escapar del {enemigo.Nombre}.", Color.Gold);
                            frmCombate.Close();
                            return;
                        }
                        else
                        {
                            Sonar(NexusSound.Error);
                            msj = "Intentaste escapar, pero el enemigo te acorraló.";
                        }
                    }
                    else
                    {
                        Sonar(NexusSound.Error);
                        msj = "Sin energía suficiente para escapar.";
                    }
                }

                if (enemigo.Vida <= 0)
                {
                    cadete.BolsaFragmentos++;
                    realidadAsignada.MapaLocal[enemY, enemX] = '·';
                    if (tipoObj == 0 && !objCompletado) progresoObj++;
                    RefrescarBarrasCombate();
                    GenerarEfectoCelda(enemX, enemY, Color.SpringGreen, "+1 FRAG", 18);
                    AgregarLog($"¡{enemigo.Nombre} eliminado! Has ganado +1 Fragmento de Realidad.", Color.SpringGreen);
                    NexusDialog.Mostrar($"¡El {enemigo.Nombre} colapsa!\nHas ganado +1 Fragmento de Realidad.", "VICTORIA TÁCTICA", MessageBoxButtons.OK, MessageBoxIcon.Information, NexusSound.Victory);
                    frmCombate.Close();
                    return;
                }

                if (turnoEnemigo)
                {
                    int dmgRecibido = enemigo.DañoBase;
                    Sonar(NexusSound.Hit, 260);
                    if (bloqueoActivo)
                    {
                        dmgRecibido /= 2;
                        msj += $"\nEl enemigo ataca, pero tu bloqueo reduce el impacto a {dmgRecibido} de daño.";
                        DispararFx(Color.FromArgb(20, 65, 90), false);
                    }
                    else
                    {
                        msj += $"\nEl enemigo te golpea causando {dmgRecibido} de daño.";
                        DispararFx(golpePesado ? Color.FromArgb(20, 95, 55) : Color.FromArgb(110, 22, 30), true);
                    }
                    cadete.Vida -= dmgRecibido;
                }
                else if (golpePesado)
                {
                    DispararFx(Color.FromArgb(20, 100, 60), true);
                }

                bloqueoActivo = false;
                rtbCombate.Text = msj;
                RefrescarBarrasCombate();

                if (cadete.Vida <= 0)
                {
                    NexusDialog.Mostrar("¡TUS SIGNOS VITALES HAN COLAPSADO!\nConexión neuronal terminada.", "GAME OVER", MessageBoxButtons.OK, MessageBoxIcon.Error, NexusSound.Defeat);
                    cadete.Vida = cadete.VidaMax;
                    cadete.Energia = cadete.EnergiaMax;
                    enExpedicion = false;
                    frmCombate.Close();
                    DesconectarYVolverAPerfiles();
                }
            }

            btnLigero.Click += (s, e) => EjecutarTurno("1");
            btnPesado.Click += (s, e) => EjecutarTurno("2");
            btnBloquear.Click += (s, e) => EjecutarTurno("3");
            btnEscapar.Click += (s, e) => EjecutarTurno("4");

            RefrescarBarrasCombate();
            frmCombate.Controls.AddRange(new Control[] { lblEnemigo, pbEnemigo, lblCadete, pbCadete, rtbCombate, btnLigero, btnPesado, btnBloquear, btnEscapar });
            MostrarModal(frmCombate);
        }

        // =====================================================================
        // 5. MODAL DE INVENTARIO, CRAFTEO Y SELLADO DE ANOMALÍAS
        // =====================================================================
        private void AbrirModalInventario(bool sobreAnomalia)
        {
            if (!sobreAnomalia && enExpedicion) return;

            using Form frmInv = new Form
            {
                Text = sobreAnomalia ? "INTERFAZ DE MANIPULACIÓN // SELLAR ANOMALÍA" : "SISTEMA DE GESTIÓN Y SÍNTESIS (INVENTARIO)",
                Size = new Size(760, 510),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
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

            frmInv.Controls.AddRange(new Control[]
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

            using Form frmTrivia = new Form
            {
                Text = "SOPORTE VITAL // FILTRO DE SEGURIDAD C#",
                Size = new Size(680, tieneCodigo ? 610 : 525),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ControlBox = false,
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

            ProgressBar pbTiempo = new ProgressBar
            {
                Bounds = new Rectangle(22, 42, 620, 12),
                Maximum = 25,
                Value = 25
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

                if (segundosRestantes <= 0)
                    ResolverTrivia(-1, true);
            };

            btnContinuar.Click += (s, e) => frmTrivia.Close();

            frmTrivia.FormClosed += (s, e) =>
            {
                timerTrivia.Stop();
                timerTrivia.Dispose();
            };

            frmTrivia.Controls.Add(lblMeta);
            frmTrivia.Controls.Add(lblTiempo);
            frmTrivia.Controls.Add(pbTiempo);
            frmTrivia.Controls.Add(lblEnunciado);
            if (rtbCodigo != null) frmTrivia.Controls.Add(rtbCodigo);
            frmTrivia.Controls.AddRange(botonesOpciones);
            frmTrivia.Controls.Add(rtbExplicacion);
            frmTrivia.Controls.Add(btnContinuar);

            timerTrivia.Start();
            MostrarModal(frmTrivia, NexusSound.TriviaStart, desdeCasillaMapa ? 300 : 0);

            VerificarTurnoIris();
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

            using Form frmTienda = new Form
            {
                Text = "TIENDA DE PROFICIENCIA NEXUS // MERCADO DE SOFTWARE",
                Size = new Size(620, 340),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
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
            frmTienda.Controls.AddRange(new Control[] { lblPts, btnUpInv, btnUpVida, btnUpEne });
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
                $"NEXUS v1.0 — Desarrollado por Sebastián Zubieta Quiroga";

            NexusDialog.Mostrar(texto, "ESTADO Y MANUAL DEL SIMULADOR 2.0", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Focus();
        }

        // =====================================================================
        // 9. MODAL DEL ATLAS DE REALIDADES (18x12 CUADRANTES)
        // =====================================================================
        private void AbrirModalAtlas()
        {
            if (enExpedicion) return;

            AtlasRealidades.GenerarAtlas();
            AtlasRealidades.ActualizarAtlas();

            using GeometricRenderer dibujoAtlas = new GeometricRenderer();

            using Form frmAtlas = new Form
            {
                Text = "ATLAS MULTIVERSAL DE REALIDADES [18 Filas x 12 Columnas]",
                Size = new Size(680, 620),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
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

            // Dominio de cada cuadrante del Atlas
            static Anomalia Dominio(int fila, int columna)
            {
                bool arriba = fila < AtlasRealidades.alto / 2;
                bool izquierda = columna < AtlasRealidades.ancho / 2;
                return arriba ? (izquierda ? Anomalia.Espacio : Anomalia.Tiempo)
                              : (izquierda ? Anomalia.Mente : Anomalia.Silencio);
            }

            static EstadoSector Estado(string simbolo)
                => simbolo == "[*]" ? EstadoSector.Extraido : simbolo == "[?]" ? EstadoSector.Inestable : EstadoSector.Vacio;

            canvasAtlas.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(NexusTheme.Fondo);

                const int offsetX = 58, offsetY = 28, cellW = 44, cellH = 24;
                Font f = NexusTheme.Fuente(9.5F, FontStyle.Bold);

                for (int c = 0; c < AtlasRealidades.ancho; c++)
                    TextRenderer.DrawText(g, $"{c:D2}", f, new Rectangle(offsetX + c * cellW, 4, cellW, 20), Color.Cyan);

                for (int r = 0; r < AtlasRealidades.alto; r++)
                {
                    TextRenderer.DrawText(g, $"{r:D2}", f, new Rectangle(14, offsetY + r * cellH, 34, cellH), Color.Cyan);
                    for (int c = 0; c < AtlasRealidades.ancho; c++)
                    {
                        dibujoAtlas.DibujarSector(g,
                            new RectangleF(offsetX + c * cellW, offsetY + r * cellH, cellW, cellH),
                            Estado(AtlasRealidades.ObtenerSimboloLimpio(r, c)),
                            NexusTheme.ColorAnomalia(Dominio(r, c)));
                    }
                }

                // Ejes que separan los cuatro cuadrantes
                Pen eje = dibujoAtlas.Lapiz(Color.FromArgb(150, NexusTheme.Cian), 2F);
                int medioX = offsetX + AtlasRealidades.ancho / 2 * cellW;
                int medioY = offsetY + AtlasRealidades.alto / 2 * cellH;
                g.DrawLine(eje, medioX, offsetY, medioX, offsetY + AtlasRealidades.alto * cellH);
                g.DrawLine(eje, offsetX, medioY, offsetX + AtlasRealidades.ancho * cellW, medioY);
            };

            BufferedCanvas leyendaAtlas = new BufferedCanvas { Bounds = new Rectangle(20, 488, 625, 26) };
            leyendaAtlas.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int x = 0;

                void Entrada(string nombre, EstadoSector estado, Color color, int ancho)
                {
                    dibujoAtlas.DibujarSector(g, new RectangleF(x, 3, 24, 20), estado, color);
                    TextRenderer.DrawText(g, nombre, NexusTheme.Fuente(8.5F, FontStyle.Bold),
                        new Rectangle(x + 27, 3, ancho - 27, 20), Color.LightGray, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    x += ancho;
                }

                foreach (Anomalia a in new[] { Anomalia.Tiempo, Anomalia.Espacio, Anomalia.Mente, Anomalia.Silencio })
                    Entrada(a.ToString(), EstadoSector.Vacio, NexusTheme.ColorAnomalia(a), 100);
                Entrada("Inestable", EstadoSector.Inestable, Color.Gray, 112);
                Entrada("Extraída", EstadoSector.Extraido, NexusTheme.Cian, 112);
            };

            NexusNumeric numFila = new NexusNumeric { Bounds = new Rectangle(125, 524, 96, 28), Minimum = 0, Maximum = AtlasRealidades.alto - 1, ForeColor = Color.Cyan };
            NexusNumeric numCol = new NexusNumeric { Bounds = new Rectangle(366, 524, 96, 28), Minimum = 0, Maximum = AtlasRealidades.ancho - 1, ForeColor = Color.Cyan };
            Label lF = new Label { Text = "Fila (0-17):", Bounds = new Rectangle(20, 524, 104, 28), TextAlign = ContentAlignment.MiddleLeft };
            Label lC = new Label { Text = "Columna (0-11):", Bounds = new Rectangle(237, 524, 128, 28), TextAlign = ContentAlignment.MiddleLeft };
            NexusButton btnEscanear = CrearBotonInteractivo("ESCANEAR SECTOR", new Rectangle(480, 520, 165, 36), Color.FromArgb(0, 130, 160));

            btnEscanear.Click += (s, e) =>
            {
                int f = numFila.Value;
                int c = numCol.Value;
                string estado = Estado(AtlasRealidades.ObtenerSimboloLimpio(f, c)) switch
                {
                    EstadoSector.Extraido => "Realidad extraída",
                    EstadoSector.Inestable => "Señal inestable",
                    _ => "Sin registro"
                };
                NexusDialog.Mostrar($"Coordenadas [{f:D2}, {c:D2}] analizadas.\nDominio Cuántico: {Dominio(f, c)}\nEstado de Celda: {estado}", "ESCÁNER DEL ATLAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            frmAtlas.Controls.AddRange(new Control[] { canvasAtlas, leyendaAtlas, lF, numFila, lC, numCol, btnEscanear });
            MostrarModal(frmAtlas);
            this.Focus();
        }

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

            string anterior = realidadAsignada.Nombre;
            realidadAsignada = new Realidad();
            px = realidadAsignada.CadeteStartX;
            py = realidadAsignada.CadeteStartY;
            visualPx = px;
            visualPy = py;
            enExpedicion = false;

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
            if (!pnlJuego.Visible || realidadAsignada == null || irisActual == null) return;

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

            if (irisActual.EstadoActual == EstadoIris.InvasionCritica && !mostrandoDialogoIris)
            {
                VerificarTurnoIris();
            }
        }

        private void VerificarTurnoIris()
        {
            if (irisActual == null || realidadAsignada == null || mostrandoDialogoIris) return;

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
                enExpedicion = false;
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
                enExpedicion = false;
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
            if (cadete == null || realidadAsignada == null) return;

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
                string estadoObj = objCompletado ? "COMPLETADO (+75 EXP)" : $"{progresoObj}/{metaObj}";
                lblObjetivoInfo.Text = $"OBJETIVO: {nombresObj[tipoObj]} [{estadoObj}]";
                lblObjetivoInfo.ForeColor = objCompletado ? Color.SpringGreen : Color.Gold;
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

    // =========================================================================
    // CLASES DE DOMINIO Y LÓGICA DE NEGOCIO (PRESERVADAS + ESTADÍSTICAS C#)
    // =========================================================================
    public enum Anomalia
    {
        Tiempo,
        Espacio,
        Mente,
        Silencio
    }

    public enum EstadoIris
    {
        Dormida,
        Acechando,
        InvasionCritica
    }

    public class Entidad
    {
        public int VidaMax { get; set; }
        private int _vida;
        public int Vida
        {
            get { return _vida; }
            set { _vida = value < 0 ? 0 : (value > VidaMax ? VidaMax : value); }
        }
        public int DañoBase { get; set; }
    }

    public class Usuario : Entidad
    {
        public string Nombre { get; set; }
        public int Edad { get; set; }
        public int EnergiaMax { get; set; }
        private int _energia;
        public int Energia
        {
            get { return _energia; }
            set { _energia = value >= EnergiaMax ? EnergiaMax : (value < 0 ? 0 : value); }
        }
        public int Nivel { get; set; }
        private int _experiencia;
        public int Experiencia
        {
            get { return _experiencia; }
            set
            {
                if (value >= 100)
                {
                    this.Nivel += (value / 100);
                    this.PuntosProficiencia += (value / 100);
                    _experiencia = (value % 100);
                }
                else { _experiencia = value; }
            }
        }
        public int CapacidadInventario { get; set; }
        public List<Objeto> Inventario { get; set; }
        public int BolsaFragmentos { get; set; }
        public int Restos { get; set; }
        public List<string> Observaciones { get; set; }

        public int PuntosProficiencia { get; set; }
        public int UpgradesInv { get; set; }
        public int UpgradesVida { get; set; }
        public int UpgradesEnergia { get; set; }

        // Estadísticas del módulo didáctico C# (compatibles con JSON antiguos)
        public int PreguntasCSharpRespondidas { get; set; } = 0;
        public int PreguntasCSharpAcertadas { get; set; } = 0;

        public Usuario()
        {
            Inventario = new List<Objeto>();
            Observaciones = new List<string>();
        }

        public Usuario(string nombre, int edad)
        {
            Nombre = nombre;
            Edad = edad;
            EnergiaMax = 10;
            Energia = EnergiaMax;
            Nivel = 1;
            Experiencia = 0;
            CapacidadInventario = 3;
            Inventario = new List<Objeto> { new Objeto() };
            VidaMax = 100;
            Vida = VidaMax;
            DañoBase = 10;
            BolsaFragmentos = 0;
            Restos = 0;
            Observaciones = new List<string>();
            PuntosProficiencia = 0;
            UpgradesInv = 0;
            UpgradesVida = 0;
            UpgradesEnergia = 0;
            PreguntasCSharpRespondidas = 0;
            PreguntasCSharpAcertadas = 0;
        }

        public bool RecogerObjeto(Objeto nuevoObjeto)
        {
            if (Inventario.Count < CapacidadInventario)
            {
                Inventario.Add(nuevoObjeto);
                return true;
            }
            return false;
        }

        public void DescartarObjeto(Objeto objetoRoto) => Inventario.Remove(objetoRoto);
        public void LimpiarObservaciones() => Observaciones.Clear();

        public int CalcularCosto(int nivelMejora)
        {
            int[] costos = { 1, 1, 2, 3, 5 };
            return nivelMejora < costos.Length ? costos[nivelMejora] : 5;
        }
    }

    public class Enemigo : Entidad
    {
        public string Nombre { get; private set; }
        public int ProbabilidadEscape { get; private set; }

        public Enemigo()
        {
            Random rnd = new Random();
            string[] nombres = { "Glitch-Arácnido", "Dron Corrupto", "Sombra Cuántica", "Espectro Viral" };
            Nombre = nombres[rnd.Next(nombres.Length)];
            VidaMax = rnd.Next(40, 61);
            Vida = VidaMax;
            DañoBase = rnd.Next(10, 16);
            ProbabilidadEscape = rnd.Next(30, 81);
        }
    }

    public class EntidadIris
    {
        public string NombreFragmento { get; private set; }
        public EstadoIris EstadoActual { get; private set; }
        public int NivelAmenaza { get; private set; }
        public int VecesRepelida { get; private set; }

        public EntidadIris(string designacion)
        {
            NombreFragmento = $"I.R.I.S. [{designacion}]";
            EstadoActual = EstadoIris.Dormida;
            NivelAmenaza = 0;
            VecesRepelida = 0;
        }

        public void EscanearVulnerabilidad(Realidad realidadActual, out string mensajeAlerta)
        {
            mensajeAlerta = "";
            if (realidadActual.Estabilidad > 50)
            {
                EstadoActual = EstadoIris.Dormida;
                NivelAmenaza = 0;
            }
            else if (realidadActual.Estabilidad > 20 && realidadActual.Estabilidad <= 50)
            {
                EstadoActual = EstadoIris.Acechando;
                NivelAmenaza = 50;
                if (new Random().Next(0, 100) < 12)
                {
                    mensajeAlerta = $"[ALERTA DE RED]: El fragmento {NombreFragmento} te está observando desde las sombras...";
                }
            }
            else
            {
                EstadoActual = EstadoIris.InvasionCritica;
                NivelAmenaza = 100;
            }
        }

        public void Repeler()
        {
            VecesRepelida++;
            EstadoActual = EstadoIris.Acechando;
            NivelAmenaza = 50;
        }
    }

    public class Realidad
    {
        public static List<Realidad> ListaRealidades { get; private set; } = new List<Realidad>();
        private static readonly string[] nombresMundos = { "Abismo", "Nether", "Limbo", "Horizonte", "Vacío", "Cosmos", "Nexo", "Núcleo", "Dominio", "Sector", "Sistema", "Anillo", "Bucle", "Ecosistema", "Refugio", "Santuario", "Origen", "Plano", "Vértice", "Edén", "Páramo", "Desierto", "Glaciar", "Purgatorio", "Inframundo", "Cúmulo", "Fragmento", "Vestigio", "Retazo", "Océano", "Continente", "Cráter", "Monolito", "Laberinto", "Portal", "Espejismo", "Eón", "Reino", "Imperio", "Paraíso", "Infierno", "Bastión", "Fuerte", "Castillo", "Palacio", "Templo", "Mausoleo", "Cementerio", "Bosque", "Pantano", "Archipiélago", "Satélite", "Asteroide", "Planeta", "Meteoro", "Cometa", "Sol", "Agujero", "Cénit", "Nadir", "Crepúsculo", "Ocaso", "Amanecer", "Multiverso", "Microcosmos", "Macrocosmos", "Holograma", "Simulador", "Servidor", "Nodo", "Puerto", "Enlace", "Espectro", "Fantasma", "Esqueleto", "Coliseo", "Engranaje", "Mecanismo", "Motor", "Reactor", "Generador", "Faro", "Centinela", "Guardián", "Vigilante", "Peregrino", "Exilio", "Destierro", "Umbral", "Precipicio", "Risco", "Cañón", "Valle", "Monte", "Pico", "Foso", "Pozo", "Letargo", "Cristal", "Prisma" };
        private static readonly string[] adjetivos = { "Olvidado", "Sangriento", "Oscuro", "Luminoso", "Roto", "Eterno", "Infinito", "Fragmentado", "Perdido", "Oculto", "Silencioso", "Carmesí", "Dorado", "Metálico", "Cuántico", "Cibernético", "Arcano", "Místico", "Profundo", "Letal", "Tóxico", "Mutante", "Primigenio", "Desolado", "Sombrío", "Gélido", "Ardiente", "Ceniciento", "Corrupto", "Purificado", "Maldito", "Bendito", "Sagrado", "Profano", "Radiactivo", "Mecánico", "Orgánico", "Sintético", "Virtual", "Digital", "Analógico", "Astral", "Cósmico", "Estelar", "Solar", "Lunar", "Galáctico", "Dimensional", "Espectral", "Fantasmal", "Invisible", "Intangible", "Cristalino", "Vítreo", "Pétreo", "Férreo", "Óseo", "Carnoso", "Sanguinolento", "Putrefacto", "Marchito", "Floreciente", "Vívido", "Opaco", "Traslúcido", "Resplandeciente", "Cegador", "Tenebroso", "Lúgubre", "Macabro", "Siniestro", "Grotesco", "Sublime", "Majestuoso", "Imponente", "Colosal", "Titánico", "Enano", "Microscópico", "Infinitesimal", "Absoluto", "Relativo", "Paradójico", "Caótico", "Ordenado", "Lineal", "Cíclico", "Espiral", "Fracturado", "Intacto", "Virgen", "Inexplorado", "Conocido", "Desconocido", "Aislado", "Conectado", "Entrelazado", "Superpuesto", "Invertido", "Distorsionado" };

        public string Nombre { get; set; }
        private int _estabilidad;
        public int Estabilidad
        {
            get { return _estabilidad; }
            set { _estabilidad = value >= 100 ? 100 : (value <= 0 ? 0 : value); }
        }
        public Anomalia Anomalia { get; set; }
        public bool Extraida { get; set; }
        public bool Cartografiada { get; set; }
        public int CoordenadaX { get; set; }
        public int CoordenadaY { get; set; }

        [JsonIgnore]
        public char[,] MapaLocal { get; private set; }
        [JsonIgnore]
        public int CadeteStartX { get; private set; }
        [JsonIgnore]
        public int CadeteStartY { get; private set; }

        public int AnchoMapa { get; } = 40;
        public int AltoMapa { get; } = 20;

        public Realidad()
        {
            Random rndRealidad = new Random();
            this.Nombre = $"{nombresMundos[rndRealidad.Next(nombresMundos.Length)]} {adjetivos[rndRealidad.Next(adjetivos.Length)]}";
            this.Estabilidad = rndRealidad.Next(30, 70);
            this.Anomalia = (Anomalia)rndRealidad.Next(0, 4);
            ListaRealidades.Add(this);
            Extraida = false;
            Cartografiada = false;
            CoordenadaX = -1;
            CoordenadaY = -1;

            ConstruirMapaBase();
        }

        public void InicializarMapaSiNoExiste()
        {
            if (MapaLocal == null)
                ConstruirMapaBase();
        }

        private void ConstruirMapaBase()
        {
            Random rndRealidad = new Random();
            MapaLocal = new char[AltoMapa, AnchoMapa];
            for (int y = 0; y < AltoMapa; y++)
                for (int x = 0; x < AnchoMapa; x++)
                    MapaLocal[y, x] = '·';

            char[] ruidoBorde = { '█', '▓', '▒', '░' };
            for (int y = 0; y < AltoMapa; y++)
            {
                for (int x = 0; x < AnchoMapa; x++)
                {
                    int distX = Math.Min(x, AnchoMapa - 1 - x);
                    int distY = Math.Min(y, AltoMapa - 1 - y);
                    int distAlBorde = Math.Min(distX, distY);
                    if (distAlBorde < 4 && rndRealidad.Next(100) < (90 - (distAlBorde * 20)))
                        MapaLocal[y, x] = ruidoBorde[Math.Min(distAlBorde, 3)];
                }
            }

            int baseRx, baseRy;
            do
            {
                baseRx = rndRealidad.Next(4, AnchoMapa - 4);
                baseRy = rndRealidad.Next(4, AltoMapa - 4);
            } while (MapaLocal[baseRy, baseRx] != '·');

            MapaLocal[baseRy, baseRx] = '☗';
            CadeteStartX = baseRx;
            CadeteStartY = baseRy;
        }

        public void RellenarEntidadesLocales(int nivelJugador)
        {
            InicializarMapaSiNoExiste();
            Random rnd = new Random();
            for (int y = 0; y < AltoMapa; y++)
            {
                for (int x = 0; x < AnchoMapa; x++)
                {
                    char c = MapaLocal[y, x];
                    if (c == '☖' || c == '಄' || c == '♡' || c == '▤' || c == 'Ж' || c == 'Φ' || c == '?')
                        MapaLocal[y, x] = '·';
                }
            }

            void ColocarEntidad(char simbolo, int cantidad)
            {
                for (int i = 0; i < cantidad; i++)
                {
                    int rx, ry;
                    do
                    {
                        rx = rnd.Next(3, AnchoMapa - 3);
                        ry = rnd.Next(3, AltoMapa - 3);
                    } while (MapaLocal[ry, rx] != '·');
                    MapaLocal[ry, rx] = simbolo;
                }
            }

            ColocarEntidad('☖', rnd.Next(1, 4));
            ColocarEntidad('಄', rnd.Next(2, 5));
            ColocarEntidad('♡', rnd.Next(2, 5));
            ColocarEntidad('▤', rnd.Next(4, 7));
            ColocarEntidad('Ж', rnd.Next(5 + nivelJugador, 8 + (nivelJugador * 2)));
            ColocarEntidad('Φ', rnd.Next(4, 8));
            ColocarEntidad('?', rnd.Next(2, 6));
        }
    }

    public class AtlasRealidades
    {
        public static int alto { get; private set; } = 18;
        public static int ancho { get; private set; } = 12;
        private static string[,] Atlas = new string[alto, ancho];
        private static List<(int, int)> CoordenadasOcupadas = new List<(int, int)>();

        public static void GenerarAtlas()
        {
            for (int i = 0; i < alto; i++)
                for (int j = 0; j < ancho; j++)
                    Atlas[i, j] = "[ ]";
        }

        public static void ActualizarAtlas()
        {
            CoordenadasOcupadas.Clear();
            GenerarAtlas();
            Random rnd = new Random();

            foreach (Realidad realidad in Realidad.ListaRealidades)
            {
                int mitadX = alto / 2;
                int mitadY = ancho / 2;

                if (realidad.Extraida)
                {
                    if (realidad.CoordenadaX == -1)
                    {
                        bool coordenadaValida = false;
                        int x = 0, y = 0;
                        do
                        {
                            switch (realidad.Anomalia)
                            {
                                case Anomalia.Tiempo: x = rnd.Next(0, mitadX); y = rnd.Next(mitadY, ancho); break;
                                case Anomalia.Espacio: x = rnd.Next(0, mitadX); y = rnd.Next(0, mitadY); break;
                                case Anomalia.Mente: x = rnd.Next(mitadX, alto); y = rnd.Next(0, mitadY); break;
                                case Anomalia.Silencio: x = rnd.Next(mitadX, alto); y = rnd.Next(mitadY, ancho); break;
                            }
                            if (!CoordenadasOcupadas.Contains((x, y)))
                            {
                                coordenadaValida = true;
                                realidad.CoordenadaX = x;
                                realidad.CoordenadaY = y;
                            }
                        } while (!coordenadaValida);
                    }
                    CoordenadasOcupadas.Add((realidad.CoordenadaX, realidad.CoordenadaY));
                    Atlas[realidad.CoordenadaX, realidad.CoordenadaY] = "[*]";
                }
                else
                {
                    for (int i = 0; i < 4; i++)
                    {
                        bool coordenadaValida = false;
                        int x = 0, y = 0;
                        do
                        {
                            if (i == 1) { x = rnd.Next(0, mitadX); y = rnd.Next(0, mitadY); }
                            else if (i == 0) { x = rnd.Next(0, mitadX); y = rnd.Next(mitadY, ancho); }
                            else if (i == 2) { x = rnd.Next(mitadX, alto); y = rnd.Next(0, mitadY); }
                            else { x = rnd.Next(mitadX, alto); y = rnd.Next(mitadY, ancho); }

                            if (!CoordenadasOcupadas.Contains((x, y)))
                            {
                                coordenadaValida = true;
                                CoordenadasOcupadas.Add((x, y));
                            }
                        } while (!coordenadaValida);
                        Atlas[x, y] = "[?]";
                    }
                }
            }
        }

        public static string ObtenerSimboloLimpio(int fila, int columna) => Atlas[fila, columna];
    }

    public class DatosPartida
    {
        public Usuario Jugador { get; set; }
        public Realidad RealidadActual { get; set; }
    }

    public class Objeto
    {
        private static readonly object[,] Catalogo =
        {
            // ANOMALÍA: TIEMPO
            { "Reloj de Arena Invertido", Anomalia.Tiempo, "La arena fluye hacia arriba, revirtiendo el decaimiento temporal en tu sector de la realidad.", 3 },
            { "Cronómetro Fracturado", Anomalia.Tiempo, "Al presionarlo, congelas los ciclos temporales a tu alrededor por unos instantes cruciales.", 2 },
            { "Péndulo de Newton", Anomalia.Tiempo, "Absorbe la energía cinética de un flujo de tiempo acelerado y estabiliza la simulación.", 4 },
            { "Metrónomo Mecánico", Anomalia.Tiempo, "Su tic-tac rítmico interrumpe las paradojas y restaura el flujo normal de los segundos.", 3 },
            { "Calendario Perpetuo", Anomalia.Tiempo, "Un disco antiguo que ancla tu existencia al 'presente absoluto', evitando que te pierdas en ecos del pasado.", 2 },
            { "Brújula de Épocas", Anomalia.Tiempo, "Sus agujas no apuntan al norte, sino al 'ahora', guiándote a través de las distorsiones del reloj.", 2 },
            { "Engranaje de Bronce", Anomalia.Tiempo, "Un remanente de una máquina del tiempo fallida; emitir su pulso ralentiza la realidad.", 1 },
            { "Reloj de Bolsillo Oxidado", Anomalia.Tiempo, "Aunque no funciona, tenerlo cerca estabiliza mágicamente las fluctuaciones temporales de NEXUS.", 3 },
            { "Reliquia del Mañana", Anomalia.Tiempo, "Un objeto que aún no ha sido creado. Su sola existencia fuerza a la línea de tiempo a corregirse.", 1 },
            { "Diapasón de Cronos", Anomalia.Tiempo, "Emite una frecuencia que hace vibrar el tiempo mismo, desenredando nudos temporales peligrosos.", 2 },

            // ANOMALÍA: ESPACIO
            { "Compás Dorado", Anomalia.Espacio, "Mide distancias imposibles, permitiendo encontrar la salida de espacios hiperdimensionales.", 3 },
            { "Mapa en Blanco", Anomalia.Espacio, "La tinta aparece sola, delineando la topografía cambiante de realidades inestables.", 2 },
            { "Astrolabio Cuántico", Anomalia.Espacio, "Alinea tu posición con estrellas virtuales, anclando tu presencia física en un solo lugar.", 4 },
            { "Tiza de Plomo", Anomalia.Espacio, "Permite trazar puertas en superficies sólidas para evadir los dobleces espaciales infinitos.", 3 },
            { "Caleidoscopio Roto", Anomalia.Espacio, "Al mirar por él, las dimensiones superpuestas se colapsan en una sola perspectiva clara.", 2 },
            { "Prisma de Gravedad", Anomalia.Espacio, "Invierte y normaliza la gravedad local, salvándote de bucles espaciales infinitos.", 1 },
            { "Sextante Ciego", Anomalia.Espacio, "Te guía a través de las distorsiones de la realidad sin necesidad de depender de tus ojos.", 3 },
            { "Orbe de Contención", Anomalia.Espacio, "Una esfera pesada que evita que el espacio a tu alrededor se expanda o encoja infinitamente.", 2 },
            { "Hilo de Ariadna", Anomalia.Espacio, "Un cable luminoso que se despliega para que no te pierdas en los laberintos geométricos de la simulación.", 3 },
            { "Lente de Distorsión", Anomalia.Espacio, "Filtra la luz curvada de la anomalía, revelando la estructura real del universo que pisas.", 2 },

            // ANOMALÍA: MENTE
            { "Diario Sin Nombre", Anomalia.Mente, "Al leer sus páginas vacías, tu memoria se reescribe y la locura retrocede.", 3 },
            { "Gafas de Plomo", Anomalia.Mente, "Bloquean las alucinaciones inducidas por la realidad, manteniendo tu percepción intacta.", 4 },
            { "Tótem de Equilibrio", Anomalia.Mente, "Una pequeña peonza. Si cae, sabes que lo que estás viendo es falso, aferrando tu mente a la verdad.", 2 },
            { "Espejo Empañado", Anomalia.Mente, "Refleja tu verdadero yo sin filtros, disipando las ilusiones implantadas en tu córtex.", 3 },
            { "Caja de Música a Cuerda", Anomalia.Mente, "Su melodía simple y análoga ahoga los susurros oscuros de la anomalía mental.", 2 },
            { "Cáliz de la Memoria", Anomalia.Mente, "Contiene un líquido que restaura los recuerdos que la anomalía IRIS intentó borrarte.", 1 },
            { "Libro de Geometría", Anomalia.Mente, "El orden estricto de las matemáticas en sus páginas ancla tu cerebro a la realidad lógica.", 3 },
            { "Fotografía Quemada", Anomalia.Mente, "Un recuerdo de tu vida real que te recuerda quién eres, reforzando tu voluntad.", 2 },
            { "Casco Aislante", Anomalia.Mente, "Previene que la estática mental generada por NEXUS fría tus sinapsis neuronales.", 3 },
            { "Píldora Placebo", Anomalia.Mente, "No hace absolutamente nada, pero tu fe en ella cura tu psique instantáneamente.", 1 },

            // ANOMALÍA: SILENCIO
            { "Flauta de Hueso", Anomalia.Silencio, "Su silbido agudo rompe las burbujas de vacío acústico en el ambiente.", 3 },
            { "Campana de Bronce", Anomalia.Silencio, "Un solo repique genera ondas de choque que destrozan la anomalía del silencio absoluto.", 2 },
            { "Caja de Truenos", Anomalia.Silencio, "Altera la presión del aire creando un estruendo que hace vibrar la realidad muerta.", 1 },
            { "Diapasón Resonante", Anomalia.Silencio, "Vibra sin cesar, dándote un punto de referencia vital cuando no puedes escuchar tu propia voz.", 4 },
            { "Gramófono Portátil", Anomalia.Silencio, "Reproduce estática a un volumen ensordecedor para ahogar el vacío inminente.", 2 },
            { "Silbato de Alta Frecuencia", Anomalia.Silencio, "Inaudible para los humanos, pero desestabiliza las bolsas de mutismo de la red.", 3 },
            { "Rocas Rítmicas", Anomalia.Silencio, "Un par de piedras que al chocar generan ecos infinitos, rompiendo la privación sensorial.", 3 },
            { "Reloj de Alarma Roto", Anomalia.Silencio, "Su timbre suena de manera errática, inyectando ruido blanco donde la realidad ha perdido su sonido.", 2 },
            { "Sonajero de Cobre", Anomalia.Silencio, "Desgarra el velo del silencio y restaura las ondas sonoras en un radio cercano.", 3 },
            { "Eco Enfrascado", Anomalia.Silencio, "Al romper el frasco, libera un ruido guardado durante eones que destruye la anomalía al instante.", 1 }
        };

        public string Nombre { get; set; }
        public Anomalia Contrarresta { get; set; }
        public string Descripcion { get; set; }
        public int Usos { get; set; }
        public Anomalia Anomalia { get; set; }

        public Objeto()
        {
            Random rnd = new Random();
            this.Anomalia = (Anomalia)rnd.Next(0, 4);
            int ID = rnd.Next(0, Catalogo.GetLength(0));

            this.Nombre = (string)Catalogo[ID, 0];
            this.Contrarresta = (Anomalia)Catalogo[ID, 1];
            this.Descripcion = (string)Catalogo[ID, 2];
            this.Usos = (int)Catalogo[ID, 3];
        }
    }
}