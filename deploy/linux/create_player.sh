#!/usr/bin/env bash
# Crea (o cambia la contraseña de) la cuenta de un jugador. Cada cuenta ve solo
# sus propios perfiles.
#
#   ./create_player.sh ana
#   ./create_player.sh profe nexus_editor    # además administra preguntas
set -euo pipefail
source "$(dirname "$0")/common.sh"

usuario="${1:-}"
rol="${2:-nexus_app}"
[[ "$usuario" =~ ^[A-Za-z][A-Za-z0-9_]{2,59}$ ]] || error "usuario no válido (3 a 60 letras, números o _)."
[[ "$rol" == "nexus_app" || "$rol" == "nexus_editor" ]] || error "el rol debe ser nexus_app o nexus_editor."

exigir_sqlcmd
pedir_sa
pedir_clave_nueva "Contraseña para '$usuario'"

export NEXUS_USUARIO="$usuario"
export NEXUS_ROL="$rol"
# Dentro de una cadena SQL la comilla simple se duplica.
comilla="'"
export NEXUS_CLAVE="${CLAVE_NUEVA//$comilla/$comilla$comilla}"

ejecutar_sql "$REPO_DIR/database/07_create_player.sql"
