using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Nexus.UI.Audio;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    public enum IconoBoton
    {
        Ninguno,
        Rayo,
        Engranaje,
        Sincronizar,
        Reproducir,
        Cruz,
        Altavoz,
        AltavozMudo,
        Minimizar,
        Maximizar,
        Restaurar
    }

    /// <summary>Resultado fijo que se muestra aunque el botón esté deshabilitado (trivia).</summary>
    public enum EstadoResultado
    {
        Ninguno,
        Correcto,
        Incorrecto
    }

    /// <summary>
    /// Botón táctico pintado con GDI+: estados Normal, Hover, Pulsado, Deshabilitado y Destacado,
    /// con transición suave y efectos de sonido. Conserva el comportamiento de <see cref="Button"/>.
    /// </summary>
    public class NexusButton : Button
    {
        // Un único temporizador anima todos los botones que lo necesitan y se detiene al terminar.
        private static readonly List<NexusButton> animados = new List<NexusButton>();
        private static Timer reloj;

        private Color colorBase = Color.FromArgb(0, 120, 160);
        private bool destacado;
        private EstadoResultado resultado = EstadoResultado.Ninguno;
        private IconoBoton icono = IconoBoton.Ninguno;
        private bool encima;
        private bool pulsado;
        private float transicion;
        private float fase;

        // Caché del tamaño de fuente que permite mostrar el texto sin recortes.
        private (string Texto, Size Area, float Base) claveAjuste;
        private float tamanoAjustado;

        public NexusButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            ForeColor = Color.White;
        }

        /// <summary>Color de acento del botón.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color ColorBase
        {
            get => colorBase;
            set { if (colorBase != value) { colorBase = value; Invalidate(); } }
        }

        /// <summary>Resalta con un pulso una acción disponible importante.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Destacado
        {
            get => destacado;
            set
            {
                if (destacado == value) return;
                destacado = value;
                Animar();
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public EstadoResultado Resultado
        {
            get => resultado;
            set { resultado = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IconoBoton Icono
        {
            get => icono;
            set { icono = value; Invalidate(); }
        }

        /// <summary>Sonido al pulsar. Usa null si la acción ya tiene su propio efecto.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public NexusSound? SonidoClic { get; set; } = NexusSound.Click;

        /// <summary>
        /// Si es false el botón no toma el foco del teclado, de modo que las flechas
        /// sigan moviendo al cadete en el mapa.
        /// </summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Enfocable
        {
            get => GetStyle(ControlStyles.Selectable);
            set => SetStyle(ControlStyles.Selectable, value);
        }

        protected override void OnClick(EventArgs e)
        {
            if (SonidoClic.HasValue)
                NexusAudioService.Actual.Reproducir(SonidoClic.Value);
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            encima = true;
            if (Enabled) NexusAudioService.Actual.Reproducir(NexusSound.Hover);
            Animar();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            encima = false;
            pulsado = false;
            Animar();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left) { pulsado = true; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            pulsado = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnKeyDown(KeyEventArgs kevent)
        {
            if (kevent.KeyCode == Keys.Space) { pulsado = true; Invalidate(); }
            base.OnKeyDown(kevent);
        }

        protected override void OnKeyUp(KeyEventArgs kevent)
        {
            if (kevent.KeyCode == Keys.Space) { pulsado = false; Invalidate(); }
            base.OnKeyUp(kevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            pulsado = false;
            // Windows no avisa MouseLeave en controles deshabilitados: se recalcula aquí.
            encima = Enabled && IsHandleCreated && ClientRectangle.Contains(PointToClient(MousePosition));
            if (!Enabled) transicion = 0f;
            Animar();
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) { encima = false; pulsado = false; transicion = 0f; }
            else Animar();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) animados.Remove(this);
            base.Dispose(disposing);
        }

        private void Animar()
        {
            if (IsDisposed) return;
            if (!animados.Contains(this)) animados.Add(this);
            if (reloj == null)
            {
                reloj = new Timer { Interval = 30 };
                reloj.Tick += (s, e) =>
                {
                    for (int i = animados.Count - 1; i >= 0; i--)
                    {
                        if (i < animados.Count && !animados[i].Avanzar())
                            animados.RemoveAt(i);
                    }
                    if (animados.Count == 0) reloj.Stop();
                };
            }
            reloj.Start();
        }

        /// <returns>true si el botón necesita seguir animándose.</returns>
        private bool Avanzar()
        {
            if (IsDisposed) return false;

            float objetivo = encima && Enabled ? 1f : 0f;
            float anterior = transicion;
            transicion = objetivo > transicion
                ? Math.Min(objetivo, transicion + 0.18f)
                : Math.Max(objetivo, transicion - 0.12f);

            bool pulsa = destacado && Enabled && Visible;
            if (pulsa) fase += 0.14f;

            if (pulsa || anterior != transicion) Invalidate();
            return pulsa || transicion != objetivo;
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            using (SolidBrush fondo = new SolidBrush(Parent?.BackColor ?? NexusTheme.Fondo))
                g.FillRectangle(fondo, ClientRectangle);

            if (Width < 6 || Height < 6) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float pulso = destacado && Enabled ? (float)((Math.Sin(fase) + 1.0) * 0.5) : 0f;
            Color relleno, borde, texto;
            float grosor = 1.2f;

            if (resultado != EstadoResultado.Ninguno)
            {
                relleno = resultado == EstadoResultado.Correcto ? Color.FromArgb(20, 150, 80) : Color.FromArgb(175, 40, 45);
                borde = resultado == EstadoResultado.Correcto ? NexusTheme.Verde : NexusTheme.Rojo;
                texto = Color.White;
                grosor = 2f;
            }
            else if (!Enabled)
            {
                relleno = NexusTheme.Inactivo;
                borde = NexusTheme.BordeInactivo;
                texto = NexusTheme.TextoInactivo;
            }
            else
            {
                float intensidad = pulsado ? 0.85f : (destacado ? 0.55f + 0.25f * pulso : 0.38f) + 0.30f * transicion;
                relleno = NexusTheme.Mezclar(NexusTheme.Panel, colorBase, intensidad);
                borde = NexusTheme.Mezclar(colorBase, Color.White, 0.22f + 0.45f * Math.Max(transicion, pulso));
                texto = ForeColor;
                if (destacado) grosor = 2f;
            }

            RectangleF area = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
            float corte = Math.Min(9f, Height * 0.28f);

            using (GraphicsPath forma = NexusTheme.Biselado(area, corte))
            {
                using (LinearGradientBrush degradado = new LinearGradientBrush(
                    new RectangleF(0, 0, Width, Height + 1),
                    NexusTheme.Mezclar(relleno, Color.White, pulsado ? 0f : 0.09f),
                    NexusTheme.Mezclar(relleno, Color.Black, pulsado ? 0.05f : 0.28f),
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(degradado, forma);
                }

                // Halo exterior en hover o destacado.
                float brillo = Enabled ? Math.Max(transicion, pulso) : 0f;
                if (brillo > 0.02f)
                {
                    using Pen halo = new Pen(Color.FromArgb((int)(70 * brillo), borde), 3.5f);
                    g.DrawPath(halo, forma);
                }

                using Pen contorno = new Pen(borde, grosor);
                g.DrawPath(contorno, forma);
            }

            // Barra de acento lateral y muescas técnicas.
            using (SolidBrush acento = new SolidBrush(Enabled || resultado != EstadoResultado.Ninguno ? borde : NexusTheme.BordeInactivo))
            {
                float alto = (Height - corte * 2) * (0.55f + 0.45f * transicion);
                // En botones estrechos (iconos, -/+) la barra taparía el contenido.
                if (alto > 2 && Width >= 46) g.FillRectangle(acento, 4.5f, (Height - alto) / 2f, 2.5f, alto);
                if (destacado && Enabled)
                {
                    g.FillRectangle(acento, Width - 14, 4, 8, 2);
                    g.FillRectangle(acento, 12, Height - 6, 8, 2);
                }
            }

            if (Focused && ShowFocusCues)
            {
                using Pen foco = new Pen(Color.White, 1f) { DashStyle = DashStyle.Dot };
                g.DrawRectangle(foco, 9, 4, Width - 19, Height - 9);
            }

            PintarContenido(g, texto);
        }

        private void PintarContenido(Graphics g, Color colorTexto)
        {
            int desplazamiento = pulsado ? 1 : 0;
            // Los botones estrechos (−/+) aprovechan todo su ancho: no llevan barra lateral.
            Rectangle area = Width < 46
                ? new Rectangle(1, 1, Width - 2, Height - 2)
                : Rectangle.FromLTRB(
                    10 + Padding.Left, 2 + Padding.Top,
                    Width - 6 - Padding.Right, Height - 2 - Padding.Bottom);
            area.Offset(desplazamiento, desplazamiento);

            const int anchoIcono = 20;

            if (string.IsNullOrEmpty(Text))
            {
                if (icono != IconoBoton.Ninguno)
                    PintarIcono(g, new RectangleF((Width - 16) / 2f + desplazamiento, (Height - 16) / 2f + desplazamiento, 16, 16), colorTexto);
                return;
            }

            bool izquierda = TextAlign == ContentAlignment.MiddleLeft || TextAlign == ContentAlignment.TopLeft || TextAlign == ContentAlignment.BottomLeft;
            int reservado = icono != IconoBoton.Ninguno ? anchoIcono : 0;
            Size disponible = new Size(Math.Max(10, area.Width - reservado), Math.Max(10, area.Height));

            TextFormatFlags banderas = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter |
                                       (izquierda ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);

            float tamano = AjustarFuente(g, disponible);
            Font fuente = NexusTheme.Fuente(tamano, Font.Style);
            Size medido = TextRenderer.MeasureText(g, Text, fuente, new Size(disponible.Width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            Rectangle areaTexto = new Rectangle(area.X + reservado, area.Y, disponible.Width, area.Height);
            if (reservado > 0)
            {
                // Icono pegado al bloque de texto, centrando el conjunto.
                int ancho = Math.Min(disponible.Width, medido.Width);
                int inicio = izquierda ? area.X : area.X + Math.Max(0, (area.Width - ancho - reservado) / 2);
                PintarIcono(g, new RectangleF(inicio + 1, area.Y + (area.Height - 14) / 2f, 14, 14), colorTexto);
                areaTexto = new Rectangle(inicio + reservado, area.Y, ancho, area.Height);
            }

            TextRenderer.DrawText(g, Text, fuente, areaTexto, colorTexto, banderas);
        }

        /// <summary>Reduce la fuente solo si hace falta para que el texto no se recorte.</summary>
        private float AjustarFuente(Graphics g, Size disponible)
        {
            var clave = (Text, disponible, Font.Size);
            if (clave == claveAjuste) return tamanoAjustado;

            float tamano = Font.Size;
            while (tamano > 7f)
            {
                Size m = TextRenderer.MeasureText(g, Text, NexusTheme.Fuente(tamano, Font.Style),
                    new Size(disponible.Width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                if (m.Width <= disponible.Width && m.Height <= disponible.Height) break;
                tamano -= 0.5f;
            }

            claveAjuste = clave;
            tamanoAjustado = tamano;
            return tamano;
        }

        private void PintarIcono(Graphics g, RectangleF r, Color color)
        {
            float w = r.Width, h = r.Height, x = r.X, y = r.Y;
            using SolidBrush relleno = new SolidBrush(color);
            using Pen trazo = new Pen(color, 1.8f) { LineJoin = LineJoin.Round };

            switch (icono)
            {
                case IconoBoton.Rayo:
                    g.FillPolygon(relleno, new[]
                    {
                        new PointF(x + w * .60f, y), new PointF(x + w * .18f, y + h * .58f), new PointF(x + w * .45f, y + h * .58f),
                        new PointF(x + w * .36f, y + h), new PointF(x + w * .84f, y + h * .38f), new PointF(x + w * .54f, y + h * .38f)
                    });
                    break;

                case IconoBoton.Engranaje:
                    g.DrawEllipse(trazo, x + w * .25f, y + h * .25f, w * .5f, h * .5f);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        float cx = x + w / 2, cy = y + h / 2;
                        g.DrawLine(trazo,
                            cx + (float)Math.Cos(a) * w * .30f, cy + (float)Math.Sin(a) * h * .30f,
                            cx + (float)Math.Cos(a) * w * .49f, cy + (float)Math.Sin(a) * h * .49f);
                    }
                    break;

                case IconoBoton.Sincronizar:
                    g.DrawArc(trazo, x + 1.5f, y + 1.5f, w - 3, h - 3, 200, 140);
                    g.DrawArc(trazo, x + 1.5f, y + 1.5f, w - 3, h - 3, 20, 140);
                    g.FillPolygon(relleno, new[] { new PointF(x + w, y + h * .20f), new PointF(x + w * .94f, y + h * .55f), new PointF(x + w * .66f, y + h * .32f) });
                    g.FillPolygon(relleno, new[] { new PointF(x, y + h * .80f), new PointF(x + w * .06f, y + h * .45f), new PointF(x + w * .34f, y + h * .68f) });
                    break;

                case IconoBoton.Reproducir:
                    g.FillPolygon(relleno, new[] { new PointF(x + w * .20f, y + h * .10f), new PointF(x + w * .90f, y + h * .50f), new PointF(x + w * .20f, y + h * .90f) });
                    break;

                case IconoBoton.Cruz:
                    g.DrawLine(trazo, x + w * .18f, y + h * .18f, x + w * .82f, y + h * .82f);
                    g.DrawLine(trazo, x + w * .82f, y + h * .18f, x + w * .18f, y + h * .82f);
                    break;

                case IconoBoton.Minimizar:
                    g.DrawLine(trazo, x + w * .16f, y + h * .74f, x + w * .84f, y + h * .74f);
                    break;

                case IconoBoton.Maximizar:
                    g.DrawRectangle(trazo, x + w * .18f, y + h * .18f, w * .64f, h * .64f);
                    break;

                case IconoBoton.Restaurar:
                    g.DrawRectangle(trazo, x + w * .14f, y + h * .34f, w * .52f, h * .52f);
                    g.DrawLines(trazo, new[]
                    {
                        new PointF(x + w * .34f, y + h * .34f), new PointF(x + w * .34f, y + h * .14f), new PointF(x + w * .86f, y + h * .14f),
                        new PointF(x + w * .86f, y + h * .66f), new PointF(x + w * .66f, y + h * .66f)
                    });
                    break;

                case IconoBoton.Altavoz:
                case IconoBoton.AltavozMudo:
                    g.FillPolygon(relleno, new[]
                    {
                        new PointF(x, y + h * .34f), new PointF(x + w * .22f, y + h * .34f), new PointF(x + w * .50f, y + h * .10f),
                        new PointF(x + w * .50f, y + h * .90f), new PointF(x + w * .22f, y + h * .66f), new PointF(x, y + h * .66f)
                    });
                    if (icono == IconoBoton.Altavoz)
                    {
                        g.DrawArc(trazo, x + w * .36f, y + h * .28f, w * .40f, h * .44f, -55, 110);
                        g.DrawArc(trazo, x + w * .30f, y + h * .10f, w * .68f, h * .80f, -55, 110);
                    }
                    else
                    {
                        g.DrawLine(trazo, x + w * .62f, y + h * .32f, x + w * .96f, y + h * .68f);
                        g.DrawLine(trazo, x + w * .96f, y + h * .32f, x + w * .62f, y + h * .68f);
                    }
                    break;
            }
        }
    }
}
