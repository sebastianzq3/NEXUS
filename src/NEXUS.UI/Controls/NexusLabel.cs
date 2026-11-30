using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Etiqueta que reduce su fuente solo cuando el texto no cabe, para que nunca
    /// aparezca recortada al cambiar el tamaño de la ventana.
    /// </summary>
    public class NexusLabel : Label
    {
        public NexusLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (SolidBrush fondo = new SolidBrush(BackColor))
                e.Graphics.FillRectangle(fondo, ClientRectangle);

            TextFormatFlags banderas = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            banderas |= TextAlign switch
            {
                ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
                ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => TextFormatFlags.Right,
                _ => TextFormatFlags.Left
            };
            banderas |= TextAlign switch
            {
                ContentAlignment.MiddleLeft or ContentAlignment.MiddleCenter or ContentAlignment.MiddleRight => TextFormatFlags.VerticalCenter,
                ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => TextFormatFlags.Bottom,
                _ => TextFormatFlags.Top
            };

            Font fuente = NexusTheme.FuenteAjustada(e.Graphics, Text, Font, ClientSize);
            TextRenderer.DrawText(e.Graphics, Text, fuente, ClientRectangle, ForeColor, banderas);
        }
    }
}
