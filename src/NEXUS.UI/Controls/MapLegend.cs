using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Leyenda del mapa dibujada con las mismas figuras geométricas que el tablero.
    /// Reparte los elementos en tantas columnas como permita su ancho.
    /// </summary>
    public class MapLegend : Control
    {
        private const char CodigoCadete = '@';
        private const string Controles =
            "MOVER: W A S D / Flechas / Clic adyacente (3 pasos = -1 E)  |  ESPACIO: volver desde Base o Campamento";

        private static readonly (char Codigo, string Nombre)[] Elementos =
        {
            (CodigoCadete, "Cadete"), ('☗', "Base"), ('☖', "Campamento"), ('಄', "Anomalía"), ('▤', "Restos"),
            ('Ж', "Enemigo"), ('Φ', "Energía"), ('♡', "Salud"), ('?', "Evento"), ('▓', "Vacío cuántico")
        };

        private readonly GeometricRenderer renderizador = new GeometricRenderer();
        private float escala = 1f;

        public MapLegend()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float Escala
        {
            get => escala;
            set { escala = value; Invalidate(); }
        }

        private int AltoFila => (int)Math.Round(22 * escala);

        private int Columnas(int ancho) => Math.Clamp(ancho / (int)(150 * escala), 3, Elementos.Length);

        private int Filas(int ancho) => (Elementos.Length + Columnas(ancho) - 1) / Columnas(ancho);

        private Size MedirControles(int ancho)
            => TextRenderer.MeasureText(Controles, NexusTheme.Escalada(8.5f, escala), new Size(ancho, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

        /// <summary>Altura necesaria para mostrar toda la leyenda con el ancho indicado.</summary>
        public int AlturaPara(int ancho) => Filas(ancho) * AltoFila + MedirControles(ancho).Height + 4;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? NexusTheme.Fondo);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int columnas = Columnas(Width);
            float anchoColumna = (float)Width / columnas;
            int lado = AltoFila - 3;
            ContextoFigura ctx = new ContextoFigura { Fase = 1.2f };

            for (int i = 0; i < Elementos.Length; i++)
            {
                float x = (i % columnas) * anchoColumna;
                float y = (i / columnas) * AltoFila;
                RectangleF celda = new RectangleF(x + 3, y + 1, lado, lado);

                if (Elementos[i].Codigo == CodigoCadete)
                    renderizador.DibujarJugador(g, new RectangleF(celda.X + 1, celda.Y + 1, lado - 2, lado - 2), 0f, 1.2f, true);
                else
                    renderizador.DibujarCasilla(g, Elementos[i].Codigo, celda, ctx);

                Rectangle texto = new Rectangle((int)x + lado + 9, (int)y, (int)anchoColumna - lado - 10, AltoFila);
                TextRenderer.DrawText(g, Elementos[i].Nombre,
                    NexusTheme.FuenteAjustada(g, Elementos[i].Nombre, NexusTheme.Escalada(9f, escala), texto.Size), texto,
                    Color.FromArgb(170, 185, 200),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            int arriba = Filas(Width) * AltoFila + 2;
            TextRenderer.DrawText(g, Controles, NexusTheme.Escalada(8.5f, escala),
                new Rectangle(0, arriba, Width, Height - arriba), NexusTheme.TextoTenue,
                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) renderizador.Dispose();
            base.Dispose(disposing);
        }
    }
}
