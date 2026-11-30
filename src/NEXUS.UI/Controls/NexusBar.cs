using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Barra de nivel construida únicamente con paneles anidados: marco → pista → relleno → brillo.
    /// Sustituye a la barra de progreso nativa de Windows Forms.
    /// </summary>
    public class NexusBar : Panel
    {
        private sealed class PanelSuave : Panel
        {
            public PanelSuave() => DoubleBuffered = true;
        }

        private readonly PanelSuave pista = new PanelSuave();
        private readonly PanelSuave relleno = new PanelSuave();
        private readonly PanelSuave brillo = new PanelSuave();

        private int maximo = 100;
        private int valor = 0;
        private Color colorRelleno = NexusTheme.Cian;

        public NexusBar()
        {
            DoubleBuffered = true;
            Padding = new Padding(1);

            pista.Dock = DockStyle.Fill;
            pista.BackColor = NexusTheme.Fondo;
            brillo.Dock = DockStyle.Top;

            relleno.Controls.Add(brillo);
            pista.Controls.Add(relleno);
            Controls.Add(pista);

            pista.Resize += (s, e) => Ajustar();
            AplicarColor();
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Maximum
        {
            get => maximo;
            set
            {
                maximo = Math.Max(1, value);
                valor = Math.Min(valor, maximo);
                Ajustar();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Value
        {
            get => valor;
            set
            {
                int nuevo = Math.Clamp(value, 0, maximo);
                if (nuevo == valor) return;
                valor = nuevo;
                Ajustar();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color FillColor
        {
            get => colorRelleno;
            set
            {
                if (colorRelleno == value) return;
                colorRelleno = value;
                AplicarColor();
            }
        }

        private void AplicarColor()
        {
            BackColor = NexusTheme.Mezclar(NexusTheme.PanelElevado, colorRelleno, 0.45f); // Marco
            relleno.BackColor = NexusTheme.Mezclar(colorRelleno, Color.Black, 0.18f);
            brillo.BackColor = NexusTheme.Mezclar(colorRelleno, Color.White, 0.30f);
        }

        private void Ajustar()
        {
            const int margen = 2;
            int anchoUtil = Math.Max(0, pista.ClientSize.Width - margen * 2);
            int alto = Math.Max(0, pista.ClientSize.Height - margen * 2);
            int ancho = (int)Math.Round(anchoUtil * (double)valor / maximo);

            relleno.SetBounds(margen, margen, ancho, alto);
            brillo.Height = Math.Max(1, alto / 4);
        }
    }
}
