using Nexus.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Nexus.UI.Rendering
{
    /// <summary>
    /// Paleta, tipografías y utilidades de color compartidas por toda la interfaz táctica.
    /// </summary>
    public static class NexusTheme
    {
        public static readonly Color Fondo = Color.FromArgb(10, 12, 18);
        public static readonly Color Panel = Color.FromArgb(20, 24, 34);
        public static readonly Color PanelElevado = Color.FromArgb(30, 36, 48);
        public static readonly Color Texto = Color.FromArgb(220, 230, 240);
        public static readonly Color TextoTenue = Color.FromArgb(140, 165, 195);
        public static readonly Color TextoInactivo = Color.FromArgb(100, 110, 125);
        public static readonly Color Inactivo = Color.FromArgb(24, 28, 38);
        public static readonly Color BordeInactivo = Color.FromArgb(50, 58, 72);

        public static readonly Color Cian = Color.FromArgb(0, 229, 255);
        public static readonly Color Verde = Color.FromArgb(0, 255, 140);
        public static readonly Color Magenta = Color.FromArgb(213, 0, 249);
        public static readonly Color Oro = Color.FromArgb(255, 200, 40);
        public static readonly Color Naranja = Color.FromArgb(255, 145, 30);
        public static readonly Color Rojo = Color.FromArgb(255, 45, 65);
        public static readonly Color Carmesi = Color.FromArgb(235, 40, 100);

        private static readonly Dictionary<(float, FontStyle), Font> fuentes = new Dictionary<(float, FontStyle), Font>();

        /// <summary>
        /// Fuente monoespaciada compartida. Vive durante toda la aplicación: no la liberes.
        /// </summary>
        public static Font Fuente(float tamano, FontStyle estilo = FontStyle.Regular)
        {
            if (!fuentes.TryGetValue((tamano, estilo), out Font f))
            {
                f = new Font("Consolas", tamano, estilo);
                fuentes[(tamano, estilo)] = f;
            }
            return f;
        }

        /// <summary>Fuente escalada, redondeada a cuartos de punto para reutilizarla.</summary>
        public static Font Escalada(float tamanoBase, float escala, FontStyle estilo = FontStyle.Regular)
            => Fuente((float)Math.Round(tamanoBase * escala * 4f) / 4f, estilo);

        /// <summary>
        /// Devuelve la fuente indicada, o una menor si el texto no cabe en el área (mínimo 7 pt).
        /// </summary>
        public static Font FuenteAjustada(IDeviceContext g, string texto, Font deseada, Size area)
        {
            float tamano = deseada.Size;
            Font fuente = deseada;
            while (tamano > 7f)
            {
                Size m = System.Windows.Forms.TextRenderer.MeasureText(g, texto, fuente, new Size(area.Width, int.MaxValue),
                    System.Windows.Forms.TextFormatFlags.WordBreak | System.Windows.Forms.TextFormatFlags.NoPrefix);
                if (m.Width <= area.Width && m.Height <= area.Height) break;
                tamano -= 0.5f;
                fuente = Fuente(tamano, deseada.Style);
            }
            return fuente;
        }

        /// <summary>Color de acento de cada anomalía (el mismo de los cuadrantes del Atlas).</summary>
        public static Color ColorAnomalia(Anomalia anomalia) => anomalia switch
        {
            Anomalia.Tiempo => Color.FromArgb(180, 255, 55), // Lima: se distingue de energía y cadete
            Anomalia.Espacio => Color.FromArgb(45, 150, 255),
            Anomalia.Mente => Oro,
            _ => Color.FromArgb(200, 208, 230) // Silencio
        };

        public static Color Mezclar(Color a, Color b, float proporcionB)
        {
            float t = Math.Clamp(proporcionB, 0f, 1f);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        /// <summary>Rectángulo biselado (esquinas superior izquierda e inferior derecha cortadas).</summary>
        public static GraphicsPath Biselado(RectangleF r, float corte)
        {
            float c = Math.Min(corte, Math.Min(r.Width, r.Height) / 2f);
            float s = c * 0.35f; // Corte leve en las otras dos esquinas.
            GraphicsPath ruta = new GraphicsPath();
            ruta.AddPolygon(new[]
            {
                new PointF(r.Left + c, r.Top),
                new PointF(r.Right - s, r.Top),
                new PointF(r.Right, r.Top + s),
                new PointF(r.Right, r.Bottom - c),
                new PointF(r.Right - c, r.Bottom),
                new PointF(r.Left + s, r.Bottom),
                new PointF(r.Left, r.Bottom - s),
                new PointF(r.Left, r.Top + c)
            });
            return ruta;
        }
    }
}
