#!/usr/bin/env bash
# Copia de seguridad de NexusDB (SQL Server Express no incluye programador).
#
#   sudo ./backup.sh              hace una copia ahora
#   sudo ./backup.sh --programar  la repite cada día a las 02:30
#
# Las copias quedan en /var/opt/mssql/backup y se conservan 14 días. Conviene
# copiarlas además fuera de la máquina virtual.
set -euo pipefail
source "$(dirname "$0")/common.sh"

DESTINO=/var/opt/mssql/backup
CREDENCIAL=/etc/nexus/backup.password
DIAS="${NEXUS_DIAS:-14}"

exigir_root
exigir_sqlcmd

if [ -z "${SQLCMDPASSWORD:-}" ] && [ -r "$CREDENCIAL" ]; then
    SQLCMDPASSWORD="$(cat "$CREDENCIAL")"
fi
pedir_sa

install -d -o mssql -g mssql -m 750 "$DESTINO"

if [ "${1:-}" = "--programar" ]; then
    # La contraseña queda en un archivo que solo puede leer root.
    install -d -m 700 /etc/nexus
    (umask 077 && printf '%s' "$SQLCMDPASSWORD" > "$CREDENCIAL")
    printf '30 2 * * * root bash "%s" >> /var/log/nexus-backup.log 2>&1\n' "$(readlink -f "$0")" > /etc/cron.d/nexus-backup
    chmod 644 /etc/cron.d/nexus-backup
    echo "Copia diaria programada (02:30). Haciendo la primera ahora..."
fi

export NEXUS_COPIA="$DESTINO/NexusDB_$(date +%Y%m%d_%H%M%S).bak"
ejecutar_sql "$REPO_DIR/deploy/sql/backup.sql"

find "$DESTINO" -maxdepth 1 -name 'NexusDB_*.bak' -mtime +"$DIAS" -delete
