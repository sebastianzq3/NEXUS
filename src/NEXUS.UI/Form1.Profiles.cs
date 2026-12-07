using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Nexus.Core;
using Nexus.Core.Persistence;
using Nexus.UI.Audio;
using Nexus.UI.Controls;

namespace Nexus.UI
{
    /// <summary>
    /// Perfiles y persistencia: selección del motor, registro, carga, purga,
    /// migración y guardado en segundo plano.
    /// </summary>
    public partial class Form1
    {
        private SqlQuestionRepository preguntasSql;
        private bool operacionEnCurso;
        private bool cambiandoModo;
        private bool guardadoPendiente;
        private bool cambiosSinGuardar;
        private bool cerrando;
        private bool cierreConfirmado;
        private System.Windows.Forms.Timer timerGuardado;

        private static readonly TimeSpan EsperaCorta = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan EsperaAlCerrar = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan EsperaAlDescartar = TimeSpan.FromSeconds(20);

        private IGameRepository RepositorioActivo
            => modoActualPersistencia == ModoPersistencia.SqlServer ? repositorioSql : repositorioJson;

        // =====================================================================
        // 1. GESTIÓN DE PERFILES
        // =====================================================================
        private void InicializarSistemaPerfiles()
        {
            ImportarSavesAntiguos();

            dgvPerfiles.Columns.Clear();
            dgvPerfiles.Columns.Add("ColNombre", "DESIGNACIÓN (CADETE)");
            dgvPerfiles.Columns.Add("ColEdad", "EDAD");
            dgvPerfiles.Columns.Add("ColNivel", "NIVEL");
            dgvPerfiles.Columns.Add("ColVida", "VIDA");
            dgvPerfiles.Columns.Add("ColEnergia", "ENERGÍA");
            dgvPerfiles.Columns.Add("ColRealidad", "SECTOR ACTUAL");
            dgvPerfiles.Columns.Add("ColEstabilidad", "ESTABILIDAD");

            // Reparto de anchos para que cabeceras y sectores se lean completos
            int[] pesos = { 190, 80, 120, 85, 90, 210, 125 };
            for (int i = 0; i < pesos.Length; i++)
                dgvPerfiles.Columns[i].FillWeight = pesos[i];

            txtNuevoNombre.MaxLength = ReglasNombre.LargoMaximo;
            DescribirConexion();

            guardador.Aviso += Guardador_Aviso;
            timerGuardado = new System.Windows.Forms.Timer { Interval = 4000 };
            timerGuardado.Tick += (s, e) => { if (cambiosSinGuardar) GuardarJuego(); };

            Shown += async (s, e) => await EjecutarOcupadoAsync(async () =>
            {
                await guardador.SincronizarPendientesAsync(repositorioJson);
                await guardador.EsperarAsync(EsperaCorta);
                await RefrescarTablaPerfilesAsync();
            });
        }

        /// <summary>
        /// Copia una sola vez las partidas que versiones antiguas dejaban junto al
        /// ejecutable. Repetirlo haría reaparecer perfiles ya purgados.
        /// </summary>
        private void ImportarSavesAntiguos()
        {
            string marca = Path.Combine(repositorioJson.Carpeta, ".legacy-imported");
            if (File.Exists(marca)) return;

            string[] posiblesOrigenes =
            {
                Path.Combine(AppContext.BaseDirectory, "Saves"),
                Path.Combine(Directory.GetCurrentDirectory(), "Saves")
            };

            try
            {
                foreach (string origen in posiblesOrigenes.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!Directory.Exists(origen) ||
                        string.Equals(origen, Path.GetFullPath(repositorioJson.Carpeta), StringComparison.OrdinalIgnoreCase))
                        continue;

                    foreach (string archivo in Directory.GetFiles(origen, "*.json"))
                    {
                        string destino = Path.Combine(repositorioJson.Carpeta, Path.GetFileName(archivo));
                        if (!File.Exists(destino))
                            File.Copy(archivo, destino);
                    }
                }
                File.WriteAllText(marca, "");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.Escribir("No se pudieron importar partidas antiguas", ex);
            }
        }

        private readonly List<Control> controlesBloqueados = new();

        /// <summary>
        /// Desactiva solo los controles interactivos de la pantalla de perfiles (botones,
        /// tabla, campos) durante una operación. Los rótulos y contenedores quedan activos
        /// para que el texto no se vea atenuado mientras se espera al almacenamiento.
        /// </summary>
        private void BloquearControlesPerfiles(bool bloquear)
        {
            if (!bloquear)
            {
                foreach (var control in controlesBloqueados)
                    if (!control.IsDisposed) control.Enabled = true;
                controlesBloqueados.Clear();
                return;
            }

            controlesBloqueados.Clear();
            Recorrer(pnlPerfiles);

            void Recorrer(Control padre)
            {
                foreach (Control hijo in padre.Controls)
                {
                    if (hijo is Label || hijo is PictureBox || hijo is AudioControl) continue;
                    if (hijo is GroupBox || hijo is Panel)
                    {
                        Recorrer(hijo);
                        continue;
                    }
                    if (hijo.Enabled)
                    {
                        hijo.Enabled = false;
                        controlesBloqueados.Add(hijo);
                    }
                }
            }
        }

        /// <summary>
        /// Ejecuta una operación de almacenamiento sin congelar la ventana: bloquea la
        /// pantalla de perfiles mientras dura e informa de los fallos.
        /// </summary>
        private async Task EjecutarOcupadoAsync(Func<Task> accion)
        {
            if (operacionEnCurso) return;
            operacionEnCurso = true;
            BloquearControlesPerfiles(true);
            UseWaitCursor = true;
            try
            {
                await accion();
            }
            catch (Exception ex) when (EsErrorDeAlmacen(ex))
            {
                Log.Escribir("Operación de perfiles", ex);
                if (!IsDisposed)
                {
                    NexusDialog.Mostrar($"No se pudo completar la operación.\n\nDetalle:\n{ex.Message}",
                        "ERROR DE PERSISTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                operacionEnCurso = false;
                if (!IsDisposed)
                {
                    BloquearControlesPerfiles(false);
                    UseWaitCursor = false;
                }
            }
        }

        private static bool EsErrorDeAlmacen(Exception ex)
            => ex is DbException || ex is IOException || ex is UnauthorizedAccessException ||
               ex is InvalidOperationException || ex is ArgumentException || ex is TimeoutException;

        private void MostrarEstado(string texto, Color color)
        {
            lblEstadoSql.Text = texto;
            lblEstadoSql.ForeColor = color;
        }

        private void DescribirConexion()
        {
            lblDetalleMotor.Text = $"Conexión SQL configurada — {ConnectionSettings.Describir(cadenaConexionSql)}\n" +
                "Para crear o actualizar la base: powershell -ExecutionPolicy Bypass -File .\\database\\run_scripts.ps1";
        }

        // =====================================================================
        // 1.1 MOTOR DE PERSISTENCIA
        // =====================================================================
        private async void CambiarModoPersistencia(ModoPersistencia nuevoModo)
        {
            if (cambiandoModo) return;

            await EjecutarOcupadoAsync(async () =>
            {
                if (nuevoModo == ModoPersistencia.SqlServer)
                    await ActivarModoSqlAsync();
                else
                    ActivarModoJson();

                await RefrescarTablaPerfilesAsync();
            });
        }

        private void ActivarModoJson()
        {
            cambiandoModo = true;
            rbPersistenciaJson.Checked = true;
            cambiandoModo = false;

            modoActualPersistencia = ModoPersistencia.JsonLocal;
            btnAdminPreguntas.Enabled = false;
            bancoPreguntas.RestaurarBancoLocal();
            MostrarEstado("ESTADO: Modo JSON Activo (%LocalAppData%\\NEXUS\\Saves)", Color.Cyan);
        }

        private async Task ActivarModoSqlAsync()
        {
            MostrarEstado("ESTADO: Conectando con SQL Server…", Color.Gold);

            SqlSession sesion = new SqlSession(cadenaConexionSql);
            EstadoConexion estado = await sesion.ComprobarAsync();
            if (!estado.Correcta)
            {
                ActivarModoJson();
                NexusDialog.Mostrar(
                    $"No se pudo usar Microsoft SQL Server.\n\nDetalle técnico:\n{estado.Mensaje}\n\n" +
                    "Verifica que el servicio esté activo y que la base se haya creado o actualizado con 'database/run_scripts.ps1'.",
                    "CONEXIÓN SQL SERVER", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            repositorioSql = new SqlGameRepository(sesion);
            preguntasSql = new SqlQuestionRepository(sesion);
            modoActualPersistencia = ModoPersistencia.SqlServer;
            MostrarEstado($"ESTADO: SQL Server activo | {estado.BaseDatos} en {estado.Servidor}", Color.SpringGreen);
            btnAdminPreguntas.Enabled = estado.PuedeAdministrarPreguntas;

            await RecargarPreguntasSqlAsync();

            if (await guardador.SincronizarPendientesAsync(repositorioSql) > 0)
                await guardador.EsperarAsync(EsperaCorta);
        }

        private async Task RecargarPreguntasSqlAsync()
        {
            try
            {
                bancoPreguntas.CargarPreguntasDesdeLista(await preguntasSql.ListarActivasAsync());
            }
            catch (DbException ex)
            {
                // El juego conserva las preguntas incluidas en la aplicación.
                Log.Escribir("No se pudieron leer las preguntas", ex);
            }
        }

        private async void BtnProbarSql_Click(object sender, EventArgs e)
        {
            await EjecutarOcupadoAsync(async () =>
            {
                EstadoConexion estado = await new SqlSession(cadenaConexionSql).ComprobarAsync();
                string detalle = $"{ConnectionSettings.Describir(cadenaConexionSql)}\n\n{estado.Mensaje}";
                NexusDialog.Mostrar(
                    (estado.Correcta ? "Conexión exitosa a Microsoft SQL Server.\n\n" : "No se pudo usar SQL Server.\n\n") + detalle,
                    estado.Correcta ? "VERIFICACIÓN DE CONEXIÓN SQL" : "ERROR DE CONEXIÓN SQL",
                    MessageBoxButtons.OK,
                    estado.Correcta ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            });
        }

        private void BtnConfigSql_Click(object sender, EventArgs e)
        {
            using NexusForm frmConfig = new NexusForm
            {
                Text = "CONFIGURACIÓN DE CONEXIÓN SQL SERVER",
                AreaContenido = new Size(604, 262),
                BackColor = Color.FromArgb(20, 24, 32),
                ForeColor = Color.White
            };

            Label Etiqueta(string texto, int y) => new Label
            {
                Text = texto,
                Bounds = new Rectangle(20, y, 560, 22),
                ForeColor = Color.Cyan,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold)
            };

            TextBox Caja(int y) => new TextBox
            {
                Bounds = new Rectangle(20, y, 560, 28),
                BackColor = Color.FromArgb(30, 36, 48),
                ForeColor = Color.SpringGreen,
                Font = new Font("Consolas", 9.5F)
            };

            TextBox txtCadena = Caja(40);
            TextBox txtClave = Caja(106);
            txtClave.UseSystemPasswordChar = true;

            try
            {
                (txtCadena.Text, txtClave.Text) = ConnectionSettings.Separar(cadenaConexionSql);
            }
            catch (ArgumentException)
            {
                txtCadena.Text = ConnectionSettings.CadenaPorDefecto;
            }

            Label lblAviso = new Label
            {
                Text = "La configuración se guarda cifrada para tu cuenta de Windows.",
                Bounds = new Rectangle(20, 142, 560, 22),
                ForeColor = Color.FromArgb(140, 165, 195),
                Font = new Font("Consolas", 8.5F)
            };

            NexusButton btnDefecto = CrearBotonInteractivo("RESTAURAR DEFECTO", new Rectangle(20, 190, 170, 35), Color.FromArgb(50, 60, 75));
            btnDefecto.Click += (s, ev) =>
            {
                txtCadena.Text = ConnectionSettings.CadenaPorDefecto;
                txtClave.Clear();
            };

            NexusButton btnGuardar = CrearBotonInteractivo("GUARDAR Y APLICAR", new Rectangle(390, 190, 190, 35), Color.FromArgb(0, 160, 110));
            btnGuardar.Click += (s, ev) =>
            {
                if (string.IsNullOrWhiteSpace(txtCadena.Text))
                {
                    NexusDialog.Mostrar("La cadena de conexión no puede estar vacía.", "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    string nueva = ConnectionSettings.Unir(txtCadena.Text.Trim(), txtClave.Text);
                    ConnectionSettings.Guardar(nueva);
                    cadenaConexionSql = nueva;
                }
                catch (Exception ex) when (EsErrorDeAlmacen(ex) || ex is System.Security.Cryptography.CryptographicException)
                {
                    NexusDialog.Mostrar($"No se pudo aplicar la cadena de conexión.\n\n{ex.Message}", "ADVERTENCIA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DescribirConexion();
                frmConfig.DialogResult = DialogResult.OK;
                frmConfig.Close();
            };

            frmConfig.Contenido.Controls.AddRange(new Control[]
            {
                Etiqueta("Cadena de conexión ADO.NET (sin la contraseña):", 12), txtCadena,
                Etiqueta("Contraseña (solo autenticación de SQL Server):", 78), txtClave,
                lblAviso, btnDefecto, btnGuardar
            });

            // Con el modo SQL activo, la nueva cadena se aplica reconectando.
            if (MostrarModal(frmConfig) == DialogResult.OK && modoActualPersistencia == ModoPersistencia.SqlServer)
                CambiarModoPersistencia(ModoPersistencia.SqlServer);
        }

        private void BtnAdminPreguntas_Click(object sender, EventArgs e)
        {
            if (modoActualPersistencia != ModoPersistencia.SqlServer || preguntasSql == null) return;

            using (QuestionAdminForm editor = new QuestionAdminForm(preguntasSql))
                MostrarModal(editor);

            _ = EjecutarOcupadoAsync(RecargarPreguntasSqlAsync);
        }

        private async void BtnMigrarJsonASql_Click(object sender, EventArgs e)
        {
            await EjecutarOcupadoAsync(async () =>
            {
                SqlSession sesion = new SqlSession(cadenaConexionSql);
                EstadoConexion estado = await sesion.ComprobarAsync();
                if (!estado.Correcta)
                {
                    NexusDialog.Mostrar($"No se puede migrar: SQL Server no está disponible.\nDetalle: {estado.Mensaje}", "ERROR SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                List<ResumenPerfil> locales = await repositorioJson.ListarAsync();
                if (locales.Count == 0)
                {
                    NexusDialog.Mostrar("No se encontraron archivos JSON de guardado en el almacenamiento local.", "MIGRACIÓN", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SqlGameRepository destino = new SqlGameRepository(sesion);
                var existentes = new List<DatosPartida>();
                int migrados = 0;
                int errores = locales.Count(p => p.Dañado);

                foreach (ResumenPerfil perfil in locales.Where(p => !p.Dañado))
                {
                    try
                    {
                        DatosPartida local = await repositorioJson.CargarAsync(perfil.Nombre);
                        string problema = ReglasNombre.Validar(local?.Jugador.Nombre);
                        if (problema != null || local.Jugador.Edad < ReglasNombre.EdadMinima)
                        {
                            errores++;
                            continue;
                        }

                        if (await destino.CrearAsync(local, false) == ResultadoGuardado.YaExiste)
                            existentes.Add(local);
                        else
                            migrados++;
                    }
                    catch (Exception ex) when (EsErrorDeAlmacen(ex))
                    {
                        Log.Escribir($"Migración de '{perfil.Nombre}'", ex);
                        errores++;
                    }
                }

                int conservados = existentes.Count;
                if (existentes.Count > 0 && NexusDialog.Mostrar(
                        $"Estos perfiles ya existen en SQL Server:\n\n{string.Join("\n", existentes.Select(p => "• " + p.Jugador.Nombre))}\n\n" +
                        "¿Reemplazarlos con la partida local? Se perderá el progreso guardado en el servidor.",
                        "PERFILES EXISTENTES", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, preferirNo: true) == DialogResult.Yes)
                {
                    foreach (DatosPartida local in existentes)
                    {
                        await guardador.DescartarAsync(destino, local.Jugador.Nombre, EsperaAlDescartar);
                        await destino.CrearAsync(local, true);
                        migrados++;
                        conservados--;
                    }
                }

                NexusDialog.Mostrar(
                    $"Migración terminada.\n\nPartidas importadas a SQL Server: {migrados}\n" +
                    $"Perfiles del servidor conservados: {conservados}\nArchivos con errores u omitidos: {errores}",
                    "SINCRONIZACIÓN MULTIVERSAL", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (modoActualPersistencia == ModoPersistencia.SqlServer)
                    await RefrescarTablaPerfilesAsync();
            });
        }

        // =====================================================================
        // 1.2 TABLA, CARGA, REGISTRO Y PURGA
        // =====================================================================
        private async Task RefrescarTablaPerfilesAsync()
        {
            IGameRepository repositorio = RepositorioActivo;
            List<ResumenPerfil> lista;
            try
            {
                lista = await repositorio.ListarAsync();
            }
            catch (Exception ex) when (EsErrorDeAlmacen(ex))
            {
                Log.Escribir("Lista de perfiles", ex);
                perfiles = new List<ResumenPerfil>();
                dgvPerfiles.Rows.Clear();
                dgvPerfiles.Rows.Add($"[ERROR: {ex.Message}]", "-", "-", "-", "-", "-", "-");
                return;
            }

            perfiles = lista;
            dgvPerfiles.Rows.Clear();
            string sufijo = repositorio == repositorioJson ? "" : " [SQL]";
            foreach (ResumenPerfil p in perfiles)
            {
                if (p.Dañado)
                {
                    dgvPerfiles.Rows.Add($"[CORRUPTO: {p.Nombre}]", "-", "-", "-", "-", "-", "-");
                    continue;
                }

                dgvPerfiles.Rows.Add(
                    p.Nombre + sufijo,
                    $"{p.Edad} años",
                    $"Nv. {p.Nivel} ({p.Experiencia}/100)",
                    $"{p.Vida}/{p.VidaMax}",
                    $"{p.Energia}/{p.EnergiaMax}",
                    p.Realidad,
                    $"{p.Estabilidad}%");
            }
        }

        private ResumenPerfil PerfilSeleccionado()
        {
            if (dgvPerfiles.SelectedRows.Count == 0) return null;
            int indice = dgvPerfiles.SelectedRows[0].Index;
            return indice >= 0 && indice < perfiles.Count ? perfiles[indice] : null;
        }

        private async void BtnCargarPerfil_Click(object sender, EventArgs e)
        {
            ResumenPerfil perfil = PerfilSeleccionado();
            if (perfil == null)
            {
                NexusDialog.Mostrar("Selecciona un perfil en la tabla para cargarlo.", "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (perfil.Dañado)
            {
                NexusDialog.Mostrar("El registro seleccionado está dañado y no puede sincronizarse.", "ERROR DE DATOS", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await EjecutarOcupadoAsync(async () =>
            {
                IGameRepository repositorio = RepositorioActivo;
                await guardador.EsperarAsync(EsperaCorta);
                DatosPartida pendiente = await guardador.LeerPendienteAsync(repositorio, perfil.Nombre);
                DatosPartida cargada;

                try
                {
                    cargada = await repositorio.CargarAsync(perfil.Nombre);
                }
                catch (Exception ex) when (pendiente != null && EsErrorDeAlmacen(ex))
                {
                    Log.Escribir("Carga con copia local", ex);
                    if (NexusDialog.Mostrar(
                            $"No se pudo leer la partida del servidor.\n{ex.Message}\n\n" +
                            "Hay una copia local sin sincronizar. ¿Continuar con ella?",
                            "SIN CONEXIÓN", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        EntrarAlSimulador(pendiente, repositorio, $"[SISTEMA]: Perfil de {pendiente.Jugador.Nombre} abierto desde la copia local pendiente.");
                    }
                    return;
                }

                if (cargada == null)
                {
                    await guardador.DescartarAsync(repositorio, perfil.Nombre, TimeSpan.Zero);
                    NexusDialog.Mostrar("Ese perfil ya no existe.", "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    await RefrescarTablaPerfilesAsync();
                    return;
                }

                // Un guardado que no llegó a confirmarse es más reciente que el almacén.
                if (pendiente != null && pendiente.Revision > cargada.Revision)
                {
                    cargada = pendiente;
                    guardador.Encolar(repositorio, pendiente);
                }
                else if (pendiente != null)
                {
                    await guardador.DescartarAsync(repositorio, perfil.Nombre, TimeSpan.Zero);
                }

                EntrarAlSimulador(cargada, repositorio,
                    $"[SISTEMA]: Perfil de {cargada.Jugador.Nombre} recuperado exitosamente vía {repositorio.Origen}.");
            });
        }

        private async void BtnCrearPerfil_Click(object sender, EventArgs e)
        {
            string nombre = ReglasNombre.Normalizar(txtNuevoNombre.Text);
            string problema = ReglasNombre.Validar(nombre);
            if (problema != null)
            {
                NexusDialog.Mostrar(problema, "VERIFICACIÓN BIOMÉTRICA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int edad = numNuevaEdad.Value;

            await EjecutarOcupadoAsync(async () =>
            {
                IGameRepository repositorio = RepositorioActivo;
                bool reemplazar = false;

                string existente = await repositorio.BuscarExistenteAsync(nombre);
                if (existente != null)
                {
                    if (NexusDialog.Mostrar(
                            $"Ya existe un perfil '{existente}'.\n\nSi continúas, se borrará su progreso y se creará uno nuevo.\n¿Reemplazarlo?",
                            "PERFIL EXISTENTE", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, preferirNo: true) != DialogResult.Yes)
                        return;

                    reemplazar = true;
                    await guardador.DescartarAsync(repositorio, existente, EsperaAlDescartar);
                }

                DatosPartida nueva = DatosPartida.Nueva(nombre, edad);
                if (await repositorio.CrearAsync(nueva, reemplazar) == ResultadoGuardado.YaExiste)
                {
                    NexusDialog.Mostrar("Ese nombre acaba de registrarse. Elige otro.", "PERFIL EXISTENTE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    await RefrescarTablaPerfilesAsync();
                    return;
                }

                txtNuevoNombre.Clear();
                EntrarAlSimulador(nueva, repositorio,
                    $"[ACCESO CONCEDIDO]: Bienvenido, Explorador {nueva.Jugador.Nombre} ({edad} años). " +
                    $"Anclaje establecido en {nueva.RealidadActual.Nombre} (Persistencia: {repositorio.Origen}).");
                Sonar(NexusSound.Save, 150);
            });
        }

        private async void BtnPurgarPerfil_Click(object sender, EventArgs e)
        {
            ResumenPerfil perfil = PerfilSeleccionado();
            if (perfil == null) return;

            if (NexusDialog.Mostrar($"¿Confirmas la purga definitiva del registro de '{perfil.Nombre}' del multiverso?",
                    "PURGA DE DATOS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, preferirNo: true) != DialogResult.Yes)
                return;

            await EjecutarOcupadoAsync(async () =>
            {
                IGameRepository repositorio = RepositorioActivo;
                if (perfil.Dañado)
                {
                    repositorioJson.EliminarArchivo(perfil.Archivo);
                }
                else
                {
                    // Primero se cancelan los guardados en cola para que no lo vuelvan a crear.
                    await guardador.DescartarAsync(repositorio, perfil.Nombre, EsperaAlDescartar);
                    await repositorio.EliminarAsync(perfil.Nombre);
                }

                await RefrescarTablaPerfilesAsync();
            });
        }

        // =====================================================================
        // 1.3 GUARDADO EN SEGUNDO PLANO
        // =====================================================================
        private void GuardarConSonido(int retardoMs = 0)
        {
            if (GuardarJuego()) Sonar(NexusSound.Save, retardoMs);
        }

        /// <summary>Anota que hay cambios menores; se agrupan en el siguiente guardado.</summary>
        private void MarcarCambios() => cambiosSinGuardar = true;

        /// <summary>Entrega una copia de la partida al coordinador y regresa de inmediato.</summary>
        private bool GuardarJuego()
        {
            if (partida == null || repositorioSesion == null) return false;

            cambiosSinGuardar = false;
            partida.Revision++;
            guardador.Encolar(repositorioSesion, partida);
            return true;
        }

        private void Guardador_Aviso(AvisoGuardado aviso)
        {
            if (!IsHandleCreated || IsDisposed) return;

            try
            {
                BeginInvoke(new Action(() => MostrarAvisoGuardado(aviso)));
            }
            catch (InvalidOperationException)
            {
                // La ventana se cerró entre la comprobación y el aviso.
            }
        }

        private void MostrarAvisoGuardado(AvisoGuardado aviso)
        {
            string mensaje = null;
            Color color = Color.Coral;

            switch (aviso.Tipo)
            {
                case TipoAviso.Pendiente:
                    guardadoPendiente = true;
                    Log.Escribir($"Guardado pendiente de '{aviso.Nombre}'", new IOException(aviso.Detalle));
                    mensaje = $"[GUARDADO PENDIENTE]: Sin acceso al almacén. El progreso de {aviso.Nombre} quedó en una copia local y se sincronizará.";
                    break;
                case TipoAviso.Descartado:
                    mensaje = $"[GUARDADO]: No se aplicó el cambio de {aviso.Nombre}: {aviso.Detalle}.";
                    break;
                case TipoAviso.Guardado when guardadoPendiente:
                    guardadoPendiente = false;
                    mensaje = $"[GUARDADO]: Progreso de {aviso.Nombre} sincronizado.";
                    color = Color.SpringGreen;
                    break;
            }

            if (mensaje == null) return;
            if (partida != null) AgregarLog(mensaje, color);
            else MostrarEstado(mensaje, color);
        }

        // =====================================================================
        // 1.4 ENTRADA Y SALIDA DEL SIMULADOR
        // =====================================================================
        private void EntrarAlSimulador(DatosPartida cargada, IGameRepository repositorio, string mensajeInicial)
        {
            cargada.Normalizar();
            partida = cargada;
            repositorioSesion = repositorio;

            enjambreIris.Clear();
            enjambreIris.Enqueue(new EntidadIris("Cazador-Alfa"));
            enjambreIris.Enqueue(new EntidadIris("Purificador-Omega"));
            irisActual = enjambreIris.Peek();

            pnlPerfiles.Visible = false;
            pnlJuego.Visible = true;
            rtbLog.Clear();
            AgregarLog(mensajeInicial, Color.SpringGreen);
            AgregarLog(enExpedicion
                ? "Expedición reanudada en el punto donde la dejaste."
                : "Modo Campamento activo.", Color.Cyan);

            visualPx = px;
            visualPy = py;
            particulas.Clear();
            textosFlotantes.Clear();
            anguloJugador = anguloObjetivo = 0f;
            modoExploracionAnterior = enExpedicion; // Cargar no cuenta como cambio de modo.
            // Cargar un perfil con I.R.I.S. ya despierta no dispara la alerta.
            estadoIrisAnterior = realidadAsignada.Estabilidad > 50 ? EstadoIris.Dormida : EstadoIris.Acechando;

            ActualizarHUD();
            canvasMapa.Invalidate();
            timerIris.Start();
            timerAnimacion.Start();
            timerGuardado.Start();
            this.Focus();

            // Un combate interrumpido se retoma: cerrar el juego no sirve para evitarlo.
            if (enExpedicion && partida.Expedicion.CombatePendiente && realidadAsignada.MapaLocal[py, px] == 'Ж')
                BeginInvoke(new Action(ReanudarCombate));
        }

        private void CerrarSesion()
        {
            timerIris.Stop();
            timerAnimacion.Stop();
            timerGuardado.Stop();
            particulas.Clear();
            textosFlotantes.Clear();
            partida = null;
            repositorioSesion = null;
            irisActual = null;
        }

        private async void DesconectarYVolverAPerfiles()
        {
            if (partida == null || enExpedicion) return;

            GuardarConSonido();
            CerrarSesion();
            pnlJuego.Visible = false;
            pnlPerfiles.Visible = true;

            await EjecutarOcupadoAsync(async () =>
            {
                await guardador.EsperarAsync(EsperaCorta);
                await RefrescarTablaPerfilesAsync();
            });
        }

        private async void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!cierreConfirmado)
            {
                if (!cerrando)
                {
                    cerrando = true;
                    GuardarJuego();
                    CerrarSesion();
                }

                // La copia local ya está en disco; se espera un momento a que llegue al almacén.
                if (guardador.HayTrabajo && e.CloseReason != CloseReason.WindowsShutDown)
                {
                    e.Cancel = true;
                    if (!Enabled) return;
                    Enabled = false;
                    UseWaitCursor = true;
                    await guardador.EsperarAsync(EsperaAlCerrar);
                    cierreConfirmado = true;
                    BeginInvoke(new Action(Close));
                    return;
                }
            }

            guardador.Aviso -= Guardador_Aviso;
            timerGuardado?.Dispose();
            timerAnimacion?.Dispose();
            logoPerfilesImg?.Dispose();
            renderizador.Dispose();
        }
    }
}
