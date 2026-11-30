using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Barra de título propia para ventanas sin bordes: arrastre, doble clic para
    /// maximizar y botones de minimizar, maximizar/restaurar y cerrar.
    /// </summary>
    public class NexusTitleBar : Panel
    {
        public const int Altura = 34;
        private const int AnchoBoton = 46;
        private const int WmNcLButtonDown = 0x00A1;
        private const int HtCaption = 2;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr ventana, int mensaje, IntPtr w, IntPtr l);

        private readonly NexusButton btnMinimizar;
        private readonly NexusButton btnMaximizar;
        private readonly NexusButton btnCerrar;
        private readonly ToolTip ayuda = new ToolTip();
        private Icon icono;

        public NexusTitleBar()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            Dock = DockStyle.Top;
            Height = Altura;
            BackColor = Color.FromArgb(16, 20, 30);

            btnMinimizar = CrearBoton(IconoBoton.Minimizar, Color.FromArgb(0, 120, 160), "Minimizar");
            btnMaximizar = CrearBoton(IconoBoton.Restaurar, Color.FromArgb(0, 120, 160), "Restaurar");
            btnCerrar = CrearBoton(IconoBoton.Cruz, Color.FromArgb(185, 40, 55), "Cerrar");

            btnMinimizar.Click += (s, e) => { Form f = FindForm(); if (f != null) f.WindowState = FormWindowState.Minimized; };
            btnMaximizar.Click += (s, e) => AlternarMaximizado();
            btnCerrar.Click += (s, e) => FindForm()?.Close();

            Controls.AddRange(new Control[] { btnMinimizar, btnMaximizar, btnCerrar });
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Icon Icono
        {
            get => icono;
            set { icono = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool MostrarMinimizar { get => minimizar; set { minimizar = value; Recolocar(); } }
        private bool minimizar = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool MostrarMaximizar { get => maximizar; set { maximizar = value; Recolocar(); } }
        private bool maximizar = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool MostrarCerrar { get => cerrar; set { cerrar = value; Recolocar(); } }
        private bool cerrar = true;

        /// <summary>Actualiza el icono del botón según el estado de la ventana.</summary>
        public void SincronizarEstado()
        {
            bool maximizada = FindForm()?.WindowState == FormWindowState.Maximized;
            btnMaximizar.Icono = maximizada ? IconoBoton.Restaurar : IconoBoton.Maximizar;
            btnMaximizar.AccessibleName = maximizada ? "Restaurar" : "Maximizar";
            ayuda.SetToolTip(btnMaximizar, btnMaximizar.AccessibleName);
            Invalidate();
        }

        private void AlternarMaximizado()
        {
            Form f = FindForm();
            if (f == null) return;
            f.WindowState = f.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }

        private NexusButton CrearBoton(IconoBoton simbolo, Color color, string descripcion)
        {
            NexusButton b = new NexusButton
            {
                Icono = simbolo,
                ColorBase = color,
                Enfocable = false,
                TabStop = false,
                AccessibleName = descripcion
            };
            ayuda.SetToolTip(b, descripcion);
            return b;
        }

        private void Recolocar()
        {
            if (btnCerrar == null) return;
            btnMinimizar.Visible = minimizar;
            btnMaximizar.Visible = maximizar;
            btnCerrar.Visible = cerrar;

            int x = Width - 4;
            foreach (var (boton, visible) in new[] { (btnCerrar, cerrar), (btnMaximizar, maximizar), (btnMinimizar, minimizar) })
            {
                if (!visible) continue;
                x -= AnchoBoton;
                boton.SetBounds(x, 3, AnchoBoton - 3, Height - 7);
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            Recolocar();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Form f = FindForm();
            if (f == null || e.Button != MouseButtons.Left) return;

            if (e.Clicks == 2 && maximizar)
            {
                AlternarMaximizado();
                return;
            }

            // Una ventana maximizada no se arrastra; primero hay que restaurarla.
            if (f.WindowState != FormWindowState.Normal) return;
            ReleaseCapture();
            SendMessage(f.Handle, WmNcLButtonDown, (IntPtr)HtCaption, IntPtr.Zero);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int x = 12;
            if (icono != null)
            {
                g.DrawIcon(icono, new Rectangle(10, (Height - 20) / 2, 20, 20));
                x = 38;
            }

            int ancho = Width - x - AnchoBoton * 3 - 10;
            TextRenderer.DrawText(g, FindForm()?.Text ?? string.Empty, NexusTheme.Fuente(9.5f, FontStyle.Bold),
                new Rectangle(x, 0, Math.Max(10, ancho), Height - 2), NexusTheme.Texto,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using Pen linea = new Pen(Color.FromArgb(150, NexusTheme.Cian), 1f);
            g.DrawLine(linea, 0, Height - 1, Width, Height - 1);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ayuda.Dispose();
            base.Dispose(disposing);
        }
    }
}
