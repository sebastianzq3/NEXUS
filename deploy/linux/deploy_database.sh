#!/usr/bin/env bash
# Crea o actualiza NexusDB y comprueba el resultado. No elimina datos.
#
#   ./deploy_database.sh
set -euo pipefail
source "$(dirname "$0")/common.sh"

exigir_sqlcmd
pedir_sa

for script in 01_create_database 02_create_tables 03_stored_procedures 04_seed_questions 06_security; do
    echo "== $script"
    ejecutar_sql "$REPO_DIR/database/$script.sql"
done

echo "== Comprobación"
ejecutar_sql "$REPO_DIR/deploy/sql/server_check.sql"

echo
echo "NexusDB lista. Crea las cuentas de los jugadores con ./create_player.sh <usuario>"
