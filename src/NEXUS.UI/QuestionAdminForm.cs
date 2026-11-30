using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Nexus.Core;
using Nexus.Core.Persistence;
using Nexus.UI.Controls;

namespace Nexus.UI
{
    /// <summary>
    /// Administración del catálogo de preguntas en SQL Server: consultar, crear,
    /// editar y activar o desactivar.
    /// </summary>
    public sealed class QuestionAdminForm : NexusForm
    {
        private static readonly Color Campo = Color.FromArgb(30, 36, 48);

        private readonly SqlQuestionRepository repositorio;
        private List<PreguntaCSharp> preguntas = new List<PreguntaCSharp>();
        private int idActual;
        private bool modificada;
        private bool cargando;

        private readonly ListBox lstPreguntas;
        private readonly TextBox txtCategoria;
        private readonly ComboBox cmbDificultad;
        private readonly TextBox txtEnunciado;
        private readonly TextBox txtCodigo;
        private readonly TextBox[] txtOpciones = new TextBox[4];
        private readonly NexusRadio[] rbCorrecta = new NexusRadio[4];
        private readonly TextBox txtExplicacion;
        private readonly Label lblEstado;
        private readonly NexusButton btnNueva;
        private readonly NexusButton btnGuardar;
        private readonly NexusButton btnActivar;

        public QuestionAdminForm(SqlQuestionRepository repositorio)
        {
            this.repositorio = repositorio;

            Text = "ADMINISTRACIÓN DE PREGUNTAS DE C#";
            AreaContenido = new Size(920, 572);
            BackColor = Color.FromArgb(16, 20, 28);
            ForeColor = Color.White;
            Font = new Font("Consolas", 9.5F);

            lstPreguntas = new ListBox
            {
                Bounds = new Rectangle(16, 12, 300, 500),
                BackColor = Color.FromArgb(22, 26, 35),
                ForeColor = Color.SpringGreen,
                BorderStyle = BorderStyle.FixedSingle,
                HorizontalScrollbar = true,
                IntegralHeight = false
            };

            Label Etiqueta(string texto, int y, int x = 332, int ancho = 572) => new Label
            {
                Text = texto,
                Bounds = new Rectangle(x, y, ancho, 18),
                ForeColor = Color.Cyan
            };

            TextBox Caja(int y, int alto, int largo, int x = 332, int ancho = 572)
            {
                TextBox caja = new TextBox
                {
                    Multiline = alto > 26,
                    ScrollBars = alto > 40 ? ScrollBars.Vertical : ScrollBars.None,
                    AcceptsReturn = alto > 40,
                    Bounds = new Rectangle(x, y, ancho, alto),
                    BackColor = Campo,
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    MaxLength = largo
                };
                caja.TextChanged += (s, e) => MarcarModificada();
                return caja;
            }

            txtCategoria = Caja(30, 26, PreguntaCSharp.LargoCategoria, 332, 390);
            cmbDificultad = new ComboBox
            {
                Bounds = new Rectangle(736, 30, 168, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Campo,
                ForeColor = Color.White
            };
            cmbDificultad.Items.AddRange(PreguntaCSharp.Dificultades.Cast<object>().ToArray());
            cmbDificultad.SelectedIndexChanged += (s, e) => MarcarModificada();

            txtEnunciado = Caja(80, 44, PreguntaCSharp.LargoEnunciado);
            txtCodigo = Caja(150, 72, PreguntaCSharp.LargoCodigo);

            for (int i = 0; i < 4; i++)
            {
                int y = 252 + i * 32;
                rbCorrecta[i] = new NexusRadio
                {
                    Text = "ABCD"[i].ToString(),
                    Bounds = new Rectangle(332, y, 48, 26),
                    ForeColor = Color.White
                };
                rbCorrecta[i].CheckedChanged += (s, e) => MarcarModificada();
                txtOpciones[i] = Caja(y, 26, PreguntaCSharp.LargoOpcion, 386, 518);
            }

            txtExplicacion = Caja(404, 70, PreguntaCSharp.LargoExplicacion);

            lblEstado = new Label { Bounds = new Rectangle(332, 482, 572, 30), ForeColor = Color.Gold };

            NexusButton Boton(string texto, int x, int ancho, Color color) => new NexusButton
            {
                Text = texto,
                Bounds = new Rectangle(x, 522, ancho, 38),
                ColorBase = color,
                Enfocable = true,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold)
            };

            btnNueva = Boton("NUEVA PREGUNTA", 16, 200, Color.FromArgb(50, 80, 130));
            btnGuardar = Boton("GUARDAR", 332, 180, Color.FromArgb(0, 150, 100));
            btnActivar = Boton("DESACTIVAR", 524, 200, Color.FromArgb(150, 100, 30));
            NexusButton btnCerrar = Boton("CERRAR", 736, 168, Color.FromArgb(55, 65, 85));

            lstPreguntas.SelectedIndexChanged += LstPreguntas_SelectedIndexChanged;
            btnNueva.Click += (s, e) => { if (ConfirmarDescarte()) Mostrar(null); };
            btnGuardar.Click += async (s, e) => await GuardarAsync();
            btnActivar.Click += async (s, e) => await CambiarEstadoAsync();
            btnCerrar.Click += (s, e) => Close();

            Contenido.Controls.AddRange(new Control[]
            {
                lstPreguntas,
                Etiqueta("Categoría", 10, 332, 390), Etiqueta("Dificultad", 10, 736, 168), txtCategoria, cmbDificultad,
                Etiqueta("Enunciado", 60), txtEnunciado,
                Etiqueta("Código de ejemplo (opcional)", 130), txtCodigo,
                Etiqueta("Opciones (marca la correcta)", 230),
                rbCorrecta[0], txtOpciones[0], rbCorrecta[1], txtOpciones[1],
                rbCorrecta[2], txtOpciones[2], rbCorrecta[3], txtOpciones[3],
                Etiqueta("Explicación", 384), txtExplicacion,
                lblEstado, btnNueva, btnGuardar, btnActivar, btnCerrar
            });

            Mostrar(null);
            Shown += async (s, e) => await EjecutarAsync(() => RecargarAsync(0));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !ConfirmarDescarte())
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        private void MarcarModificada()
        {
            if (!cargando) modificada = true;
        }

        private bool ConfirmarDescarte()
        {
            if (!modificada) return true;

            bool descartar = NexusDialog.Mostrar("Hay cambios sin guardar. ¿Descartarlos?", "PREGUNTAS",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, preferirNo: true) == DialogResult.Yes;
            if (descartar) modificada = false;
            return descartar;
        }

        /// <summary>Ejecuta una operación de base de datos con los botones bloqueados.</summary>
        private async Task EjecutarAsync(Func<Task> accion)
        {
            Contenido.Enabled = false;
            UseWaitCursor = true;
            try
            {
                await accion();
            }
            catch (Exception ex) when (ex is DbException || ex is InvalidOperationException || ex is ArgumentException)
            {
                Log.Escribir("Administración de preguntas", ex);
                if (!IsDisposed) lblEstado.Text = $"Error: {ex.Message}";
            }
            finally
            {
                if (!IsDisposed)
                {
                    Contenido.Enabled = true;
                    UseWaitCursor = false;
                }
            }
        }

        private async Task RecargarAsync(int idSeleccionado)
        {
            preguntas = await repositorio.ListarTodasAsync();
            if (IsDisposed) return;

            cargando = true;
            lstPreguntas.Items.Clear();
            foreach (PreguntaCSharp p in preguntas)
                lstPreguntas.Items.Add($"{p.Id,3}. {(p.Activa ? "" : "[inactiva] ")}{p.Enunciado}");

            int indice = preguntas.FindIndex(p => p.Id == idSeleccionado);
            lstPreguntas.SelectedIndex = indice;
            cargando = false;

            Mostrar(indice >= 0 ? preguntas[indice] : null);
            lblEstado.Text = $"{preguntas.Count} preguntas, {preguntas.Count(p => p.Activa)} activas.";
        }

        private void LstPreguntas_SelectedIndexChanged(object sender, EventArgs e)
        {
            int indice = lstPreguntas.SelectedIndex;
            if (cargando || indice < 0 || indice >= preguntas.Count || preguntas[indice].Id == idActual) return;

            if (!ConfirmarDescarte())
            {
                cargando = true;
                lstPreguntas.SelectedIndex = preguntas.FindIndex(p => p.Id == idActual);
                cargando = false;
                return;
            }

            Mostrar(preguntas[indice]);
        }

        private void Mostrar(PreguntaCSharp pregunta)
        {
            cargando = true;
            idActual = pregunta?.Id ?? 0;
            if (pregunta == null) lstPreguntas.SelectedIndex = -1;

            txtCategoria.Text = pregunta?.Categoria ?? "";
            cmbDificultad.SelectedItem = pregunta?.Dificultad ?? "Básico";
            txtEnunciado.Text = pregunta?.Enunciado ?? "";
            txtCodigo.Text = (pregunta?.CodigoEjemplo ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");
            for (int i = 0; i < 4; i++)
            {
                txtOpciones[i].Text = pregunta?.Opciones[i] ?? "";
                rbCorrecta[i].Checked = pregunta != null && pregunta.IndiceCorrecto == i;
            }
            txtExplicacion.Text = pregunta?.Explicacion ?? "";

            btnActivar.Enabled = pregunta != null;
            btnActivar.Text = pregunta == null || pregunta.Activa ? "DESACTIVAR" : "ACTIVAR";
            modificada = false;
            cargando = false;
        }

        private async Task GuardarAsync()
        {
            PreguntaCSharp actual = preguntas.FirstOrDefault(p => p.Id == idActual);
            PreguntaCSharp nueva = new PreguntaCSharp
            {
                Id = idActual,
                Categoria = txtCategoria.Text.Trim(),
                Dificultad = cmbDificultad.SelectedItem as string,
                Enunciado = txtEnunciado.Text.Trim(),
                CodigoEjemplo = txtCodigo.Text.Replace("\r\n", "\n").Trim(),
                Opciones = txtOpciones.Select(t => t.Text.Trim()).ToArray(),
                IndiceCorrecto = Array.FindIndex(rbCorrecta, r => r.Checked),
                Explicacion = txtExplicacion.Text.Trim(),
                Activa = actual?.Activa ?? true
            };

            string problema = nueva.Validar();
            if (problema != null)
            {
                lblEstado.Text = problema;
                return;
            }

            await EjecutarAsync(async () =>
            {
                int id = await repositorio.GuardarAsync(nueva);
                modificada = false;
                await RecargarAsync(id);
                lblEstado.Text = $"Pregunta {id} guardada.";
            });
        }

        private async Task CambiarEstadoAsync()
        {
            PreguntaCSharp actual = preguntas.FirstOrDefault(p => p.Id == idActual);
            if (actual == null || !ConfirmarDescarte()) return;

            // El juego necesita al menos una pregunta activa.
            if (actual.Activa && preguntas.Count(p => p.Activa) <= 1)
            {
                lblEstado.Text = "Debe quedar al menos una pregunta activa.";
                return;
            }

            await EjecutarAsync(async () =>
            {
                await repositorio.CambiarEstadoAsync(actual.Id, !actual.Activa);
                await RecargarAsync(actual.Id);
                lblEstado.Text = $"Pregunta {actual.Id} {(actual.Activa ? "desactivada" : "activada")}.";
            });
        }
    }
}
