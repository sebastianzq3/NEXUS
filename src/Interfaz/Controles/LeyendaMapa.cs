using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Interfaz.Graficos;

namespace Interfaz.Controles
{
    /// <summary>Leyenda del mapa dibujada con las mismas figuras geométricas que el tablero.</summary>
    public class LeyendaMapa : Control
    {
        private const char CodigoCadete = '@';

        private static readonly (char Codigo, string Nombre)[] Elementos =
        {
            (CodigoCadete, "Cadete"), ('☗', "Base"), ('☖', "Campamento"), ('಄', "Anomalía"), ('▤', "Restos"),
            ('Ж', "Enemigo"), ('Φ', "Energía"), ('♡', "Salud"), ('?', "Evento"), ('▓', "Vacío cuántico")
        };

        private readonly RenderizadorGeometrico renderizador = new RenderizadorGeometrico();

        public LeyendaMapa()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? NexusTheme.Fondo);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            const int columnas = 5;
            float anchoColumna = (float)Width / columnas;
            ContextoFigura ctx = new ContextoFigura { Fase = 1.2f };

            for (int i = 0; i < Elementos.Length; i++)
            {
                float x = (i % columnas) * anchoColumna;
                float y = (i / columnas) * 21f;
                RectangleF celda = new RectangleF(x + 3, y + 1, 18, 18);

                if (Elementos[i].Codigo == CodigoCadete)
                    renderizador.DibujarJugador(g, new RectangleF(celda.X + 1, celda.Y + 1, 16, 16), 0f, 1.2f, true);
                else
                    renderizador.DibujarCasilla(g, Elementos[i].Codigo, celda, ctx);

                TextRenderer.DrawText(g, Elementos[i].Nombre, NexusTheme.Fuente(9f),
                    new Rectangle((int)x + 27, (int)y, (int)anchoColumna - 28, 20), Color.FromArgb(170, 185, 200),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            TextRenderer.DrawText(g,
                "MOVER: W A S D / Flechas / Clic adyacente (3 pasos = -1 E)  |  ESPACIO: volver desde Base o Campamento",
                NexusTheme.Fuente(8.5f), new Rectangle(0, 43, Width, Height - 43), NexusTheme.TextoTenue,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) renderizador.Dispose();
            base.Dispose(disposing);
        }
    }
}
