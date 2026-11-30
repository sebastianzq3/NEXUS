using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Nexus.UI.Audio;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Control compacto de audio: botón de silencio y barra de volumen.
    /// Se sincroniza con <see cref="NexusAudioService"/>, así que puede haber varias copias.
    /// </summary>
    public class AudioControl : Control
    {
        private readonly NexusButton btnSilencio;
        private readonly BarraVolumen barra;
        private readonly ToolTip ayuda = new ToolTip();
        private bool suscrito;

        public AudioControl()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;

            btnSilencio = new NexusButton { Enfocable = false, TabStop = false, ColorBase = Color.FromArgb(0, 120, 160) };
            btnSilencio.Click += (s, e) =>
            {
                NexusAudioService audio = NexusAudioService.Actual;
                audio.Silenciado = !audio.Silenciado;
                audio.Reproducir(NexusSound.Click);
                DevolverFoco();
            };

            barra = new BarraVolumen();
            barra.CambioTerminado += (s, e) =>
            {
                NexusAudioService.Actual.GuardarPreferencias();
                NexusAudioService.Actual.Reproducir(NexusSound.Click);
                DevolverFoco();
            };

            Controls.Add(btnSilencio);
            Controls.Add(barra);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!suscrito)
            {
                NexusAudioService.Actual.PreferenciasCambiadas += Sincronizar;
                suscrito = true;
            }
            Sincronizar(this, EventArgs.Empty);
        }

        private void Sincronizar(object sender, EventArgs e)
        {
            bool mudo = NexusAudioService.Actual.Silenciado;
            btnSilencio.Icono = mudo ? IconoBoton.AltavozMudo : IconoBoton.Altavoz;
            btnSilencio.ColorBase = mudo ? Color.FromArgb(150, 40, 45) : Color.FromArgb(0, 120, 160);
            ayuda.SetToolTip(btnSilencio, mudo ? "Activar sonido" : "Silenciar");
            ayuda.SetToolTip(barra, $"Volumen: {(int)Math.Round(NexusAudioService.Actual.Volumen * 100)}%");
            barra.Invalidate();
        }

        private void DevolverFoco() => FindForm()?.Focus();

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (barra == null) return;
            btnSilencio.Bounds = new Rectangle(0, 0, 38, Height);
            barra.Bounds = new Rectangle(44, 0, Math.Max(20, Width - 44), Height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (suscrito) NexusAudioService.Actual.PreferenciasCambiadas -= Sincronizar;
                ayuda.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>Barra segmentada arrastrable (clic, arrastre o rueda del ratón).</summary>
        private sealed class BarraVolumen : Control
        {
            private const int Segmentos = 10;
            private bool arrastrando;

            public event EventHandler CambioTerminado;

            public BarraVolumen()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                Cursor = Cursors.Hand;
            }

            private void Aplicar(int x)
            {
                NexusAudioService.Actual.Volumen = (double)(x - 4) / Math.Max(1, Width - 8);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                arrastrando = true;
                Aplicar(e.X);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (arrastrando) Aplicar(e.X);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (!arrastrando) return;
                arrastrando = false;
                CambioTerminado?.Invoke(this, EventArgs.Empty);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                NexusAudioService.Actual.Volumen += Math.Sign(e.Delta) * 0.1;
                NexusAudioService.Actual.GuardarPreferencias();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent?.Parent?.BackColor ?? NexusTheme.Panel);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                NexusAudioService audio = NexusAudioService.Actual;
                int activos = (int)Math.Round(audio.Volumen * Segmentos);
                float ancho = (Width - 8f) / Segmentos;

                using SolidBrush encendido = new SolidBrush(audio.Silenciado ? NexusTheme.TextoInactivo : NexusTheme.Cian);
                using SolidBrush apagado = new SolidBrush(NexusTheme.BordeInactivo);
                for (int i = 0; i < Segmentos; i++)
                {
                    float alto = 6 + (Height - 12) * (i + 1f) / Segmentos;
                    float x = 4 + i * ancho;
                    float abajo = Height - 4;
                    g.FillPolygon(i < activos ? encendido : apagado, new[]
                    {
                        new PointF(x + 2, abajo - alto), new PointF(x + ancho - 1, abajo - alto),
                        new PointF(x + ancho - 3, abajo), new PointF(x, abajo)
                    });
                }
            }
        }
    }
}
