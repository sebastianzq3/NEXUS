using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Rendering;

namespace Nexus.UI.Controls
{
    /// <summary>
    /// Selector numérico entero con botones − / + tácticos (sustituye a NumericUpDown).
    /// </summary>
    public class NexusNumeric : Control
    {
        private const int AnchoBoton = 28;

        private readonly TextBox caja;
        private readonly NexusButton btnMenos;
        private readonly NexusButton btnMas;
        private readonly Timer repeticion = new Timer();
        private int paso;

        private int minimo = 0;
        private int maximo = 100;
        private int valor = 0;

        public NexusNumeric()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = NexusTheme.PanelElevado;
            ForeColor = NexusTheme.Verde;

            caja = new TextBox
            {
                BorderStyle = BorderStyle.None,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 4,
                Text = "0"
            };
            caja.Leave += (s, e) => Fijar(Value);
            caja.KeyPress += (s, e) => e.Handled = !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar);
            caja.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Up) { Fijar(Value + 1); e.Handled = true; }
                else if (e.KeyCode == Keys.Down) { Fijar(Value - 1); e.Handled = true; }
            };
            caja.MouseWheel += (s, e) => Fijar(Value + Math.Sign(e.Delta));

            btnMenos = CrearBoton("−", -1);
            btnMas = CrearBoton("+", 1);

            // Al mantener pulsado un botón el valor avanza de forma continua.
            repeticion.Tick += (s, e) =>
            {
                repeticion.Interval = 70;
                Fijar(Value + paso);
            };

            Controls.AddRange(new Control[] { caja, btnMenos, btnMas });
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Minimum
        {
            get => minimo;
            set { minimo = value; if (maximo < value) maximo = value; Fijar(valor); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Maximum
        {
            get => maximo;
            set { maximo = value; if (minimo > value) minimo = value; Fijar(valor); }
        }

        /// <summary>Valor actual, siempre dentro del rango (incluye lo tecleado sin confirmar).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Value
        {
            get => int.TryParse(caja.Text, out int n) ? Math.Clamp(n, minimo, maximo) : valor;
            set => Fijar(value);
        }

        private void Fijar(int nuevo)
        {
            valor = Math.Clamp(nuevo, minimo, maximo);
            caja.Text = valor.ToString();
        }

        private NexusButton CrearBoton(string texto, int incremento)
        {
            NexusButton b = new NexusButton
            {
                Text = texto,
                Font = NexusTheme.Fuente(10f, FontStyle.Bold),
                ColorBase = Color.FromArgb(0, 120, 160),
                Enfocable = false,
                TabStop = false
            };
            b.Click += (s, e) => Fijar(Value + incremento);
            b.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                paso = incremento;
                repeticion.Interval = 450;
                repeticion.Start();
            };
            b.MouseUp += (s, e) => repeticion.Stop();
            b.MouseLeave += (s, e) => repeticion.Stop();
            return b;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (caja == null) return;
            btnMenos.Bounds = new Rectangle(0, 0, AnchoBoton, Height);
            btnMas.Bounds = new Rectangle(Width - AnchoBoton, 0, AnchoBoton, Height);
            Invalidate();
            caja.SetBounds(AnchoBoton + 4, Math.Max(0, (Height - caja.PreferredHeight) / 2), Math.Max(10, Width - AnchoBoton * 2 - 8), caja.PreferredHeight);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (caja == null) return;
            caja.Font = Font;
            btnMenos.Font = btnMas.Font = NexusTheme.Fuente(Font.Size, FontStyle.Bold);
            PerformLayout();
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (caja != null) caja.BackColor = BackColor;
        }

        protected override void OnForeColorChanged(EventArgs e)
        {
            base.OnForeColorChanged(e);
            if (caja != null) caja.ForeColor = ForeColor;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using SolidBrush fondo = new SolidBrush(BackColor);
            using Pen borde = new Pen(NexusTheme.BordeInactivo, 1f);
            e.Graphics.FillRectangle(fondo, AnchoBoton, 1, Width - AnchoBoton * 2, Height - 2);
            e.Graphics.DrawRectangle(borde, AnchoBoton, 1, Width - AnchoBoton * 2 - 1, Height - 3);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (caja != null)
            {
                caja.BackColor = BackColor;
                caja.ForeColor = ForeColor;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) repeticion.Dispose();
            base.Dispose(disposing);
        }
    }
}
