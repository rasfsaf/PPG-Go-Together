#!/usr/bin/env bash
set -euo pipefail

# PPG Together — Linux Server Capsule Installer
# Supports fresh install, smart re-run (stop -> verify SHA-256 -> update if changed -> start),
# and both interactive & non-interactive usage:
#   sudo bash setup.sh [--port 7777] [--max-rooms 64] [--no-version-check] [--yes|-y]

INSTALL_DIR="/opt/ppgt-server"
SERVICE_NAME="ppgt-server"
SERVICE_USER="ppgt"
CTL_PATH="/usr/local/bin/ppgt-ctl"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SRC_BIN="${SCRIPT_DIR}/PPGT.Server"
SRC_HASH_FILE="${SCRIPT_DIR}/PPGT.Server.sha256"
DST_BIN="${INSTALL_DIR}/PPGT.Server"
DST_HASH_FILE="${INSTALL_DIR}/PPGT.Server.sha256"
CONFIG_FILE="${INSTALL_DIR}/server.json"
UNIT_FILE="/etc/systemd/system/${SERVICE_NAME}.service"

PORT=7777
PORT_EXPLICIT=false
MAX_ROOMS=64
STRICT_VERSION="true"
NON_INTERACTIVE=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --port) PORT="${2:-7777}"; PORT_EXPLICIT=true; shift 2 ;;
    --max-rooms) MAX_ROOMS="${2:-64}"; shift 2 ;;
    --no-version-check) STRICT_VERSION="false"; shift ;;
    -y|--yes|--non-interactive) NON_INTERACTIVE=true; shift ;;
    -h|--help)
      echo "Usage: sudo bash setup.sh [--port 7777] [--max-rooms 64] [--no-version-check] [--yes]"
      exit 0
      ;;
    *) echo "Unknown option: $1"; exit 1 ;;
  esac
done

if [[ "${EUID}" -ne 0 ]]; then
  echo "[ERROR] Please run as root: sudo bash setup.sh"
  exit 1
fi

if [[ ! -f "${SRC_BIN}" ]]; then
  echo "[ERROR] PPGT.Server binary not found in ${SCRIPT_DIR}"
  exit 1
fi

get_sha256() {
  sha256sum "$1" | awk '{print tolower($1)}'
}

# Verify installer payload integrity if PPGT.Server.sha256 is bundled
SRC_HASH="$(get_sha256 "${SRC_BIN}")"
if [[ -f "${SRC_HASH_FILE}" ]]; then
  EXPECTED_SRC_HASH="$(awk '{print tolower($1)}' "${SRC_HASH_FILE}" | tr -d '[:space:]')"
  if [[ -n "${EXPECTED_SRC_HASH}" ]] && [[ "${SRC_HASH}" != "${EXPECTED_SRC_HASH}" ]]; then
    echo "[ERROR] Installer binary checksum mismatch!"
    echo "  Expected: ${EXPECTED_SRC_HASH}"
    echo "  Actual:   ${SRC_HASH}"
    exit 1
  fi
fi

ensure_runtime_deps() {
  if ! id -u "${SERVICE_USER}" >/dev/null 2>&1; then
    echo "[*] Creating system user '${SERVICE_USER}'..."
    useradd --system --no-create-home --shell /usr/sbin/nologin "${SERVICE_USER}"
  fi

  if ! ldconfig -p 2>/dev/null | grep -q 'libssl\.so'; then
    echo "[*] Installing OpenSSL runtime (libssl) for .NET cryptography..."
    if command -v apt-get >/dev/null 2>&1; then
      DEBIAN_FRONTEND=noninteractive apt-get update -qq && DEBIAN_FRONTEND=noninteractive apt-get install -y -qq libssl3 >/dev/null || DEBIAN_FRONTEND=noninteractive apt-get install -y -qq libssl1.1 >/dev/null || true
    elif command -v dnf >/dev/null 2>&1; then
      dnf install -y -q openssl-libs >/dev/null || true
    elif command -v yum >/dev/null 2>&1; then
      yum install -y -q openssl-libs >/dev/null || true
    fi
  fi
}

install_ctl() {
  cat > "${CTL_PATH}" <<'CTL_EOF'
#!/usr/bin/env bash
set -euo pipefail
SERVICE="ppgt-server"
DIR="/opt/ppgt-server"

run_priv() {
  if [[ "${EUID}" -eq 0 ]]; then
    "$@"
  else
    sudo "$@"
  fi
}

case "${1:-status}" in
  status) systemctl status "${SERVICE}" --no-pager ;;
  logs) journalctl -u "${SERVICE}" -n 50 -f ;;
  restart) run_priv systemctl restart "${SERVICE}" && echo "Restarted ${SERVICE}." ;;
  stop) run_priv systemctl stop "${SERVICE}" && echo "Stopped ${SERVICE}." ;;
  start) run_priv systemctl start "${SERVICE}" && echo "Started ${SERVICE}." ;;
  config) cat "${DIR}/server.json" ;;
  port)
    NEW_PORT="${2:-}"
    if ! [[ "${NEW_PORT}" =~ ^[0-9]+$ ]] || (( NEW_PORT < 1 || NEW_PORT > 65535 )); then
      echo "Usage: ppgt-ctl port <1-65535>"; exit 1
    fi
    run_priv sed -i "s/\"TcpPort\": [0-9]*/\"TcpPort\": ${NEW_PORT}/; s/\"UdpPort\": [0-9]*/\"UdpPort\": ${NEW_PORT}/" "${DIR}/server.json"
    run_priv systemctl restart "${SERVICE}"
    echo "Port updated to ${NEW_PORT} and service restarted."
    ;;
  uninstall)
    run_priv systemctl disable --now "${SERVICE}" || true
    run_priv rm -f "/etc/systemd/system/${SERVICE}.service"
    run_priv systemctl daemon-reload
    run_priv rm -rf "${DIR}"
    run_priv rm -f /usr/local/bin/ppgt-ctl
    echo "PPGT Server uninstalled."
    ;;
  *)
    echo "Usage: ppgt-ctl {status|logs|start|stop|restart|config|port <N>|uninstall}"
    exit 1
    ;;
esac
CTL_EOF
  chmod +x "${CTL_PATH}"
}

install_unit() {
  cat > "${UNIT_FILE}" <<EOF
[Unit]
Description=PPG Together Dedicated Server
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
User=${SERVICE_USER}
WorkingDirectory=${INSTALL_DIR}
ExecStart=${DST_BIN}
Restart=always
RestartSec=3
StandardOutput=journal
StandardError=journal

[Install]
WantedBy=multi-user.target
EOF
  systemctl daemon-reload
  systemctl enable "${SERVICE_NAME}" >/dev/null
}

open_firewall() {
  local p="$1"
  if command -v ufw >/dev/null 2>&1 && ufw status 2>/dev/null | grep -q "Status: active"; then
    ufw allow "${p}/tcp" >/dev/null || true
    ufw allow "${p}/udp" >/dev/null || true
    echo "  Opened ${p}/tcp and ${p}/udp in ufw."
  elif command -v firewall-cmd >/dev/null 2>&1 && systemctl is-active --quiet firewalld; then
    firewall-cmd --permanent --add-port="${p}/tcp" >/dev/null || true
    firewall-cmd --permanent --add-port="${p}/udp" >/dev/null || true
    firewall-cmd --reload >/dev/null || true
    echo "  Opened ${p}/tcp and ${p}/udp in firewalld."
  fi
}

detect_public_ip() {
  local ip=""
  for url in "https://api.ipify.org" "https://ifconfig.me/ip" "https://icanhazip.com"; do
    if command -v curl >/dev/null 2>&1; then
      ip="$(curl -fsS -4 --max-time 3 "${url}" 2>/dev/null | tr -d '[:space:]' || true)"
    elif command -v wget >/dev/null 2>&1; then
      ip="$(wget -qO- -T 3 "${url}" 2>/dev/null | tr -d '[:space:]' || true)"
    elif command -v python3 >/dev/null 2>&1; then
      ip="$(python3 -c "import urllib.request; print(urllib.request.urlopen('${url}', timeout=3).read().decode().strip())" 2>/dev/null || true)"
    fi
    if [[ "${ip}" =~ ^([0-9]{1,3}\.){3}[0-9]{1,3}$ ]]; then
      echo "${ip}"
      return 0
    fi
  done
  echo ""
}

read_configured_port() {
  if [[ -f "${CONFIG_FILE}" ]]; then
    local p
    p="$(grep -oE '"TcpPort"[[:space:]]*:[[:space:]]*[0-9]+' "${CONFIG_FILE}" | grep -oE '[0-9]+' | head -n1 || true)"
    if [[ -n "${p}" ]]; then
      echo "${p}"
      return 0
    fi
  fi
  echo "${PORT}"
}

print_connection_banner() {
  local active_port
  active_port="$(read_configured_port)"
  local pub_ip
  pub_ip="$(detect_public_ip)"

  echo ""
  echo "=========================================="
  echo "  PPGT Server is RUNNING!"
  echo "  Open port: ${active_port} (TCP + UDP)"
  if [[ -n "${pub_ip}" ]]; then
    echo "  External address to connect:"
    echo "    ${pub_ip}:${active_port}"
  else
    echo "  External IP could not be auto-detected (no internet/curl)."
    echo "  Use: <YOUR_PUBLIC_IP>:${active_port}"
  fi
  echo ""
  echo "  Manage server: ppgt-ctl {status|logs|restart|port|uninstall}"
  echo "=========================================="
}

IS_INSTALLED=false
if [[ -f "${DST_BIN}" ]] && [[ -f "${CONFIG_FILE}" ]] && [[ -f "${UNIT_FILE}" ]]; then
  IS_INSTALLED=true
fi

if [[ "${IS_INSTALLED}" == "true" ]]; then
  echo "[*] Existing PPGT Server installation detected."
  if systemctl is-active --quiet "${SERVICE_NAME}" 2>/dev/null; then
    echo "[*] Server is currently running — stopping before verification..."
    systemctl stop "${SERVICE_NAME}"
  fi

  DST_HASH="$(get_sha256 "${DST_BIN}")"
  if [[ "${SRC_HASH}" == "${DST_HASH}" ]]; then
    echo "[*] Integrity check passed (SHA-256 matches: ${DST_HASH:0:12}...). No update needed."
    if [[ "${PORT_EXPLICIT}" == "true" ]]; then
      sed -i "s/\"TcpPort\": [0-9]*/\"TcpPort\": ${PORT}/; s/\"UdpPort\": [0-9]*/\"UdpPort\": ${PORT}/" "${CONFIG_FILE}"
      open_firewall "${PORT}"
    fi
    echo "[*] Starting ${SERVICE_NAME}..."
    systemctl start "${SERVICE_NAME}"
    print_connection_banner
    exit 0
  else
    echo "[*] New version or file mismatch detected!"
    echo "    Installed SHA-256: ${DST_HASH:0:12}..."
    echo "    Installer SHA-256: ${SRC_HASH:0:12}..."
    echo "[*] Updating server files..."
    ensure_runtime_deps
    cp -f "${SRC_BIN}" "${DST_BIN}"
    chmod +x "${DST_BIN}"
    echo "${SRC_HASH}  PPGT.Server" > "${DST_HASH_FILE}"
    chown -R "${SERVICE_USER}:${SERVICE_USER}" "${INSTALL_DIR}"
    if [[ "${PORT_EXPLICIT}" == "true" ]]; then
      sed -i "s/\"TcpPort\": [0-9]*/\"TcpPort\": ${PORT}/; s/\"UdpPort\": [0-9]*/\"UdpPort\": ${PORT}/" "${CONFIG_FILE}"
      open_firewall "${PORT}"
    fi
    install_unit
    install_ctl
    echo "[*] Starting updated ${SERVICE_NAME}..."
    systemctl start "${SERVICE_NAME}"
    print_connection_banner
    exit 0
  fi
fi

# Fresh installation
if [[ "${NON_INTERACTIVE}" == "false" ]] && [[ -t 0 ]]; then
  echo "=========================================="
  echo "  PPG Together — Server Setup (Linux)"
  echo "=========================================="
  read -r -p "Server port (TCP & UDP) [7777]: " input_port || true
  if [[ -n "${input_port}" ]]; then PORT="${input_port}"; fi

  read -r -p "Max rooms [64]: " input_rooms || true
  if [[ -n "${input_rooms}" ]]; then MAX_ROOMS="${input_rooms}"; fi

  read -r -p "Strict mod/game version check? [Y/n]: " input_strict || true
  if [[ "${input_strict,,}" == "n" ]]; then STRICT_VERSION="false"; fi
fi

if ! [[ "${PORT}" =~ ^[0-9]+$ ]] || (( PORT < 1 || PORT > 65535 )); then
  echo "[ERROR] Invalid port: ${PORT}"
  exit 1
fi

echo "[1/5] Preparing runtime & system user '${SERVICE_USER}'..."
ensure_runtime_deps

echo "[2/5] Installing binary, SHA-256 & config to ${INSTALL_DIR}..."
mkdir -p "${INSTALL_DIR}"
cp -f "${SRC_BIN}" "${DST_BIN}"
chmod +x "${DST_BIN}"
echo "${SRC_HASH}  PPGT.Server" > "${DST_HASH_FILE}"

cat > "${CONFIG_FILE}" <<EOF
{
  "BindAddress": "0.0.0.0",
  "TcpPort": ${PORT},
  "UdpPort": ${PORT},
  "MaxRooms": ${MAX_ROOMS},
  "ClientTimeoutSeconds": 20,
  "StrictVersionCheck": ${STRICT_VERSION}
}
EOF
chown -R "${SERVICE_USER}:${SERVICE_USER}" "${INSTALL_DIR}"

echo "[3/5] Installing systemd service (${SERVICE_NAME})..."
install_unit
systemctl restart "${SERVICE_NAME}"

echo "[4/5] Configuring firewall (if active)..."
open_firewall "${PORT}"

echo "[5/5] Installing management CLI (${CTL_PATH})..."
install_ctl

print_connection_banner
