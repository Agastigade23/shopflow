#!/usr/bin/env bash
set -Eeuo pipefail

tag="${1:?Missing commit SHA}"
env_seed="${2:-}"
jwt_seed="${3:-}"
release="/opt/shopflow/releases/$tag"
shared=/opt/shopflow/shared
env_file="$shared/.env"
jwt_file="$shared/jwt-private.pem"

[[ "$(uname -m)" == x86_64 ]] || { echo "This workflow requires an x86_64 VM."; exit 1; }
sudo -n docker version >/dev/null
sudo -n docker compose version >/dev/null

sudo -n install -d -m 755 -o "$(id -u)" -g "$(id -g)" /opt/shopflow /opt/shopflow/releases
sudo -n install -d -m 700 -o "$(id -u)" -g "$(id -g)" "$shared"

existing_data_volume=""
for volume in shopflow_postgres_data shopflow_rabbitmq_data shopflow_redis_data; do
  if sudo -n docker volume inspect "$volume" >/dev/null 2>&1; then
    existing_data_volume="$volume"
    break
  fi
done

if [[ ! -f "$env_file" ]]; then
  if [[ -n "$existing_data_volume" ]]; then
    [[ -n "$env_seed" && -f "$env_seed" ]] || {
      echo "Existing ShopFlow data volume '$existing_data_volume' found, but $env_file is missing."
      echo "Restore the matching credentials before deployment instead of generating new database passwords."
      exit 1
    }
    sudo -n install -m 600 -o root -g root "$env_seed" "$env_file"
    echo "Restored $env_file from the AZURE_VM_ENV_CONTENT secret."
  else
    postgres_password="$(openssl rand -hex 24)"
    rabbitmq_password="$(openssl rand -hex 24)"
    sed \
      -e "s/REPLACE_WITH_STRONG_PASSWORD/$postgres_password/" \
      -e "s/REPLACE_WITH_DIFFERENT_STRONG_PASSWORD/$rabbitmq_password/" \
      "$release/infra/azure/env.example" > "$env_file"
    chmod 600 "$env_file"
    echo "Created $env_file with new strong database credentials."
  fi
fi

if grep -Eq 'REPLACE_WITH_|shopflow_dev_only' "$env_file"; then
  echo "$env_file contains placeholder or development credentials."
  exit 1
fi

if [[ ! -f "$jwt_file" ]]; then
  if [[ -n "$existing_data_volume" ]]; then
    [[ -n "$jwt_seed" && -f "$jwt_seed" ]] || {
      echo "Existing ShopFlow data volume '$existing_data_volume' found, but $jwt_file is missing."
      echo "Restore the existing JWT private key before deployment to preserve issued tokens."
      exit 1
    }
    sudo -n install -m 600 -o 1654 -g 1654 "$jwt_seed" "$jwt_file"
    echo "Restored $jwt_file from the AZURE_VM_JWT_PRIVATE_KEY secret."
  else
    sudo -n openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out "$jwt_file" >/dev/null 2>&1
    sudo -n chown 1654:1654 "$jwt_file"
    sudo -n chmod 600 "$jwt_file"
    echo "Created $jwt_file."
  fi
fi

sudo -n touch "$shared/DEPLOYMENT_READY"
echo "VM bootstrap ready."
