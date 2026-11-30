using System;
using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Controls;
using Nexus.UI.Rendering;

// no se encontraron entradas inválidas

namespace Nexus.UI
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        // Paneles principales de navegación
        private Panel pnlPerfiles;
        private Panel pnlJuego;

        // Controles de Pantalla 1: Gestor de Perfiles
        private Label lblTituloNexus;
        private Label lblSubtituloNexus;
        private DataGridView dgvPerfiles;
        private TextBox txtNuevoNombre;
        private NexusNumeric numNuevaEdad;
        private NexusButton btnCargarPerfil;
        private NexusButton btnCrearPerfil;
        private NexusButton btnPurgarPerfil;

        // Persistencia Dual (JSON / SQL Server)
        private GroupBox grpPersistencia;
        private NexusRadio rbPersistenciaJson;
        private NexusRadio rbPersistenciaSql;
        private NexusLabel lblEstadoSql;
        private Label lblDetalleMotor;
        private NexusButton btnProbarSql;
        private NexusButton btnConfigSql;
        private NexusButton btnMigrarJsonASql;
        private NexusButton btnAdminPreguntas;

        // Controles de Pantalla 2: HUD Superior
        private Panel pnlHud;
        private NexusLabel lblExploradorInfo;
        private NexusLabel lblRealidadInfo;
        private NexusLabel lblObjetivoInfo;
        private NexusLabel lblIrisEstado;
        private NexusBar pbVida;
        private NexusBar pbEnergia;
        private NexusBar pbEstabilidad;
        private NexusLabel lblVidaVal;
        private NexusLabel lblEnergiaVal;
        private NexusLabel lblEstabilidadVal;
        private NexusLabel lblRecursosVal;

        // Lienzo Central del Mapa 40x20 (GDI+ DoubleBuffered)
        private BufferedCanvas canvasMapa;
        private MapLegend leyendaMapa;

        // Panel Lateral Derecho: Controles de Hub y Log
        private Panel pnlLateral;
        private NexusButton btnNuevaIncursion;
        private NexusButton btnExtraerSector;
        private NexusButton btnInventario;
        private NexusButton btnRecargarEnergia;
        private NexusButton btnTienda;
        private NexusButton btnAtlas;
        private NexusButton btnManualEstado;
        private NexusButton btnExtraerRealidad;
        private NexusButton btnDesconectar;
        private RichTextBox rtbLog;

        // Contenedores y rótulos que reposiciona Form1.Layout.cs
        private GroupBox grpNuevo;
        private Label lblNombre;
        private Label lblEdad;
        private NexusLabel lblVidaTitulo;
        private NexusLabel lblEnergiaTitulo;
        private NexusLabel lblEstabilidadTitulo;
        private Label lblMenuComandos;
        private NexusLabel lblRegistroTitulo;
        private AudioControl audioJuego;

        // Timers
        private System.Windows.Forms.Timer timerIris;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Las posiciones definitivas las calcula Form1.Layout.cs según el tamaño de la ventana.
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.KeyPreview = true;
            this.Text = "NEXUS TRAINING SYSTEM - Simulador Multiversal";
            this.FormBorderStyle = FormBorderStyle.None;
            this.MinimumSize = new Size(1024, 600);
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(14, 16, 22);
            this.ForeColor = Color.FromArgb(220, 230, 240);
            this.Font = new Font("Consolas", 10F, FontStyle.Regular);

            // =========================================================
            // 1. PANEL GESTOR DE PERFILES (PANTALLA INICIAL)
            // =========================================================
            this.pnlPerfiles = new BufferedCanvas
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 16, 22)
            };

            this.lblTituloNexus = new Label
            {
                Text = "╔═══ N E X U S   T R A I N I N G   S Y S T E M ═══╗",
                Font = new Font("Consolas", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 255, 255),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(100, 100, 1020, 30)
            };

            this.lblSubtituloNexus = new Label
            {
                Text = "SISTEMA DE ANCLAJE MULTIVERSAL // GESTIÓN BIOMÉTRICA Y PERSISTENCIA DUAL",
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 100, 255),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(100, 132, 1020, 20)
            };

            this.dgvPerfiles = new DataGridView
            {
                Bounds = new Rectangle(160, 158, 900, 224),
                BackgroundColor = Color.FromArgb(22, 26, 35),
                ForeColor = Color.FromArgb(0, 255, 140),
                GridColor = Color.FromArgb(0, 140, 160),
                BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false
            };
            this.dgvPerfiles.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 38, 52);
            this.dgvPerfiles.ColumnHeadersDefaultCellStyle.ForeColor = Color.Cyan;
            this.dgvPerfiles.ColumnHeadersDefaultCellStyle.Font = new Font("Consolas", 10.5F, FontStyle.Bold);
            this.dgvPerfiles.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 38, 52);
            this.dgvPerfiles.DefaultCellStyle.BackColor = Color.FromArgb(22, 26, 35);
            this.dgvPerfiles.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0, 100, 120);
            this.dgvPerfiles.DefaultCellStyle.SelectionForeColor = Color.White;

            // Grupo de creación de nuevo explorador
            this.grpNuevo = new GroupBox
            {
                Text = " [ REGISTRAR NUEVO EXPLORADOR ] ",
                ForeColor = Color.Cyan,
                Bounds = new Rectangle(160, 388, 540, 95)
            };

            this.lblNombre = new Label { Text = "Designación (Nombre):", Bounds = new Rectangle(18, 26, 184, 22), ForeColor = Color.White };
            this.txtNuevoNombre = new TextBox
            {
                Bounds = new Rectangle(204, 23, 174, 26),
                BackColor = Color.FromArgb(30, 35, 45),
                ForeColor = Color.SpringGreen,
                BorderStyle = BorderStyle.FixedSingle
            };

            this.lblEdad = new Label { Text = "Edad (Mín. 18):", Bounds = new Rectangle(18, 58, 175, 22), ForeColor = Color.White };
            this.numNuevaEdad = new NexusNumeric
            {
                Bounds = new Rectangle(204, 55, 120, 28),
                Minimum = 18,
                Maximum = 120,
                Value = 20,
                BackColor = Color.FromArgb(30, 35, 45),
                ForeColor = Color.SpringGreen
            };

            this.btnCrearPerfil = CrearBotonEstilizado("REGISTRAR Y ENTRAR", new Rectangle(388, 22, 138, 60), Color.FromArgb(0, 180, 100));
            this.grpNuevo.Controls.AddRange(new Control[] { this.lblNombre, this.txtNuevoNombre, this.lblEdad, this.numNuevaEdad, this.btnCrearPerfil });

            this.btnCargarPerfil = CrearBotonEstilizado("CARGAR PERFIL SELECCIONADO", new Rectangle(715, 394, 345, 42), Color.FromArgb(0, 150, 190));
            this.btnPurgarPerfil = CrearBotonEstilizado("PURGAR REGISTRO (BORRAR)", new Rectangle(715, 441, 345, 42), Color.FromArgb(180, 40, 50));

            // Grupo de Persistencia Dual (JSON / SQL Server)
            this.grpPersistencia = new GroupBox
            {
                Text = " [ ARQUITECTURA DE PERSISTENCIA Y MEMORIA RELACIONAL ] ",
                ForeColor = Color.FromArgb(0, 229, 255),
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                Bounds = new Rectangle(160, 492, 900, 150)
            };

            this.rbPersistenciaJson = new NexusRadio
            {
                Text = "Archivo plano JSON (%LocalAppData%)",
                Bounds = new Rectangle(16, 23, 308, 27),
                ForeColor = Color.White,
                Font = new Font("Consolas", 9.5F, FontStyle.Regular),
                Checked = true
            };

            this.rbPersistenciaSql = new NexusRadio
            {
                Text = "SQL Server relacional (NexusDB)",
                Bounds = new Rectangle(328, 23, 254, 27),
                ForeColor = Color.FromArgb(0, 255, 140),
                Font = new Font("Consolas", 9.5F, FontStyle.Bold)
            };

            this.btnProbarSql = CrearBotonEstilizado("PROBAR CONEXIÓN", new Rectangle(585, 20, 150, 30), Color.FromArgb(40, 110, 180));
            this.btnProbarSql.Font = new Font("Consolas", 8.5F, FontStyle.Bold);

            this.btnConfigSql = CrearBotonEstilizado("CONFIGURAR CADENA", new Rectangle(740, 20, 145, 30), Color.FromArgb(80, 70, 140));
            this.btnConfigSql.Font = new Font("Consolas", 8.5F, FontStyle.Bold);

            this.lblEstadoSql = new NexusLabel
            {
                Text = "ESTADO: Modo JSON Activo | Listo para conmutar a Microsoft SQL Server",
                Bounds = new Rectangle(20, 54, 555, 24),
                Font = new Font("Consolas", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 255, 200)
            };

            this.btnMigrarJsonASql = CrearBotonEstilizado("MIGRAR PARTIDAS JSON A SQL SERVER", new Rectangle(585, 54, 300, 30), Color.FromArgb(0, 140, 110));
            this.btnMigrarJsonASql.Font = new Font("Consolas", 8.5F, FontStyle.Bold);

            this.btnAdminPreguntas = CrearBotonEstilizado("ADMINISTRAR PREGUNTAS", new Rectangle(645, 96, 240, 34), Color.FromArgb(120, 80, 40));
            this.btnAdminPreguntas.Font = new Font("Consolas", 8.5F, FontStyle.Bold);
            this.btnAdminPreguntas.Enabled = false; // Requiere modo SQL y permiso de editor.

            this.lblDetalleMotor = new Label
            {
                Text = "Conexión objetivo: .\\SQLEXPRESS | Base: NexusDB (6 tablas 3FN, transacciones ACID, ADO.NET puro)\nPara inicializar la BD relacional: powershell -ExecutionPolicy Bypass -File .\\database\\run_scripts.ps1",
                Bounds = new Rectangle(20, 84, 860, 55),
                Font = new Font("Consolas", 8.2F, FontStyle.Regular),
                ForeColor = Color.FromArgb(140, 165, 195)
            };

            this.grpPersistencia.Controls.AddRange(new Control[]
            {
                this.rbPersistenciaJson, this.rbPersistenciaSql,
                this.btnProbarSql, this.btnConfigSql,
                this.lblEstadoSql, this.btnMigrarJsonASql,
                this.btnAdminPreguntas, this.lblDetalleMotor
            });

            this.btnProbarSql.Icono = IconoBoton.Rayo;
            this.btnConfigSql.Icono = IconoBoton.Engranaje;
            this.btnMigrarJsonASql.Icono = IconoBoton.Sincronizar;
            this.btnAdminPreguntas.Icono = IconoBoton.Engranaje;
            this.btnCargarPerfil.Icono = IconoBoton.Reproducir;
            this.btnPurgarPerfil.Icono = IconoBoton.Cruz;

            this.pnlPerfiles.Controls.AddRange(new Control[]
            {
                this.lblTituloNexus, this.lblSubtituloNexus, this.dgvPerfiles,
                this.grpNuevo, this.btnCargarPerfil, this.btnPurgarPerfil,
                this.grpPersistencia
            });

            // =========================================================
            // 2. PANEL PRINCIPAL DE JUEGO (HUD + MAPA 40x20 + LATERAL)
            // =========================================================
            this.pnlJuego = new BufferedCanvas
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 16, 22),
                Visible = false
            };

            // HUD Superior
            this.pnlHud = new Panel
            {
                Bounds = new Rectangle(15, 8, 1190, 108),
                BackColor = Color.FromArgb(22, 26, 36),
                BorderStyle = BorderStyle.FixedSingle
            };

            this.lblExploradorInfo = new NexusLabel
            {
                Text = "EXPLORADOR: --- | NIVEL: 1 (EXP: 0/100)",
                Font = new Font("Consolas", 11F, FontStyle.Bold),
                ForeColor = Color.SpringGreen,
                Bounds = new Rectangle(15, 10, 460, 24)
            };

            this.lblRealidadInfo = new NexusLabel
            {
                Text = "REALIDAD: ---",
                Font = new Font("Consolas", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 120, 255),
                Bounds = new Rectangle(480, 10, 380, 24)
            };

            this.lblIrisEstado = new NexusLabel
            {
                Text = "I.R.I.S.: DORMIDA",
                Font = new Font("Consolas", 10.5F, FontStyle.Bold),
                ForeColor = Color.Cyan,
                TextAlign = ContentAlignment.MiddleRight,
                Bounds = new Rectangle(865, 10, 305, 24)
            };

            // Barras de progreso (Vida, Energía, Estabilidad)
            this.lblVidaTitulo = new NexusLabel { Text = "VIDA:", Bounds = new Rectangle(15, 42, 60, 22), ForeColor = Color.LightCoral };
            this.pbVida = new NexusBar { Bounds = new Rectangle(75, 42, 190, 20), Maximum = 100, Value = 100, FillColor = NexusTheme.Carmesi };
            this.lblVidaVal = new NexusLabel { Text = "100/100", Bounds = new Rectangle(270, 42, 90, 22), ForeColor = Color.White };

            this.lblEnergiaTitulo = new NexusLabel { Text = "ENERGÍA:", Bounds = new Rectangle(375, 42, 80, 22), ForeColor = Color.Cyan };
            this.pbEnergia = new NexusBar { Bounds = new Rectangle(460, 42, 190, 20), Maximum = 10, Value = 10, FillColor = NexusTheme.Cian };
            this.lblEnergiaVal = new NexusLabel { Text = "10/10", Bounds = new Rectangle(655, 42, 80, 22), ForeColor = Color.White };

            this.lblEstabilidadTitulo = new NexusLabel { Text = "ESTABILIDAD:", Bounds = new Rectangle(750, 42, 110, 22), ForeColor = Color.Violet };
            this.pbEstabilidad = new NexusBar { Bounds = new Rectangle(865, 42, 210, 20), Maximum = 100, Value = 50, FillColor = NexusTheme.Magenta };
            this.lblEstabilidadVal = new NexusLabel { Text = "50%", Bounds = new Rectangle(1080, 42, 90, 22), ForeColor = Color.White };

            this.lblObjetivoInfo = new NexusLabel
            {
                Text = "OBJETIVO DE EXPEDICIÓN: [ En Campamento ]",
                ForeColor = Color.Gold,
                Bounds = new Rectangle(15, 74, 580, 24)
            };

            this.lblRecursosVal = new NexusLabel
            {
                Text = "FRAGMENTOS: 0  |  RESTOS: 0  |  PROFICIENCIA: 0 PTS  |  MOCHILA: 1/3",
                ForeColor = Color.Orange,
                TextAlign = ContentAlignment.MiddleRight,
                Bounds = new Rectangle(600, 74, 570, 24)
            };

            this.pnlHud.Controls.AddRange(new Control[]
            {
                this.lblExploradorInfo, this.lblRealidadInfo, this.lblIrisEstado,
                this.lblVidaTitulo, this.pbVida, this.lblVidaVal,
                this.lblEnergiaTitulo, this.pbEnergia, this.lblEnergiaVal,
                this.lblEstabilidadTitulo, this.pbEstabilidad, this.lblEstabilidadVal,
                this.lblObjetivoInfo, this.lblRecursosVal
            });

            // Lienzo del Mapa 40x20 (840x482 px -> Celdas de ~21x24 px)
            this.canvasMapa = new BufferedCanvas
            {
                Bounds = new Rectangle(15, 124, 840, 482),
                BackColor = Color.FromArgb(10, 12, 18),
                BorderStyle = BorderStyle.FixedSingle
            };

            this.leyendaMapa = new MapLegend
            {
                Bounds = new Rectangle(15, 610, 840, 62)
            };

            // Panel Lateral de Comandos y Log (SIN NUMERACIÓN)
            this.pnlLateral = new Panel
            {
                Bounds = new Rectangle(865, 124, 340, 548),
                BackColor = Color.FromArgb(20, 24, 34),
                BorderStyle = BorderStyle.FixedSingle
            };

            this.lblMenuComandos = new Label
            {
                Text = "══ PANEL TÁCTICO NEXUS ══",
                ForeColor = Color.Cyan,
                Font = new Font("Consolas", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(10, 7, 320, 24)
            };

            this.btnExtraerSector = CrearBotonEstilizado("Volver al campamento [ESPACIO]", new Rectangle(14, 36, 312, 32), Color.FromArgb(0, 185, 85));
            this.btnNuevaIncursion = CrearBotonEstilizado("Explorar realidad", new Rectangle(14, 71, 312, 32), Color.FromArgb(0, 120, 160));
            this.btnInventario = CrearBotonEstilizado("Inventario y síntesis", new Rectangle(14, 106, 312, 32), Color.FromArgb(60, 70, 110));
            this.btnRecargarEnergia = CrearBotonEstilizado("Recuperar energía [+5 Recarga]", new Rectangle(14, 141, 312, 32), Color.FromArgb(30, 130, 80));
            this.btnTienda = CrearBotonEstilizado("Tienda de proficiencia [Mejoras]", new Rectangle(14, 176, 312, 32), Color.FromArgb(120, 50, 140));
            this.btnManualEstado = CrearBotonEstilizado("Estado y manual", new Rectangle(14, 211, 312, 32), Color.FromArgb(55, 65, 85));
            this.btnAtlas = CrearBotonEstilizado("Atlas de realidades", new Rectangle(14, 246, 312, 32), Color.FromArgb(45, 95, 125));
            this.btnExtraerRealidad = CrearBotonEstilizado("¡Iniciar extracción total! (100%)", new Rectangle(14, 281, 312, 34), Color.FromArgb(180, 140, 0));
            this.btnDesconectar = CrearBotonEstilizado("Guardar y cambiar perfil", new Rectangle(14, 318, 312, 30), Color.FromArgb(150, 40, 45));

            this.lblRegistroTitulo = new NexusLabel
            {
                Text = "── TELEMETRÍA ──",
                ForeColor = Color.Orange,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(12, 355, 138, 28)
            };

            this.audioJuego = new AudioControl { Bounds = new Rectangle(160, 355, 166, 28) };

            this.rtbLog = new RichTextBox
            {
                Bounds = new Rectangle(14, 390, 312, 146),
                BackColor = Color.FromArgb(12, 14, 20),
                ForeColor = Color.SpringGreen,
                Font = new Font("Consolas", 9F),
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle
            };

            this.pnlLateral.Controls.AddRange(new Control[]
            {
                this.lblMenuComandos, this.btnExtraerSector, this.btnNuevaIncursion,
                this.btnInventario, this.btnRecargarEnergia, this.btnTienda,
                this.btnManualEstado, this.btnAtlas, this.btnExtraerRealidad,
                this.btnDesconectar, this.lblRegistroTitulo, this.audioJuego, this.rtbLog
            });

            this.pnlJuego.Controls.AddRange(new Control[]
            {
                this.pnlHud, this.canvasMapa, this.leyendaMapa, this.pnlLateral
            });

            this.Controls.Add(this.pnlJuego);
            this.Controls.Add(this.pnlPerfiles);

            // Barra de título propia (se añade la última para acoplarse arriba)
            this.barraTitulo = new NexusTitleBar();
            this.Controls.Add(this.barraTitulo);

            // Timer de I.R.I.S.
            this.timerIris = new System.Windows.Forms.Timer(this.components)
            {
                Interval = 1200
            };
        }

        private NexusButton CrearBotonEstilizado(string texto, Rectangle bounds, Color colorBase)
        {
            return new NexusButton
            {
                Text = texto,
                Bounds = bounds,
                ColorBase = colorBase,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                TabStop = false,
                // Sin foco de teclado: las flechas quedan reservadas para el mapa.
                Enfocable = false
            };
        }
    }

    /// <summary>
    /// Control de lienzo con DoubleBuffering activado para evitar parpadeos (Flickering) en GDI+.
    /// </summary>
    public class BufferedCanvas : Panel
    {
        public BufferedCanvas()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.UserPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
        }
    }
}