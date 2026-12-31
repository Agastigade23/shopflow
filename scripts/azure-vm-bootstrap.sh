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

container_for_service() {
  local service="$1"
  sudo -n docker ps -aq \
    --filter "label=com.docker.compose.project=shopflow" \
    --filter "label=com.docker.compose.service=$service" \
    | head -n 1
}

container_env_value() {
  local container="$1"
  local name="$2"
  sudo -n docker inspect "$container" --format '{{range .Config.Env}}{{println .}}{{end}}' \
    | sed -n "s/^${name}=//p" \
    | head -n 1
}

if [[ ! -f "$env_file" ]]; then
  if [[ -n "$existing_data_volume" ]]; then
    if [[ -n "$env_seed" && -f "$env_seed" ]]; then
      sudo -n install -m 600 -o root -g root "$env_seed" "$env_file"
      echo "Restored $env_file from the AZURE_VM_ENV_CONTENT secret."
    else
      postgres_container="$(container_for_service postgres)"
      rabbitmq_container="$(container_for_service rabbitmq)"

      if [[ -n "$postgres_container" ]]; then
        postgres_user="$(container_env_value "$postgres_container" POSTGRES_USER)"
        postgres_password="$(container_env_value "$postgres_container" POSTGRES_PASSWORD)"
        postgres_db="$(container_env_value "$postgres_container" POSTGRES_DB)"
      fi
      if [[ -n "$rabbitmq_container" ]]; then
        rabbitmq_user="$(container_env_value "$rabbitmq_container" RABBITMQ_DEFAULT_USER)"
        rabbitmq_password="$(container_env_value "$rabbitmq_container" RABBITMQ_DEFAULT_PASS)"
      fi

      postgres_user="${postgres_user:-shopflow}"
      postgres_password="${postgres_password:-}"
      postgres_db="${postgres_db:-postgres}"
      rabbitmq_user="${rabbitmq_user:-shopflow}"
      rabbitmq_password="${rabbitmq_password:-}"

      if [[ -n "$postgres_password" && -n "$rabbitmq_password" ]]; then
        python3 - "$release/infra/azure/env.example" "$env_file" \
          "$postgres_user" "$postgres_password" "$postgres_db" \
          "$rabbitmq_user" "$rabbitmq_password" <<'PY'
import sys

template, env_file, postgres_user, postgres_password, postgres_db, rabbitmq_user, rabbitmq_password = sys.argv[1:]
with open(template, "r", encoding="utf-8") as source:
    content = source.read()

replacements = {
    "POSTGRES_USER=shopflow": f"POSTGRES_USER={postgres_user}",
    "POSTGRES_PASSWORD=REPLACE_WITH_STRONG_PASSWORD": f"POSTGRES_PASSWORD={postgres_password}",
    "POSTGRES_DB=postgres": f"POSTGRES_DB={postgres_db}",
    "RABBITMQ_DEFAULT_USER=shopflow": f"RABBITMQ_DEFAULT_USER={rabbitmq_user}",
    "RABBITMQ_DEFAULT_PASS=REPLACE_WITH_DIFFERENT_STRONG_PASSWORD": f"RABBITMQ_DEFAULT_PASS={rabbitmq_password}",
}
for old, new in replacements.items():
    content = content.replace(old, new)

with open(env_file, "w", encoding="utf-8") as destination:
    destination.write(content)
PY
        sudo -n install -m 600 -o root -g root "$env_file" "$env_file.recovered"
        sudo -n mv "$env_file.recovered" "$env_file"
        echo "Recovered $env_file from the existing ShopFlow containers."
      else
        echo "Existing ShopFlow data volume '$existing_data_volume' found, but $env_file is missing."
        echo "No matching credentials were found in GitHub secrets or the existing containers."
        echo "Restore AZURE_VM_ENV_CONTENT before retrying deployment."
        exit 1
      fi
    fi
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
    if [[ -n "$jwt_seed" && -f "$jwt_seed" ]]; then
      sudo -n install -m 600 -o 1654 -g 1654 "$jwt_seed" "$jwt_file"
      echo "Restored $jwt_file from the AZURE_VM_JWT_PRIVATE_KEY secret."
    else
      identity_container="$(container_for_service identity)"
      recovered_jwt="$(mktemp)"
      chmod 600 "$recovered_jwt"
      if [[ -n "$identity_container" ]] &&
        sudo -n docker cp "$identity_container:/run/secrets/shopflow-jwt.pem" "$recovered_jwt" >/dev/null 2>&1 &&
        [[ -s "$recovered_jwt" ]]; then
        sudo -n install -m 600 -o 1654 -g 1654 "$recovered_jwt" "$jwt_file"
        rm -f "$recovered_jwt"
        echo "Recovered $jwt_file from the existing identity container."
      else
        rm -f "$recovered_jwt"
        echo "Existing ShopFlow data volume '$existing_data_volume' found, but $jwt_file is missing."
        echo "No matching JWT key was found in AZURE_VM_JWT_PRIVATE_KEY or the existing identity container."
        echo "Restore the existing JWT private key before retrying to preserve issued tokens."
        exit 1
      fi
    fi
  else
    sudo -n openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out "$jwt_file" >/dev/null 2>&1
    sudo -n chown 1654:1654 "$jwt_file"
    sudo -n chmod 600 "$jwt_file"
    echo "Created $jwt_file."
  fi
fi

sudo -n touch "$shared/DEPLOYMENT_READY"
echo "VM bootstrap ready."
