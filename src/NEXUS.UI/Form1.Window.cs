using System;
using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Controls;
using Nexus.UI.Rendering;

namespace Nexus.UI
{
    /// <summary>
    /// Comportamiento de la ventana principal sin bordes: pantalla completa al iniciar,
    /// restaurar/maximizar, redimensionado por los bordes y minimizado desde la barra de tareas.
    /// </summary>
    public partial class Form1
    {
        private const int MargenRedimension = 5;
        private const int EstiloMinimizable = 0x00020000; // WS_MINIMIZEBOX
        private const int WmNcHitTest = 0x0084;

        private NexusTitleBar barraTitulo;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parametros = base.CreateParams;
                parametros.Style |= EstiloMinimizable;
                return parametros;
            }
        }

        /// <summary>Define el tamaño de la ventana restaurada y arranca en pantalla completa.</summary>
        private void ConfigurarVentana()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size restaurada = new Size(
                Math.Max(MinimumSize.Width, (int)(area.Width * 0.88f)),
                Math.Max(MinimumSize.Height, (int)(area.Height * 0.90f)));

            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(
                area.X + (area.Width - restaurada.Width) / 2,
                area.Y + (area.Height - restaurada.Height) / 2,
                restaurada.Width, restaurada.Height);
            WindowState = FormWindowState.Maximized;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (barraTitulo == null || WindowState == FormWindowState.Minimized) return;

            // Restaurada deja un margen libre en los bordes para poder redimensionar.
            Padding margen = new Padding(WindowState == FormWindowState.Maximized ? 0 : MargenRedimension);
            if (Padding != margen) Padding = margen;

            barraTitulo.SincronizarEstado();
            AplicarDiseno();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (WindowState != FormWindowState.Normal) return;
            using Pen contorno = new Pen(NexusTheme.Mezclar(NexusTheme.Panel, NexusTheme.Cian, 0.6f), 1f);
            e.Graphics.DrawRectangle(contorno, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WmNcHitTest || WindowState != FormWindowState.Normal) return;

            long posicion = m.LParam.ToInt64();
            Point p = PointToClient(new Point((short)(posicion & 0xFFFF), (short)((posicion >> 16) & 0xFFFF)));

            const int agarre = MargenRedimension + 1;
            bool izquierda = p.X <= agarre, derecha = p.X >= ClientSize.Width - agarre;
            bool arriba = p.Y <= agarre, abajo = p.Y >= ClientSize.Height - agarre;

            int zona =
                arriba && izquierda ? 13 : arriba && derecha ? 14 :
                abajo && izquierda ? 16 : abajo && derecha ? 17 :
                izquierda ? 10 : derecha ? 11 : arriba ? 12 : abajo ? 15 : 0;

            if (zona != 0) m.Result = (IntPtr)zona;
        }
    }
}
