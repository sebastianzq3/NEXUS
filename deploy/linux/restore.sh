#!/usr/bin/env bash
# Comprueba o restaura una copia de seguridad.
#
#   sudo ./restore.sh --comprobar /var/opt/mssql/backup/NexusDB_AAAAMMDD_HHMMSS.bak
#   sudo ./restore.sh /var/opt/mssql/backup/NexusDB_AAAAMMDD_HHMMSS.bak
#
# --comprobar restaura en una base aparte y la elimina; no toca NexusDB.
set -euo pipefail
source "$(dirname "$0")/common.sh"

exigir_root
exigir_sqlcmd

script=restore.sql
if [ "${1:-}" = "--comprobar" ]; then
    script=restore_test.sql
    shift
fi

copia="${1:-}"
[ -f "$copia" ] || error "indica una copia existente."
[[ "$copia" != *"'"* ]] || error "la ruta no puede contener comillas."

if [ "$script" = restore.sql ]; then
    read -r -p "Se REEMPLAZARÁ NexusDB con $copia. Escribe RESTAURAR: " respuesta
    [ "$respuesta" = "RESTAURAR" ] || error "restauración cancelada."
fi

pedir_sa
export NEXUS_COPIA="$(readlink -f "$copia")"
ejecutar_sql "$REPO_DIR/deploy/sql/$script"
