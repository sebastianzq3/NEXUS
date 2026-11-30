using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Interfaz.Audio;
using Interfaz.Graficos;

namespace Interfaz.Controles
{
    /// <summary>Selector excluyente con indicador hexagonal.</summary>
    public class NexusRadio : RadioButton
    {
        private bool encima;

        public NexusRadio()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs eventargs)
        {
            base.OnMouseEnter(eventargs);
            encima = true;
            NexusAudioService.Actual.Reproducir(SonidoNexus.Hover);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs eventargs)
        {
            base.OnMouseLeave(eventargs);
            encima = false;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            NexusAudioService.Actual.Reproducir(SonidoNexus.Clic);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            using (SolidBrush fondo = new SolidBrush(Parent?.BackColor ?? NexusTheme.Fondo))
                g.FillRectangle(fondo, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Checked || encima)
            {
                using GraphicsPath marco = NexusTheme.Biselado(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 7);
                using SolidBrush relleno = new SolidBrush(Color.FromArgb(Checked ? 38 : 20, ForeColor));
                using Pen contorno = new Pen(Color.FromArgb(Checked ? 170 : 90, ForeColor), 1f);
                g.FillPath(relleno, marco);
                g.DrawPath(contorno, marco);
            }

            float cx = 12f, cy = Height / 2f;
            using (Pen hex = new Pen(ForeColor, 1.6f))
                g.DrawPolygon(hex, Hexagono(cx, cy, 7.5f));
            if (Checked)
            {
                using SolidBrush nucleo = new SolidBrush(ForeColor);
                g.FillPolygon(nucleo, Hexagono(cx, cy, 4f));
            }

            TextRenderer.DrawText(g, Text, Font, new Rectangle(24, 0, Width - 25, Height), ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                using Pen foco = new Pen(Color.White, 1f) { DashStyle = DashStyle.Dot };
                g.DrawRectangle(foco, 2, 2, Width - 5, Height - 5);
            }
        }

        private static PointF[] Hexagono(float cx, float cy, float r)
        {
            PointF[] p = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                double a = Math.PI / 3 * i - Math.PI / 2;
                p[i] = new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
            }
            return p;
        }
    }
}
