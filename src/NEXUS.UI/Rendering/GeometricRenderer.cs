using Nexus.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Nexus.UI.Rendering
{
    /// <summary>Datos de animación y contexto con los que se dibuja una casilla.</summary>
    public struct ContextoFigura
    {
        /// <summary>Fase de animación en radianes (crece de forma continua).</summary>
        public float Fase;
        /// <summary>0 = enemigo lejano, 1 = adyacente al cadete.</summary>
        public float Cercania;
        /// <summary>Tipo de anomalía ya identificado por el jugador; null si aún se desconoce.</summary>
        public Anomalia? AnomaliaIdentificada;
        /// <summary>True cuando el retorno al campamento está disponible en esa expedición.</summary>
        public bool RetornoActivo;
    }

    public enum EstadoSector
    {
        Vacio,
        Inestable,
        Extraido
    }

    /// <summary>
    /// Dibuja con GDI+ todas las entidades del mapa y del Atlas como figuras vectoriales.
    /// Los caracteres de <c>MapaLocal</c> siguen siendo solo el código interno de cada casilla.
    /// Pinceles y lápices se reutilizan entre fotogramas y se liberan en <see cref="Dispose"/>.
    /// </summary>
    public sealed class GeometricRenderer : IDisposable
    {
        private const int LimiteCache = 900;

        private readonly Dictionary<int, SolidBrush> pinceles = new Dictionary<int, SolidBrush>();
        private readonly Dictionary<(int, int), Pen> lapices = new Dictionary<(int, int), Pen>();
        private float escala = 1f; // 1 = casilla de unos 20 px

        private void AjustarEscala(float radio) => escala = Math.Clamp(radio / 10f, 0.8f, 2.4f);

        public static bool EsMuro(char c) => c == '█' || c == '▓' || c == '▒' || c == '░';

        // =====================================================================
        // RECURSOS GDI+ REUTILIZABLES
        // =====================================================================
        public SolidBrush Pincel(Color color)
        {
            color = Cuantizar(color);
            int clave = color.ToArgb();
            if (!pinceles.TryGetValue(clave, out SolidBrush b))
            {
                if (pinceles.Count >= LimiteCache) Vaciar(pinceles);
                b = new SolidBrush(color);
                pinceles[clave] = b;
            }
            return b;
        }

        public Pen Lapiz(Color color, float ancho = 1f)
        {
            color = Cuantizar(color);
            var clave = (color.ToArgb(), (int)Math.Round(ancho * 10));
            if (!lapices.TryGetValue(clave, out Pen p))
            {
                if (lapices.Count >= LimiteCache) Vaciar(lapices);
                p = new Pen(color, ancho) { LineJoin = LineJoin.Round };
                lapices[clave] = p;
            }
            return p;
        }

        /// <summary>Agrupa la transparencia en escalones para acotar el tamaño de la caché.</summary>
        private static Color Cuantizar(Color c)
        {
            int a = c.A >= 252 ? 255 : (c.A / 6) * 6;
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        private static void Vaciar<TClave, TRecurso>(Dictionary<TClave, TRecurso> cache) where TRecurso : IDisposable
        {
            foreach (TRecurso r in cache.Values) r.Dispose();
            cache.Clear();
        }

        /// <summary>Lápiz de las figuras: su grosor acompaña al tamaño de la casilla.</summary>
        private Pen Trazo(Color color, float ancho = 1f) => Lapiz(color, ancho * escala);

        public void Dispose()
        {
            Vaciar(pinceles);
            Vaciar(lapices);
        }

        // =====================================================================
        // GEOMETRÍA BÁSICA
        // =====================================================================
        private static PointF Polar(float cx, float cy, float radio, float grados)
        {
            double a = grados * Math.PI / 180.0;
            return new PointF(cx + (float)Math.Cos(a) * radio, cy + (float)Math.Sin(a) * radio);
        }

        private static PointF[] Regular(float cx, float cy, float radio, int lados, float inicio)
        {
            PointF[] p = new PointF[lados];
            for (int i = 0; i < lados; i++)
                p[i] = Polar(cx, cy, radio, inicio + 360f * i / lados);
            return p;
        }

        private static PointF[] Estrella(float cx, float cy, float exterior, float interior, int puntas, float inicio)
        {
            PointF[] p = new PointF[puntas * 2];
            for (int i = 0; i < p.Length; i++)
                p[i] = Polar(cx, cy, i % 2 == 0 ? exterior : interior, inicio + 180f * i / puntas);
            return p;
        }

        /// <summary>Convierte pares (x, y) en unidades de radio a puntos, girados el ángulo indicado.</summary>
        private static PointF[] Forma(float cx, float cy, float radio, float grados, params float[] coords)
        {
            double a = grados * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sen = (float)Math.Sin(a);
            PointF[] p = new PointF[coords.Length / 2];
            for (int i = 0; i < p.Length; i++)
            {
                float x = coords[i * 2] * radio, y = coords[i * 2 + 1] * radio;
                p[i] = new PointF(cx + x * cos - y * sen, cy + x * sen + y * cos);
            }
            return p;
        }

        private void Rellenar(Graphics g, PointF[] p, Color relleno, Color contorno, float ancho = 1.4f)
        {
            g.FillPolygon(Pincel(relleno), p);
            g.DrawPolygon(Trazo(contorno, ancho), p);
        }

        private void Halo(Graphics g, float cx, float cy, float radio, Color color, int alfa)
        {
            alfa = Math.Clamp(alfa, 0, 255);
            g.FillEllipse(Pincel(Color.FromArgb(alfa / 2, color)), cx - radio, cy - radio, radio * 2, radio * 2);
            float r = radio * 0.72f;
            g.FillEllipse(Pincel(Color.FromArgb(alfa / 2, color)), cx - r, cy - r, r * 2, r * 2);
        }

        private static float Onda(float fase, float multiplicador = 1f)
            => (float)((Math.Sin(fase * multiplicador) + 1.0) * 0.5);

        // =====================================================================
        // CASILLAS DEL MAPA
        // =====================================================================
        /// <summary>Dibuja el contenido de una casilla a partir de su código interno.</summary>
        public void DibujarCasilla(Graphics g, char codigo, RectangleF celda, in ContextoFigura ctx)
        {
            float cx = celda.X + celda.Width / 2f;
            float cy = celda.Y + celda.Height / 2f;
            float r = Math.Min(celda.Width, celda.Height) / 2f;
            AjustarEscala(r);

            switch (codigo)
            {
                case '·': g.FillRectangle(Pincel(Color.FromArgb(45, 55, 70)), cx - escala, cy - escala, 2 * escala, 2 * escala); break;
                case 'Ж': DibujarEnemigo(g, cx, cy, r, ctx); break;
                case '಄': DibujarAnomalia(g, cx, cy, r, ctx); break;
                case 'Φ': DibujarNucleo(g, cx, cy, r, ctx.Fase); break;
                case '▤': DibujarRestos(g, cx, cy, r); break;
                case '☗': DibujarBase(g, cx, cy, r, ctx); break;
                case '☖': DibujarCampamento(g, cx, cy, r, ctx); break;
                case '♡': DibujarSalud(g, cx, cy, r, ctx.Fase); break;
                case '?': DibujarEvento(g, cx, cy, r, ctx.Fase); break;
                default:
                    if (EsMuro(codigo)) DibujarMuro(g, codigo, celda);
                    break;
            }
        }

        private void DibujarMuro(Graphics g, char codigo, RectangleF c)
        {
            int tono = codigo == '█' ? 44 : (codigo == '▓' ? 35 : (codigo == '▒' ? 28 : 21));
            g.FillRectangle(Pincel(Color.FromArgb(tono, tono + 4, tono + 12)), c);

            // Facetas: la densidad del muro se lee por la cantidad de relieve.
            Color luz = Color.FromArgb(tono + 18, tono + 24, tono + 38);
            Color sombra = Color.FromArgb(Math.Max(0, tono - 12), Math.Max(0, tono - 10), tono);
            if (codigo == '█' || codigo == '▓')
            {
                g.FillPolygon(Pincel(luz), new[] { new PointF(c.Left, c.Top), new PointF(c.Right, c.Top), new PointF(c.Left, c.Bottom) });
                float bisel = Math.Min(c.Width, c.Height) * 0.14f;
                g.FillRectangle(Pincel(Color.FromArgb(tono, tono + 4, tono + 12)), c.X + bisel, c.Y + bisel, c.Width - bisel * 2, c.Height - bisel * 2);
                if (codigo == '█')
                    g.DrawLine(Trazo(sombra), c.Left + bisel + 1, c.Bottom - bisel - 2, c.Right - bisel - 2, c.Top + bisel + 1);
            }
            else
            {
                float cx = c.X + c.Width / 2f, cy = c.Y + c.Height / 2f;
                float r = Math.Min(c.Width, c.Height) * (codigo == '▒' ? 0.24f : 0.14f);
                g.FillPolygon(Pincel(luz), Regular(cx, cy, r, 4, -90));
            }
        }

        private void DibujarEnemigo(Graphics g, float cx, float cy, float r, in ContextoFigura ctx)
        {
            // El pulso se acelera y crece a medida que el cadete se aproxima.
            float cerca = ctx.Cercania;
            float pulso = Onda(ctx.Fase) * (1f - cerca) + Onda(ctx.Fase, 3f) * cerca;
            float radio = r * (0.92f + 0.14f * pulso * (0.4f + cerca));

            Halo(g, cx, cy, r * (1.15f + 0.35f * pulso * cerca), NexusTheme.Rojo, 45 + (int)(pulso * (50 + 90 * cerca)));

            float giro = (float)Math.Sin(ctx.Fase) * 14f;
            Rellenar(g, Estrella(cx, cy, radio, radio * 0.46f, 6, -90 + giro),
                Color.FromArgb(120, 10, 25), NexusTheme.Mezclar(NexusTheme.Rojo, Color.White, pulso * 0.45f));

            // Núcleo: triángulo invertido.
            g.FillPolygon(Pincel(Color.FromArgb(255, 215, 90)), Regular(cx, cy + r * 0.05f, r * 0.36f, 3, 90));

            if (cerca > 0.65f)
            {
                float angulo = ctx.Fase * 57.2958f;
                float a = r * 1.25f;
                for (int i = 0; i < 4; i++)
                    g.DrawArc(Trazo(Color.FromArgb(120 + (int)(pulso * 130), NexusTheme.Rojo), 1.6f), cx - a, cy - a, a * 2, a * 2, angulo + i * 90, 35);
            }
        }

        private void DibujarAnomalia(Graphics g, float cx, float cy, float r, in ContextoFigura ctx)
        {
            Color acento = ctx.AnomaliaIdentificada.HasValue
                ? NexusTheme.ColorAnomalia(ctx.AnomaliaIdentificada.Value)
                : NexusTheme.Magenta;
            float pulso = Onda(ctx.Fase);
            float angulo = ctx.Fase * 57.2958f;

            Halo(g, cx, cy, r * (1.2f + 0.2f * pulso), acento, 55 + (int)(pulso * 90));

            // Anillos fracturados que giran en sentidos opuestos.
            float a = r * 1.02f;
            for (int i = 0; i < 3; i++)
                g.DrawArc(Trazo(acento, 1.6f), cx - a, cy - a, a * 2, a * 2, angulo + i * 120, 70);

            // Hexágono distorsionado.
            PointF[] hex = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                float deformacion = 0.62f + 0.14f * (float)Math.Sin(ctx.Fase * 2 + i * 2.1f);
                hex[i] = Polar(cx, cy, r * deformacion, -angulo * 0.5f + i * 60);
            }
            Rellenar(g, hex, NexusTheme.Mezclar(Color.Black, acento, 0.30f), acento, 1.3f);

            DibujarMarcaAnomalia(g, cx, cy, r, ctx.AnomaliaIdentificada);
        }

        /// <summary>Marca interior que distingue el tipo sin depender solo del color.</summary>
        private void DibujarMarcaAnomalia(Graphics g, float cx, float cy, float r, Anomalia? tipo)
        {
            Pen blanco = Trazo(Color.White, 1.4f);
            float s = r * 0.30f;

            switch (tipo)
            {
                case Anomalia.Tiempo: // Manecillas
                    g.DrawLine(blanco, cx, cy, cx, cy - s * 1.3f);
                    g.DrawLine(blanco, cx, cy, cx + s, cy);
                    break;
                case Anomalia.Espacio: // Cuadrado
                    g.DrawRectangle(blanco, cx - s * 0.8f, cy - s * 0.8f, s * 1.6f, s * 1.6f);
                    break;
                case Anomalia.Mente: // Ojo
                    g.DrawEllipse(blanco, cx - s * 1.2f, cy - s * 0.7f, s * 2.4f, s * 1.4f);
                    g.FillEllipse(Pincel(Color.White), cx - 1.3f * escala, cy - 1.3f * escala, 2.6f * escala, 2.6f * escala);
                    break;
                case Anomalia.Silencio: // Barra de silencio
                    g.DrawLine(Trazo(Color.White, 2.4f), cx - s, cy, cx + s, cy);
                    break;
                default: // Sin identificar: fractura
                    g.DrawLines(blanco, new[]
                    {
                        new PointF(cx - s * 0.5f, cy - s * 1.3f), new PointF(cx + s * 0.4f, cy - s * 0.2f),
                        new PointF(cx - s * 0.4f, cy + s * 0.3f), new PointF(cx + s * 0.5f, cy + s * 1.3f)
                    });
                    break;
            }
        }

        private void DibujarNucleo(Graphics g, float cx, float cy, float r, float fase)
        {
            float pulso = Onda(fase);
            Halo(g, cx, cy, r * (1.15f + 0.3f * pulso), NexusTheme.Verde, 50 + (int)(pulso * 100));
            Rellenar(g, Regular(cx, cy, r * 0.80f, 8, 22.5f), Color.FromArgb(8, 70, 52), NexusTheme.Verde, 1.5f);
            float n = r * (0.40f + 0.12f * pulso);
            g.FillPolygon(Pincel(Color.FromArgb(200, 255, 225)), Forma(cx, cy, n, 0, 0f, -1.15f, 0.75f, 0f, 0f, 1.15f, -0.75f, 0f));
        }

        private void DibujarRestos(Graphics g, float cx, float cy, float r)
        {
            // Engranaje de ocho dientes con bisel.
            const int dientes = 8;
            PointF[] p = new PointF[dientes * 4];
            for (int i = 0; i < dientes; i++)
            {
                float a = i * 360f / dientes;
                p[i * 4] = Polar(cx, cy, r * 0.60f, a - 16);
                p[i * 4 + 1] = Polar(cx, cy, r * 0.86f, a - 9);
                p[i * 4 + 2] = Polar(cx, cy, r * 0.86f, a + 9);
                p[i * 4 + 3] = Polar(cx, cy, r * 0.60f, a + 16);
            }
            Rellenar(g, p, Color.FromArgb(150, 85, 15), NexusTheme.Naranja, 1.2f);
            g.DrawArc(Trazo(Color.FromArgb(255, 220, 150), 1.4f), cx - r * 0.46f, cy - r * 0.46f, r * 0.92f, r * 0.92f, 170, 130);
            g.FillEllipse(Pincel(NexusTheme.Fondo), cx - r * 0.24f, cy - r * 0.24f, r * 0.48f, r * 0.48f);
            g.DrawEllipse(Trazo(NexusTheme.Naranja), cx - r * 0.24f, cy - r * 0.24f, r * 0.48f, r * 0.48f);

            // Remaches.
            for (int i = 0; i < 4; i++)
            {
                PointF q = Polar(cx, cy, r * 0.43f, 45 + i * 90);
                g.FillEllipse(Pincel(Color.FromArgb(255, 220, 150)), q.X - escala, q.Y - escala, 2 * escala, 2 * escala);
            }
        }

        private void DibujarBase(Graphics g, float cx, float cy, float r, in ContextoFigura ctx)
        {
            float pulso = Onda(ctx.Fase);
            if (ctx.RetornoActivo)
                Halo(g, cx, cy, r * (1.35f + 0.3f * pulso), NexusTheme.Cian, 60 + (int)(pulso * 90));

            // Fortaleza: cuadrado con cuatro bastiones.
            PointF[] muralla = Forma(cx, cy, r, 0,
                -.95f, -.95f, -.45f, -.95f, -.35f, -.65f, .35f, -.65f, .45f, -.95f, .95f, -.95f,
                .95f, -.45f, .65f, -.35f, .65f, .35f, .95f, .45f, .95f, .95f, .45f, .95f,
                .35f, .65f, -.35f, .65f, -.45f, .95f, -.95f, .95f, -.95f, .45f, -.65f, .35f,
                -.65f, -.35f, -.95f, -.45f);
            Rellenar(g, muralla, Color.FromArgb(5, 70, 95), NexusTheme.Cian, 1.4f);
            Rellenar(g, Regular(cx, cy, r * 0.40f, 4, -90), NexusTheme.Cian, Color.White, 1f);
        }

        private void DibujarCampamento(Graphics g, float cx, float cy, float r, in ContextoFigura ctx)
        {
            float pulso = Onda(ctx.Fase);
            if (ctx.RetornoActivo)
                Halo(g, cx, cy, r * (1.3f + 0.3f * pulso), NexusTheme.Oro, 50 + (int)(pulso * 90));

            // Tienda táctica.
            Rellenar(g, Forma(cx, cy, r, 0, 0f, -.35f, .95f, .80f, -.95f, .80f), Color.FromArgb(105, 78, 8), NexusTheme.Oro, 1.5f);
            g.FillPolygon(Pincel(NexusTheme.Fondo), Forma(cx, cy, r, 0, 0f, .15f, .34f, .78f, -.34f, .78f));

            // Baliza.
            g.DrawLine(Trazo(NexusTheme.Oro, 1.4f), cx, cy - r * 0.35f, cx, cy - r * 0.75f);
            float punto = r * (0.16f + (ctx.RetornoActivo ? 0.08f * pulso : 0f));
            g.FillEllipse(Pincel(Color.FromArgb(255, 245, 190)), cx - punto, cy - r * 0.80f - punto, punto * 2, punto * 2);
            if (ctx.RetornoActivo)
            {
                float a = r * 0.55f;
                Pen onda = Trazo(Color.FromArgb(90 + (int)(pulso * 150), NexusTheme.Oro), 1.2f);
                g.DrawArc(onda, cx - a, cy - r * 0.80f - a, a * 2, a * 2, -35, 70);
                g.DrawArc(onda, cx - a, cy - r * 0.80f - a, a * 2, a * 2, 145, 70);
            }
        }

        private void DibujarSalud(Graphics g, float cx, float cy, float r, float fase)
        {
            float escala = r * (0.84f + 0.08f * Onda(fase, 2f));
            Halo(g, cx, cy, r, NexusTheme.Carmesi, 45);
            PointF[] cruz = Forma(cx, cy, escala, 0,
                -.30f, -.95f, .30f, -.95f, .30f, -.30f, .95f, -.30f, .95f, .30f, .30f, .30f,
                .30f, .95f, -.30f, .95f, -.30f, .30f, -.95f, .30f, -.95f, -.30f, -.30f, -.30f);
            Rellenar(g, cruz, NexusTheme.Carmesi, Color.FromArgb(255, 180, 205), 1.1f);
            g.FillPolygon(Pincel(Color.White), Regular(cx, cy, escala * 0.28f, 4, -90));
        }

        private void DibujarEvento(Graphics g, float cx, float cy, float r, float fase)
        {
            float pulso = Onda(fase);
            Rellenar(g, Regular(cx, cy, r * (0.90f + 0.06f * pulso), 4, -90), Color.FromArgb(46, 54, 76),
                NexusTheme.Mezclar(Color.FromArgb(180, 190, 215), Color.White, pulso), 1.4f);

            // Signo de interrogación trazado.
            float s = r * 0.25f;
            Pen trazo = Trazo(Color.White, 1.8f);
            g.DrawArc(trazo, cx - s, cy - s * 1.9f, s * 2, s * 1.8f, 180, 260);
            g.DrawLine(trazo, cx + s * 0.05f, cy - s * 0.15f, cx, cy + s * 0.55f);
            g.FillEllipse(Pincel(Color.White), cx - 1.4f * escala, cy + s * 1.15f, 2.8f * escala, 2.8f * escala);
        }

        // =====================================================================
        // CADETE
        // =====================================================================
        /// <param name="angulo">Orientación en grados (0 = arriba, sentido horario).</param>
        public void DibujarJugador(Graphics g, RectangleF celda, float angulo, float fase, bool enExpedicion)
        {
            float cx = celda.X + celda.Width / 2f;
            float cy = celda.Y + celda.Height / 2f;
            float r = Math.Min(celda.Width, celda.Height) / 2f;
            float pulso = Onda(fase);
            AjustarEscala(r);

            Color principal = enExpedicion ? NexusTheme.Verde : NexusTheme.Cian;
            Color cuerpo = enExpedicion ? Color.FromArgb(0, 120, 74) : Color.FromArgb(0, 84, 120);

            Halo(g, cx, cy, r * (1.35f + 0.28f * pulso), principal, 60 + (int)(pulso * 80));

            // Punta de flecha hexagonal orientada según el último movimiento.
            PointF[] casco = Forma(cx, cy, r, angulo,
                0f, -1.12f, .82f, -.22f, .74f, .82f, 0f, .46f, -.74f, .82f, -.82f, -.22f);
            Rellenar(g, casco, cuerpo, principal, 1.8f);

            PointF centro = Polar(cx, cy, r * 0.12f, angulo - 90);
            float n = r * (0.24f + 0.06f * pulso);
            g.FillEllipse(Pincel(Color.White), centro.X - n, centro.Y - n, n * 2, n * 2);
        }

        /// <summary>Marco giratorio alrededor del cadete cuando puede volver al campamento.</summary>
        public void DibujarMarcoRetorno(Graphics g, RectangleF celda, float fase)
        {
            float cx = celda.X + celda.Width / 2f;
            float cy = celda.Y + celda.Height / 2f;
            float r = Math.Min(celda.Width, celda.Height) * (0.95f + 0.12f * Onda(fase, 2f));
            float angulo = fase * 57.2958f * 0.5f;
            AjustarEscala(Math.Min(celda.Width, celda.Height) / 2f);
            Pen marco = Trazo(NexusTheme.Verde, 2f);

            for (int i = 0; i < 4; i++)
            {
                float a = angulo + i * 90;
                PointF esquina = Polar(cx, cy, r, a);
                PointF izquierda = Polar(cx, cy, r, a - 32);
                PointF derecha = Polar(cx, cy, r, a + 32);
                g.DrawLines(marco, new[] { izquierda, esquina, derecha });
            }
        }

        // =====================================================================
        // ATLAS DE REALIDADES
        // =====================================================================
        public void DibujarSector(Graphics g, RectangleF celda, EstadoSector estado, Color cuadrante)
        {
            float cx = celda.X + celda.Width / 2f;
            float cy = celda.Y + celda.Height / 2f;
            float r = Math.Min(celda.Width, celda.Height) / 2f;
            AjustarEscala(r);

            g.FillRectangle(Pincel(Color.FromArgb(24, cuadrante)), celda.X + 1, celda.Y + 1, celda.Width - 2, celda.Height - 2);

            switch (estado)
            {
                case EstadoSector.Vacio:
                    g.DrawPolygon(Lapiz(Color.FromArgb(150, cuadrante), 1.2f), Regular(cx, cy, r * 0.62f, 6, 0));
                    break;

                case EstadoSector.Inestable:
                    PointF[] rombo = Forma(cx, cy, r, 0, 0f, -.92f, 1.15f, 0f, 0f, .92f, -1.15f, 0f);
                    Rellenar(g, rombo, Color.FromArgb(75, 82, 100), Color.FromArgb(200, 210, 230), 1.2f);
                    g.DrawLine(Lapiz(Color.White, 1.5f), cx - r * 0.35f, cy + r * 0.30f, cx + r * 0.05f, cy - r * 0.05f);
                    g.DrawLine(Lapiz(Color.White, 1.5f), cx + r * 0.05f, cy - r * 0.05f, cx + r * 0.35f, cy - r * 0.35f);
                    break;

                case EstadoSector.Extraido:
                    Halo(g, cx, cy, r * 1.15f, cuadrante, 110);
                    Rellenar(g, Regular(cx, cy, r * 0.94f, 6, 0), NexusTheme.Mezclar(Color.Black, cuadrante, 0.7f), Color.White, 1.3f);
                    g.FillPolygon(Pincel(Color.White), Estrella(cx, cy, r * 0.62f, r * 0.26f, 5, -90));
                    break;
            }
        }
    }
}
