# Funciones compartidas por los scripts de despliegue (se carga con «source»).

REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
SQLCMD="${SQLCMD:-/opt/mssql-tools18/bin/sqlcmd}"
SERVIDOR="${NEXUS_SERVIDOR:-localhost}"

error() { echo "ERROR: $*" >&2; exit 1; }

exigir_root() {
    [ "$(id -u)" -eq 0 ] || error "ejecuta este script con sudo."
}

exigir_sqlcmd() {
    [ -x "$SQLCMD" ] || error "no se encontró sqlcmd en $SQLCMD. Ejecuta antes install_sqlserver.sh."
}

# Pide la contraseña de 'sa' sin mostrarla. sqlcmd la lee de SQLCMDPASSWORD,
# así no aparece en la lista de procesos.
pedir_sa() {
    if [ -z "${SQLCMDPASSWORD:-}" ]; then
        read -r -s -p "Contraseña de 'sa': " SQLCMDPASSWORD
        echo
    fi
    export SQLCMDPASSWORD
}

# -b detiene ante errores, -I activa QUOTED_IDENTIFIER, -f lee UTF-8.
# -C acepta el certificado autofirmado: la conexión es local.
ejecutar_sql() {
    "$SQLCMD" -S "$SERVIDOR" -U "${NEXUS_ADMIN:-sa}" -C -b -I -f 65001 -i "$1"
}

# Contraseña nueva, escrita dos veces.
pedir_clave_nueva() {
    local repetida
    read -r -s -p "$1: " CLAVE_NUEVA; echo
    read -r -s -p "Repite la contraseña: " repetida; echo
    [ "$CLAVE_NUEVA" = "$repetida" ] || error "las contraseñas no coinciden."
    [ "${#CLAVE_NUEVA}" -ge 12 ] || error "usa al menos 12 caracteres."
}
