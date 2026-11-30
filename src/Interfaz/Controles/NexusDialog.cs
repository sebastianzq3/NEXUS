using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Interfaz.Audio;
using Interfaz.Graficos;

namespace Interfaz.Controles
{
    /// <summary>
    /// Reemplazo táctico de <see cref="MessageBox"/> para que ningún aviso use el estilo
    /// clásico de Windows. Admite OK y Sí/No con los mismos resultados.
    /// </summary>
    public sealed class NexusDialog : Form
    {
        private readonly Color acento;
        private readonly MessageBoxIcon icono;
        private readonly bool exigeRespuesta;
        private bool respondido;

        public static DialogResult Mostrar(string texto, string titulo, MessageBoxButtons botones, MessageBoxIcon icono, SonidoNexus? sonido = null)
        {
            Form propietario = BuscarPropietario();
            using NexusDialog dialogo = new NexusDialog(texto, titulo, botones, icono);
            dialogo.StartPosition = propietario != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            NexusAudioService.Actual.Reproducir(sonido ?? (icono == MessageBoxIcon.Error ? SonidoNexus.Error : SonidoNexus.ModalAbrir));
            return dialogo.ShowDialog(propietario);
        }

        private static Form BuscarPropietario()
        {
            Form activo = ActiveForm;
            if (activo != null && activo.Visible) return activo;

            for (int i = Application.OpenForms.Count - 1; i >= 0; i--)
            {
                Form f = Application.OpenForms[i];
                if (f.Visible && !f.IsDisposed) return f;
            }
            return null;
        }

        private NexusDialog(string texto, string titulo, MessageBoxButtons botones, MessageBoxIcon icono)
        {
            this.icono = icono;
            exigeRespuesta = botones == MessageBoxButtons.YesNo;
            acento = icono switch
            {
                MessageBoxIcon.Error => NexusTheme.Rojo,
                MessageBoxIcon.Warning => NexusTheme.Oro,
                MessageBoxIcon.Question => NexusTheme.Magenta,
                _ => NexusTheme.Cian
            };

            Text = titulo;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            ControlBox = !exigeRespuesta;
            BackColor = Color.FromArgb(16, 20, 28);
            ForeColor = NexusTheme.Texto;
            Font = NexusTheme.Fuente(10f);
            DoubleBuffered = true;

            int alturaMaxima = Screen.PrimaryScreen.WorkingArea.Height - 150;
            int anchoTexto = 500;
            Size medido = Medir(texto, anchoTexto);

            // Los textos largos (manual) se ensanchan antes de recurrir al desplazamiento.
            if (medido.Height + 12 > alturaMaxima)
            {
                anchoTexto = 700;
                medido = Medir(texto, anchoTexto);
            }
            int altoTexto = Math.Max(56, medido.Height + 12);
            bool conDesplazamiento = altoTexto > alturaMaxima;
            int altoVisible = Math.Min(altoTexto, alturaMaxima);

            ClientSize = new Size(anchoTexto + 120, altoVisible + 98);

            Panel contenedor = new Panel
            {
                Bounds = new Rectangle(92, 24, anchoTexto + (conDesplazamiento ? 22 : 8), altoVisible),
                AutoScroll = conDesplazamiento,
                BackColor = BackColor
            };
            Label lblTexto = new Label
            {
                Text = texto,
                UseMnemonic = false,
                UseCompatibleTextRendering = false,
                Bounds = new Rectangle(0, 0, anchoTexto, altoTexto),
                BackColor = BackColor
            };
            contenedor.Controls.Add(lblTexto);
            Controls.Add(contenedor);

            int yBotones = ClientSize.Height - 54;
            if (exigeRespuesta)
            {
                NexusButton si = CrearBoton("SÍ", DialogResult.Yes, Color.FromArgb(0, 150, 100), ClientSize.Width - 310, yBotones);
                NexusButton no = CrearBoton("NO", DialogResult.No, Color.FromArgb(160, 45, 55), ClientSize.Width - 160, yBotones);
                AcceptButton = si;
                Controls.Add(si);
                Controls.Add(no);
                ActiveControl = si;
            }
            else
            {
                NexusButton ok = CrearBoton("ACEPTAR", DialogResult.OK, Color.FromArgb(0, 130, 165), ClientSize.Width - 160, yBotones);
                AcceptButton = ok;
                CancelButton = ok;
                Controls.Add(ok);
                ActiveControl = ok;
            }
        }

        private Size Medir(string texto, int ancho)
            => TextRenderer.MeasureText(texto, Font, new Size(ancho, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

        private NexusButton CrearBoton(string texto, DialogResult resultado, Color color, int x, int y)
        {
            NexusButton b = new NexusButton
            {
                Text = texto,
                Bounds = new Rectangle(x, y, 135, 38),
                ColorBase = color,
                Font = NexusTheme.Fuente(10f, FontStyle.Bold)
            };
            b.Click += (s, e) =>
            {
                respondido = true;
                DialogResult = resultado;
                Close();
            };
            return b;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Igual que MessageBox Sí/No: no puede cerrarse (Alt+F4) sin elegir una opción.
            if (exigeRespuesta && !respondido && e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using SolidBrush relleno = new SolidBrush(Color.FromArgb(45, acento));
            using SolidBrush solido = new SolidBrush(acento);
            using Pen contorno = new Pen(acento, 2.2f) { LineJoin = LineJoin.Round };

            g.FillRectangle(solido, 0, 0, ClientSize.Width, 3);
            g.DrawLine(contorno, 20, ClientSize.Height - 64, ClientSize.Width - 20, ClientSize.Height - 64);

            // Icono geométrico según la severidad.
            const float cx = 48, cy = 52, r = 24;
            PointF[] forma = icono switch
            {
                MessageBoxIcon.Warning => Poligono(cx, cy + 3, r + 3, 3, -90),
                MessageBoxIcon.Error => Poligono(cx, cy, r, 8, 22.5f),
                MessageBoxIcon.Question => Poligono(cx, cy, r + 2, 4, -90),
                _ => Poligono(cx, cy, r, 6, -90)
            };
            g.FillPolygon(relleno, forma);
            g.DrawPolygon(contorno, forma);

            if (icono == MessageBoxIcon.Error)
            {
                using Pen aspa = new Pen(acento, 4f);
                g.DrawLine(aspa, cx - 8, cy - 8, cx + 8, cy + 8);
                g.DrawLine(aspa, cx + 8, cy - 8, cx - 8, cy + 8);
            }
            else if (icono == MessageBoxIcon.Question)
            {
                using Pen signo = new Pen(acento, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(signo, cx - 6, cy - 12, 12, 12, 180, 270);
                g.DrawLine(signo, cx, cy, cx, cy + 3);
                g.FillEllipse(solido, cx - 2.2f, cy + 7, 4.4f, 4.4f);
            }
            else if (icono == MessageBoxIcon.Warning)
            {
                g.FillRectangle(solido, cx - 2, cy - 7, 4, 13);
                g.FillRectangle(solido, cx - 2, cy + 9, 4, 4);
            }
            else
            {
                g.FillRectangle(solido, cx - 2, cy - 11, 4, 4);
                g.FillRectangle(solido, cx - 2, cy - 4, 4, 15);
            }
        }

        private static PointF[] Poligono(float cx, float cy, float r, int lados, float anguloInicial)
        {
            PointF[] p = new PointF[lados];
            for (int i = 0; i < lados; i++)
            {
                double a = (anguloInicial + 360.0 / lados * i) * Math.PI / 180.0;
                p[i] = new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
            }
            return p;
        }
    }
}
