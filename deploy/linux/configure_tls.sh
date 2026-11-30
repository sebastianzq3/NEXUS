#!/usr/bin/env bash
# Instala un certificado en SQL Server y exige conexiones cifradas.
#
#   sudo ./configure_tls.sh nexus-db.mi-red.local 192.168.1.50
#       genera un certificado autofirmado (red académica) para ese nombre e IP
#   sudo CERT=/ruta/cert.pem CLAVE=/ruta/cert.key ./configure_tls.sh
#       usa un certificado emitido por una autoridad
#
# Con el certificado autofirmado, cada PC debe confiar en él (importar el .cer en
# «Entidades de certificación raíz de confianza»).
set -euo pipefail
source "$(dirname "$0")/common.sh"

exigir_root
[ -x /opt/mssql/bin/mssql-conf ] || error "SQL Server no está instalado."

temporal="$(mktemp -d)"
trap 'rm -rf "$temporal"' EXIT

if [ -n "${CERT:-}" ] && [ -n "${CLAVE:-}" ]; then
    cp "$CERT" "$temporal/mssql.pem"
    cp "$CLAVE" "$temporal/mssql.key"
else
    nombre="${1:-}"
    direccion="${2:-}"
    [[ "$nombre" =~ ^[A-Za-z0-9.-]+$ ]] || error "indica el nombre del servidor."
    [[ "$direccion" =~ ^[0-9.]+$ ]] || error "indica la dirección IP del servidor."
    openssl req -x509 -nodes -newkey rsa:2048 -sha256 -days 365 \
        -subj "/CN=$nombre" \
        -addext "subjectAltName=DNS:$nombre,IP:$direccion" \
        -addext "extendedKeyUsage=serverAuth" \
        -addext "keyUsage=digitalSignature,keyEncipherment" \
        -keyout "$temporal/mssql.key" -out "$temporal/mssql.pem"
fi

install -o mssql -g mssql -m 600 "$temporal/mssql.pem" /etc/ssl/certs/mssql-nexus.pem
install -o mssql -g mssql -m 600 "$temporal/mssql.key" /etc/ssl/private/mssql-nexus.key

/opt/mssql/bin/mssql-conf set network.tlscert /etc/ssl/certs/mssql-nexus.pem
/opt/mssql/bin/mssql-conf set network.tlskey /etc/ssl/private/mssql-nexus.key
/opt/mssql/bin/mssql-conf set network.forceencryption 1
systemctl restart mssql-server

# Copia pública del certificado para los equipos cliente.
openssl x509 -in /etc/ssl/certs/mssql-nexus.pem -outform der -out "$REPO_DIR/nexus-db.cer"
echo "Certificado público para los clientes: $REPO_DIR/nexus-db.cer"
