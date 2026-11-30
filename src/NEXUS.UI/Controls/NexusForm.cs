using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Ventana modal sin bordes con barra de título propia. Los controles se añaden
    /// a <see cref="Contenido"/> y todo el conjunto puede escalarse.
    /// </summary>
    public class NexusForm : Form
    {
        private const int Borde = 1;
        private readonly NexusTitleBar barra;
        private Size areaContenido;

        public NexusForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            Padding = new Padding(Borde);
            Font = NexusTheme.Fuente(10f);

            Contenido = new Panel { Dock = DockStyle.Fill };
            barra = new NexusTitleBar { MostrarMinimizar = false, MostrarMaximizar = false };

            // El último control añadido se acopla primero: la barra queda arriba.
            Controls.Add(Contenido);
            Controls.Add(barra);
        }

        /// <summary>Panel que aloja los controles de la ventana (hereda su color de fondo).</summary>
        public Panel Contenido { get; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Size AreaContenido
        {
            get => areaContenido;
            set
            {
                areaContenido = value;
                ClientSize = new Size(value.Width + Borde * 2, value.Height + NexusTitleBar.Altura + Borde * 2);
            }
        }

        /// <summary>Si es false no se muestra el botón de cerrar (decisión obligatoria).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool PermitirCerrar
        {
            get => barra.MostrarCerrar;
            set => barra.MostrarCerrar = value;
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            barra?.Invalidate();
        }

        /// <summary>Escala posiciones, tamaños y fuentes del contenido antes de mostrar la ventana.</summary>
        public void Escalar(float factor)
        {
            if (Math.Abs(factor - 1f) < 0.02f) return;

            // Primero se anotan las fuentes originales: al cambiar un padre sus hijos las heredan.
            List<(Control, Font)> fuentes = new List<(Control, Font)>();
            Recorrer(Contenido, fuentes);

            AreaContenido = new Size((int)Math.Round(areaContenido.Width * factor), (int)Math.Round(areaContenido.Height * factor));
            foreach (Control c in Contenido.Controls)
                c.Scale(new SizeF(factor, factor));

            foreach (var (control, original) in fuentes)
                control.Font = NexusTheme.Escalada(original.Size, factor, original.Style);
        }

        private static void Recorrer(Control padre, List<(Control, Font)> destino)
        {
            foreach (Control c in padre.Controls)
            {
                if (c is ListBox lista) lista.IntegralHeight = false;
                destino.Add((c, c.Font));
                if (c is not NexusNumeric) Recorrer(c, destino);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using Pen contorno = new Pen(NexusTheme.Mezclar(NexusTheme.Panel, NexusTheme.Cian, 0.6f), Borde);
            e.Graphics.DrawRectangle(contorno, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }
    }
}
