#!/usr/bin/env bash
# Instala SQL Server 2025 Express y sus herramientas en Ubuntu Server 24.04 y
# configura el cortafuegos.
#
#   sudo RED_CLIENTES=192.168.1.0/24 RED_ADMIN=192.168.1.10 ./install_sqlserver.sh
#
# RED_CLIENTES  red desde la que se conectan los jugadores (puerto 1433)
# RED_ADMIN     equipo o red del administrador (puerto 22)
#
# Órdenes tomadas de la guía de Microsoft:
# https://learn.microsoft.com/sql/linux/quickstart-install-connect-ubuntu
set -euo pipefail
source "$(dirname "$0")/common.sh"

exigir_root
: "${RED_CLIENTES:?Define RED_CLIENTES, por ejemplo 192.168.1.0/24}"
: "${RED_ADMIN:?Define RED_ADMIN, por ejemplo 192.168.1.10}"

. /etc/os-release
[ "$ID" = "ubuntu" ] && [ "$VERSION_ID" = "24.04" ] || error "este script está preparado para Ubuntu 24.04."

echo "SQL Server y sus herramientas tienen términos de licencia de Microsoft:"
echo "  https://go.microsoft.com/fwlink/?linkid=857698"
read -r -p "Escribe ACEPTO si los aceptas: " respuesta
[ "$respuesta" = "ACEPTO" ] || error "instalación cancelada."

pedir_clave_nueva "Contraseña para la cuenta administradora 'sa'"

echo "== Paquetes base"
apt-get update
apt-get install -y curl gpg ufw openssh-server qemu-guest-agent cron

echo "== Repositorios de Microsoft"
curl -fsSL https://packages.microsoft.com/keys/microsoft.asc | gpg --batch --yes --dearmor -o /usr/share/keyrings/microsoft-prod.gpg
curl -fsSL https://packages.microsoft.com/config/ubuntu/24.04/mssql-server-2025.list > /etc/apt/sources.list.d/mssql-server-2025.list
curl -fsSL https://packages.microsoft.com/config/ubuntu/24.04/prod.list > /etc/apt/sources.list.d/mssql-release.list
apt-get update

echo "== SQL Server 2025 Express"
apt-get install -y mssql-server
MSSQL_SA_PASSWORD="$CLAVE_NUEVA" MSSQL_PID='Express' /opt/mssql/bin/mssql-conf -n setup accept-eula

# Deja memoria libre al sistema en una máquina de 4 GB.
/opt/mssql/bin/mssql-conf set memory.memorylimitmb "${MEMORIA_SQL_MB:-2560}"
systemctl enable mssql-server
systemctl restart mssql-server

echo "== Herramientas de línea de órdenes"
ACCEPT_EULA=Y apt-get install -y mssql-tools18 unixodbc-dev

echo "== Cortafuegos"
ufw default deny incoming
ufw default allow outgoing
ufw allow from "$RED_ADMIN" to any port 22 proto tcp
ufw allow from "$RED_CLIENTES" to any port 1433 proto tcp
ufw --force enable

systemctl status mssql-server --no-pager
echo
echo "Instalación terminada. Siguiente paso: ./deploy_database.sh"
