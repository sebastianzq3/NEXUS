using System;
using System.Drawing;
using System.Windows.Forms;
using Nexus.UI.Controls;
using Nexus.UI.Rendering;

namespace Nexus.UI
{
    /// <summary>
    /// Diseño adaptable: recalcula posiciones, tamaños y fuentes de ambas pantallas
    /// según el área disponible de la ventana.
    /// </summary>
    public partial class Form1
    {
        /// <summary>Factor de escala actual de la interfaz (1 equivale a 1240×680 útiles).</summary>
        private float escalaUi = 1f;

        private int P(float medida) => (int)Math.Round(medida * escalaUi);

        private Font F(float tamano, FontStyle estilo = FontStyle.Regular)
            => NexusTheme.Escalada(tamano, escalaUi, estilo);

        private static void Ubicar(Control c, int x, int y, int ancho, int alto)
            => c.SetBounds(x, y, Math.Max(1, ancho), Math.Max(1, alto));

        private static void Tipo(Control c, Font fuente)
        {
            if (!ReferenceEquals(c.Font, fuente)) c.Font = fuente;
        }

        private void AplicarDiseno()
        {
            // Antes de crear todos los controles todavía no hay nada que distribuir.
            if (barraTitulo == null || lblCreditosPie == null) return;

            int ancho = ClientSize.Width - Padding.Horizontal;
            int alto = ClientSize.Height - Padding.Vertical - barraTitulo.Height;
            if (ancho < 400 || alto < 300) return;

            escalaUi = Math.Clamp(Math.Min(ancho / 1240f, alto / 680f), 0.85f, 1.35f);

            SuspendLayout();
            DisenarPerfiles(ancho, alto);
            DisenarJuego(ancho, alto);
            ResumeLayout(true);
            canvasMapa.Invalidate();
        }

        // =====================================================================
        // PANTALLA DE PERFILES
        // =====================================================================
        private void DisenarPerfiles(int ancho, int alto)
        {
            int separacion = P(8);
            int anchoCentro = Math.Min(ancho - 40, P(1040));
            int x = (ancho - anchoCentro) / 2;

            lblCreditosPie.Height = P(24);
            Tipo(lblCreditosPie, F(8.5f));
            Ubicar(audioPerfiles, ancho - P(200) - 14, 10, P(200), P(30));

            int altoLogo = Math.Clamp((int)(alto * 0.15f), P(70), P(150));
            int anchoLogo = (int)(altoLogo * 4.2f);
            int y = separacion;
            if (picLogo != null) Ubicar(picLogo, (ancho - anchoLogo) / 2, y, anchoLogo, altoLogo);
            y += altoLogo + P(4);

            Tipo(lblTituloNexus, F(17f, FontStyle.Bold));
            Ubicar(lblTituloNexus, x, y, anchoCentro, P(30));
            y += P(30);
            Tipo(lblSubtituloNexus, F(10f, FontStyle.Bold));
            Ubicar(lblSubtituloNexus, x, y, anchoCentro, P(20));
            y += P(20) + separacion;

            int altoMedio = P(102);
            int altoPersistencia = P(150);
            int altoTabla = Math.Max(P(90), alto - y - altoMedio - altoPersistencia - lblCreditosPie.Height - separacion * 3);

            // Tabla de perfiles
            Ubicar(dgvPerfiles, x, y, anchoCentro, altoTabla);
            dgvPerfiles.ColumnHeadersDefaultCellStyle.Font = F(10f, FontStyle.Bold);
            dgvPerfiles.DefaultCellStyle.Font = F(10f);
            dgvPerfiles.ColumnHeadersHeight = P(28);
            dgvPerfiles.RowTemplate.Height = P(25);
            foreach (DataGridViewRow fila in dgvPerfiles.Rows) fila.Height = P(25);
            y += altoTabla + separacion;

            // Registro y acciones sobre el perfil
            int anchoRegistro = (int)(anchoCentro * 0.60f);
            Tipo(grpNuevo, F(10f));
            Ubicar(grpNuevo, x, y, anchoRegistro, altoMedio);
            Ubicar(lblNombre, P(14), P(29), P(190), P(24));
            Tipo(txtNuevoNombre, F(10f));
            Ubicar(txtNuevoNombre, P(210), P(27), anchoRegistro - P(210) - P(170), txtNuevoNombre.PreferredHeight);
            Ubicar(lblEdad, P(14), P(64), P(190), P(24));
            Tipo(numNuevaEdad, F(10f));
            Ubicar(numNuevaEdad, P(210), P(61), P(130), P(29));
            Tipo(btnCrearPerfil, F(9.5f, FontStyle.Bold));
            Ubicar(btnCrearPerfil, anchoRegistro - P(155), P(25), P(142), altoMedio - P(36));

            int xAcciones = x + anchoRegistro + P(14);
            int anchoAcciones = anchoCentro - anchoRegistro - P(14);
            int altoAccion = (altoMedio - P(10)) / 2;
            Tipo(btnCargarPerfil, F(9.5f, FontStyle.Bold));
            Tipo(btnPurgarPerfil, F(9.5f, FontStyle.Bold));
            Ubicar(btnCargarPerfil, xAcciones, y + P(7), anchoAcciones, altoAccion);
            Ubicar(btnPurgarPerfil, xAcciones, y + P(10) + altoAccion, anchoAcciones, altoAccion);
            y += altoMedio + separacion;

            // Persistencia dual
            Tipo(grpPersistencia, F(9.5f, FontStyle.Bold));
            Ubicar(grpPersistencia, x, y, anchoCentro, altoPersistencia);
            Tipo(rbPersistenciaJson, F(9.5f));
            Tipo(rbPersistenciaSql, F(9.5f, FontStyle.Bold));
            Ubicar(rbPersistenciaJson, P(14), P(22), P(308), P(28));
            Ubicar(rbPersistenciaSql, P(326), P(22), P(258), P(28));
            foreach (NexusButton b in new[] { btnProbarSql, btnConfigSql, btnMigrarJsonASql, btnAdminPreguntas })
                Tipo(b, F(9f, FontStyle.Bold));
            Ubicar(btnProbarSql, anchoCentro - P(362), P(21), P(172), P(30));
            Ubicar(btnConfigSql, anchoCentro - P(184), P(21), P(172), P(30));
            Tipo(lblEstadoSql, F(9f, FontStyle.Bold));
            Ubicar(lblEstadoSql, P(18), P(57), anchoCentro - P(388), P(30));
            Ubicar(btnMigrarJsonASql, anchoCentro - P(362), P(57), P(350), P(30));
            Tipo(lblDetalleMotor, F(8.25f));
            Ubicar(lblDetalleMotor, P(18), P(95), anchoCentro - P(270), altoPersistencia - P(102));
            Ubicar(btnAdminPreguntas, anchoCentro - P(240), P(100), P(228), P(30));
        }

        // =====================================================================
        // PANTALLA DE JUEGO
        // =====================================================================
        private void DisenarJuego(int ancho, int alto)
        {
            int m = P(10);
            int altoHud = P(106);
            Ubicar(pnlHud, m, P(8), ancho - m * 2, altoHud);
            DisenarHud(ancho - m * 2);

            int anchoLateral = Math.Clamp((int)(ancho * 0.26f), 290, 470);
            int anchoColumna = ancho - anchoLateral - m * 3;
            int y = P(8) + altoHud + P(8);

            leyendaMapa.Escala = escalaUi;
            int altoLeyenda = leyendaMapa.AlturaPara(anchoColumna);
            int altoMapa = alto - y - altoLeyenda - P(10);
            Ubicar(canvasMapa, m, y, anchoColumna, altoMapa);
            Ubicar(leyendaMapa, m, y + altoMapa + P(5), anchoColumna, altoLeyenda);

            Ubicar(pnlLateral, m * 2 + anchoColumna, y, anchoLateral, alto - y - P(5));
            DisenarLateral(anchoLateral - 2, alto - y - P(5) - 2);
        }

        private void DisenarHud(int ancho)
        {
            int margen = P(14);
            int util = ancho - margen * 2;

            // Fila 1: explorador, realidad e I.R.I.S.
            Tipo(lblExploradorInfo, F(11f, FontStyle.Bold));
            Tipo(lblRealidadInfo, F(11f, FontStyle.Bold));
            Tipo(lblIrisEstado, F(10.5f, FontStyle.Bold));
            Ubicar(lblExploradorInfo, margen, P(9), (int)(util * 0.41f), P(24));
            Ubicar(lblRealidadInfo, margen + (int)(util * 0.41f), P(9), (int)(util * 0.31f), P(24));
            Ubicar(lblIrisEstado, margen + (int)(util * 0.72f), P(9), util - (int)(util * 0.72f), P(24));

            // Fila 2: tres medidores de igual ancho
            var medidores = new (Label Titulo, NexusBar Barra, Label Valor, int AnchoTitulo)[]
            {
                (lblVidaTitulo, pbVida, lblVidaVal, P(58)),
                (lblEnergiaTitulo, pbEnergia, lblEnergiaVal, P(80)),
                (lblEstabilidadTitulo, pbEstabilidad, lblEstabilidadVal, P(116))
            };
            int grupo = util / 3;
            int anchoValor = P(82);
            for (int i = 0; i < medidores.Length; i++)
            {
                var (titulo, barra, valor, anchoTitulo) = medidores[i];
                int x = margen + i * grupo;
                Tipo(titulo, F(10f));
                Tipo(valor, F(10f));
                Ubicar(titulo, x, P(42), anchoTitulo, P(22));
                Ubicar(barra, x + anchoTitulo, P(43), grupo - anchoTitulo - anchoValor - P(14), P(19));
                Ubicar(valor, x + grupo - anchoValor - P(8), P(42), anchoValor, P(22));
            }

            // Fila 3: objetivo y recursos
            Tipo(lblObjetivoInfo, F(10f));
            Tipo(lblRecursosVal, F(10f));
            Ubicar(lblObjetivoInfo, margen, P(73), (int)(util * 0.49f), P(25));
            Ubicar(lblRecursosVal, margen + (int)(util * 0.49f), P(73), util - (int)(util * 0.49f), P(25));
        }

        private void DisenarLateral(int ancho, int alto)
        {
            NexusButton[] comandos =
            {
                btnExtraerSector, btnNuevaIncursion, btnInventario, btnRecargarEnergia, btnTienda,
                btnManualEstado, btnAtlas, btnExtraerRealidad, btnDesconectar
            };

            int margen = P(12);
            Tipo(lblMenuComandos, F(11f, FontStyle.Bold));
            Ubicar(lblMenuComandos, margen, P(6), ancho - margen * 2, P(24));

            int y = P(34);
            int altoAudio = P(30);
            int registroMinimo = P(78);
            int hueco = P(4);
            int disponible = alto - y - altoAudio - registroMinimo - margen;
            int altoBoton = Math.Clamp(disponible / comandos.Length - hueco, 22, P(42));

            Font fuenteBoton = F(9.5f, FontStyle.Bold);
            foreach (NexusButton boton in comandos)
            {
                Tipo(boton, fuenteBoton);
                Ubicar(boton, margen, y, ancho - margen * 2, altoBoton);
                y += altoBoton + hueco;
            }

            y += P(3);
            int anchoAudio = Math.Min(P(180), ancho / 2 + P(20));
            Tipo(lblRegistroTitulo, F(9.5f, FontStyle.Bold));
            Ubicar(lblRegistroTitulo, margen, y, ancho - margen * 2 - anchoAudio, altoAudio);
            Ubicar(audioJuego, ancho - margen - anchoAudio, y, anchoAudio, altoAudio);
            y += altoAudio + P(5);

            Tipo(rtbLog, F(9f));
            Ubicar(rtbLog, margen, y, ancho - margen * 2, alto - y - P(8));
        }
    }
}
