#!/usr/bin/env bash
set -Eeuo pipefail

tag="${1:?Missing commit SHA}"
migrations="${2:?Missing migration flag}"
images="${3:?Missing image archive}"
[[ "$tag" =~ ^[a-f0-9]{40}$ ]] || { echo "Invalid commit SHA"; exit 1; }
[[ "$migrations" == true || "$migrations" == false ]] || { echo "Invalid migration flag"; exit 1; }
[[ "$(uname -m)" == x86_64 ]] || { echo "This workflow builds x86_64 images."; exit 1; }
[[ "$images" == "/tmp/shopflow-$tag-images.tar.gz" ]] || { echo "Unexpected image archive path."; exit 1; }
shared=/opt/shopflow/shared
release="/opt/shopflow/releases/$tag"
[[ -f "$shared/DEPLOYMENT_READY" ]] || { echo "Complete the VM setup and create DEPLOYMENT_READY first."; exit 1; }
[[ -f "$shared/.env" && -f "$shared/jwt-private.pem" ]] || { echo "Missing VM secrets."; exit 1; }
sudo -n docker version >/dev/null
sudo -n docker compose version >/dev/null
mkdir -p "$shared/postgres-init"
cp -a "$release/infra/postgres/init/." "$shared/postgres-init/"
gzip -dc "$images" | sudo -n docker load

compose() {
  sudo -n env SHOPFLOW_IMAGE_TAG="$tag" SHOPFLOW_APPLY_MIGRATIONS="$migrations" \
    docker compose --project-name shopflow --env-file "$shared/.env" \
    -f "$release/docker-compose.yml" -f "$release/compose.azure.yml" "$@"
}

compose config --quiet
compose config --format json | python3 -c '
import json, sys
services = json.load(sys.stdin)["services"]
passwords = [
    services["postgres"]["environment"].get("POSTGRES_PASSWORD", ""),
    services["rabbitmq"]["environment"].get("RABBITMQ_DEFAULT_PASS", ""),
]
if any(not p or p == "shopflow_dev_only" or p.startswith("REPLACE_") for p in passwords):
    sys.exit("Set strong, existing database and RabbitMQ passwords in the VM .env file.")
'
compose up -d --no-build --wait --wait-timeout 300
if [[ "$migrations" == true ]]; then
  migrations=false
  compose up -d --no-build --wait --wait-timeout 300 identity catalog order payment
fi
curl --fail --silent --show-error --retry 10 --retry-delay 3 http://127.0.0.1:8088/health
compose ps
echo "ShopFlow deployed: $tag"
rm -f -- "$images" "/tmp/shopflow-$tag-deploy.tar.gz"
