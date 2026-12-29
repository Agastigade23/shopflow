# ShopFlow on Oracle Cloud Always Free

This guide deploys a single-node demonstration on an OCI Ubuntu VM. Docker Compose runs Angular, Gateway, Identity, Catalog, Order, Payment, Notification, PostgreSQL, RabbitMQ and Redis. Caddy is optional for public HTTPS. This is a small demo deployment, with one VM and no high availability. It is not a hardened production platform.

## 1. Create the VM in OCI

1. Sign in at https://cloud.oracle.com/ and select your tenancy's **home region**.
2. Open **Menu → Compute → Instances → Create instance**.
3. Name it `shopflow-server`. Choose Ubuntu 24.04, an **Always Free Eligible** image and the **VM.Standard.A1.Flex** shape. Select 2 OCPUs and 12 GB RAM if your tenancy has the full allowance. Use a 50 GB boot volume.
4. Select or create a VCN with a public subnet, an internet gateway and a route to the gateway. Assign a public IPv4 address.
5. Generate an SSH key pair and download the private key. Keep it private. Create the instance and copy its public IP once it is running.
6. Under the subnet's security list or the instance's network security group, allow inbound TCP 22 from your own public IP with `/32`. For public HTTPS later, allow TCP 80 and 443 from `0.0.0.0/0`. Use stateful rules. Do not open database or broker ports.

Oracle currently documents 1,500 A1 OCPU-hours and 9,000 GB-hours per month, equivalent to 2 OCPUs and 12 GB continuously. The allowance is shared across A1 instances. The home-region boot and block volume allowance is 200 GB combined. Check the eligibility labels and your tenancy's usage before creating resources. Capacity can be unavailable, and idle free instances can be reclaimed. Do not assume a paid shape is free. Check current pricing and usage in Billing and Cost Management. Budget alerts do not stop spending.

Sources: https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier_topic-Always_Free_Resources.htm and https://docs.oracle.com/en/learn/first-oci-linux-instance/index.html

## 2. Connect from Windows

In Windows PowerShell, substitute your actual key path and IP.

```powershell
ssh -i "C:\Users\YOUR_NAME\Downloads\ssh-key.key" ubuntu@PUBLIC_IP
```

If SSH rejects the private key permissions, restrict access to your Windows account using file Properties → Security. If connection times out, check the public IP, route table and TCP 22 ingress.

## 3. Install Docker on the VM

Run the following in the SSH terminal. These commands use Ubuntu's packages.

```bash
sudo apt-get update
sudo apt-get install -y docker.io docker-compose-v2 git openssl nano curl
sudo systemctl enable --now docker
sudo docker version
sudo docker compose version
uname -m
```

The A1 VM reports `aarch64`. Build on the VM so Docker produces ARM64 images. If the Ubuntu package does not provide Compose, follow https://docs.docker.com/engine/install/ubuntu/ to install Docker Engine and the Compose plugin. Do not mix the two installation methods.

## 4. Get the project

Push the deployment files and latest application changes to your private or public Git repository first. Then clone it on the VM using your repository URL and your own authorized Git credentials.

```bash
git clone YOUR_REPOSITORY_URL shopflow
cd shopflow
ls compose.oci.yml infra/oci/env.example docker-compose.yml
```

Do not commit .env, private keys or API tokens. A private repository requires Git authentication on the VM. If you copy files instead, exclude local secrets, .git, bin, obj, node_modules and dist, and include the new OCI files and application changes.

## 5. Configure secrets and the JWT key

```bash
mkdir -p /home/ubuntu/shopflow-secrets
chmod 700 /home/ubuntu/shopflow-secrets
sudo openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 \
  -out /home/ubuntu/shopflow-secrets/jwt-private.pem
sudo chown 1654:1654 /home/ubuntu/shopflow-secrets/jwt-private.pem
sudo chmod 600 /home/ubuntu/shopflow-secrets/jwt-private.pem
cp infra/oci/env.example .env
chmod 600 .env
openssl rand -hex 24
openssl rand -hex 24
nano .env
```

Replace both `REPLACE_WITH_...` passwords with the two different generated values. Keep `JWT_SIGNING_KEY_PATH=/run/secrets/shopflow-jwt.pem` and `SHOPFLOW_JWT_KEY_FILE=/home/ubuntu/shopflow-secrets/jwt-private.pem`. The latter is a host path. If your SSH username differs, adjust it. The key is mounted read-only into Identity. Keep a secure backup of it. Losing or replacing the key invalidates existing tokens.

Keep `JWT_AUTHORITY=http://identity:8080`, `JWT_AUDIENCE=shopflow.api` and `JWT_REQUIRE_HTTPS_METADATA=false`. These are internal Docker-network addresses. The browser uses HTTPS at the public edge.

Keep `PAYMENT_TEST_MODE=true` for the simulation. There is no real payment gateway in this configuration.

### Email and SMS

Fill in the following values in .env if you want real notifications.

```dotenv
BREVO_API_KEY=YOUR_BREVO_API_KEY
BREVO_SENDER_EMAIL=YOUR_VERIFIED_SENDER
TWILIO_ACCOUNT_SID=YOUR_ACCOUNT_SID
TWILIO_AUTH_TOKEN=YOUR_AUTH_TOKEN
TWILIO_FROM_NUMBER=YOUR_TWILIO_ENABLED_SENDER
TWILIO_TRIAL_MODE=true
```

Use a Brevo sender verified in your Brevo account. For Twilio use an SMS-capable sender permitted for your destination and E.164 formatting. Trial accounts may restrict recipients and message bodies. The current application sends a trial placeholder body when `TWILIO_TRIAL_MODE=true`; if Twilio returns 572006, this body is not accepted by your account. Check Twilio's allowed trial templates or configure an eligible paid account and set the flag false for the application's normal body. Check destination restrictions and costs first. Email and SMS go to the customer profile details carried in the order. SMS is skipped when the order has no customer phone. Missing provider credentials cause notification delivery failures and retries. Do not place real secrets in source control.

## 6. Start and migrate databases

The initial PostgreSQL container creates five databases from `infra/postgres/init` only when its data volume is empty. EF migrations are explicitly enabled for the first start. Set `SHOPFLOW_APPLY_MIGRATIONS=true` in .env, then run

```bash
sudo docker compose -f docker-compose.yml -f compose.oci.yml config --quiet
sudo docker compose -f docker-compose.yml -f compose.oci.yml build
sudo docker compose -f docker-compose.yml -f compose.oci.yml up -d --no-build
sudo docker compose -f docker-compose.yml -f compose.oci.yml ps
```

Builds can take several minutes. Identity, Catalog, Order and Payment apply their migrations at startup when the flag is true. Notification initializes its own tables on startup. Review logs for errors before continuing.

Set `SHOPFLOW_APPLY_MIGRATIONS=false` in .env after successful startup and recreate the four services so subsequent restarts do not run migrations.

```bash
sudo docker compose -f docker-compose.yml -f compose.oci.yml up -d --no-build identity catalog order payment
sudo docker compose -f docker-compose.yml -f compose.oci.yml ps
```

The OCI override uses Production mode for the four APIs. The base Compose file binds all administrative ports to the VM's loopback interface. Never publish PostgreSQL, Redis, RabbitMQ or its management UI to the internet.

## 7. Test privately

From a second Windows PowerShell window, open an SSH tunnel.

```powershell
ssh -i "C:\Users\YOUR_NAME\Downloads\ssh-key.key" -L 8088:127.0.0.1:8088 ubuntu@PUBLIC_IP
```

Open http://localhost:8088 and keep the SSH window open. Register or sign in, add a product and place a test order. Check My orders and the notification provider dashboards. The browser calls `/api` on the same origin, which Nginx forwards to Gateway.

On the VM, check logs and health

```bash
sudo docker compose -f docker-compose.yml -f compose.oci.yml ps
sudo docker compose -f docker-compose.yml -f compose.oci.yml logs --tail=100 gateway identity catalog
sudo docker compose -f docker-compose.yml -f compose.oci.yml logs --tail=100 order payment notification
curl -fsS http://127.0.0.1:8080/health/ready
curl -fsS http://127.0.0.1:8088/health
sudo docker compose -f docker-compose.yml -f compose.oci.yml exec rabbitmq rabbitmqctl list_queues name messages
```

For live logs add `-f` after `logs`. Use Ctrl+C to stop viewing logs. The RabbitMQ management page can be reached through a separate SSH tunnel with `-L 15672:127.0.0.1:15672` and then http://localhost:15672. Sign in with the RabbitMQ credentials from .env.

## 8. Enable public HTTPS (optional)

You need a domain or DNS hostname you control. Create an A record such as `shop.example.com` pointing to the VM's public IPv4 address. DNS hosting or a domain may cost money. If you do not have one, keep using the SSH tunnel for free private access.

1. Allow inbound TCP 80 and 443 in OCI. Confirm the subnet has an internet route. Check the VM's host firewall as well. OCI Ubuntu images may have iptables rules that reject incoming traffic. Inspect with `sudo iptables -S INPUT` and `sudo ufw status`. If needed, allow TCP 80 and 443 in the active host firewall ahead of its reject rule and persist the rules using the distribution's firewall tooling. Keep SSH restricted to your IP.
2. In .env set `SHOPFLOW_DOMAIN=shop.example.com` using your actual hostname, with no scheme or path.
3. Start Caddy after DNS resolves to the VM.

```bash
sudo docker compose -f docker-compose.yml -f compose.oci.yml -f compose.oci-https.yml up -d
sudo docker compose -f docker-compose.yml -f compose.oci.yml -f compose.oci-https.yml logs --tail=100 caddy
```

Visit `https://shop.example.com`. Caddy obtains and renews a certificate automatically when public DNS and ports 80 and 443 are reachable. See https://caddyserver.com/docs/automatic-https. Do not use a hostname you do not control. For subsequent Compose commands include all three files if Caddy is enabled.

On an OCI Ubuntu image using iptables with an INPUT reject rule and no active UFW, the following inserts the two web rules before the reject rule. Check the existing firewall configuration first and retain your SSH rule. Use your existing firewall manager for persistence if one is already installed.

```bash
sudo iptables -I INPUT 1 -p tcp --dport 80 -j ACCEPT
sudo iptables -I INPUT 1 -p tcp --dport 443 -j ACCEPT
sudo apt-get install -y iptables-persistent
sudo netfilter-persistent save
```

If UFW is active, use `sudo ufw allow 80/tcp` and `sudo ufw allow 443/tcp` instead. Docker port publishing can interact with host firewalls, so keep the OCI security rules restrictive as well.

## 9. Inspect data and troubleshoot

```bash
sudo docker compose -f docker-compose.yml -f compose.oci.yml exec postgres \
  psql -U shopflow -d orders -c '\dt'
sudo docker compose -f docker-compose.yml -f compose.oci.yml exec postgres \
  psql -U shopflow -d payments -c '\dt'
sudo docker compose -f docker-compose.yml -f compose.oci.yml exec postgres \
  psql -U shopflow -d notifications -c '\dt'
sudo docker compose -f docker-compose.yml -f compose.oci.yml exec redis redis-cli ping
```

Use your configured PostgreSQL username if different. If a service is unhealthy, inspect its logs. If the database password was changed after the first start, PostgreSQL's existing volume still uses the old password. RabbitMQ also retains its initialized credentials. Rotate credentials inside the services and update .env together. Do not delete volumes to fix a password problem.

If the web page loads but API calls fail, check `curl http://127.0.0.1:8088/assets/config.json`, Gateway logs and browser Network requests. If login fails, check Identity and Gateway logs, the JWT key mount and the internal authority. If orders stay pending, check Order, Payment and RabbitMQ logs and queues. If notifications fail, check Notification logs and the provider dashboards. A successful provider HTTP response means accepted, not necessarily delivered.

## 10. Backups, updates and costs

Back up PostgreSQL and the JWT key securely off the VM. Example database backup, using the default username

```bash
umask 077
sudo docker compose -f docker-compose.yml -f compose.oci.yml exec -T postgres \
  pg_dumpall -U shopflow > shopflow-postgres-backup.sql
```

This dump contains sensitive data. Store it encrypted off the VM and test restoration. Avoid committing it. Check free disk space with `df -h` and Docker usage with `sudo docker system df`. OCI volume backups have separate free limits.

Before an update, take a backup, review migrations and pull the new code. Set `SHOPFLOW_APPLY_MIGRATIONS=true` only for the controlled deployment, build and start the updated services, verify logs and then set the flag false and recreate the APIs. For an HTTPS deployment include the HTTPS override in the commands.

```bash
git pull --ff-only
sudo docker compose -f docker-compose.yml -f compose.oci.yml build
sudo docker compose -f docker-compose.yml -f compose.oci.yml up -d --no-build
```

Stopping containers preserves named volumes. Do not run `down -v` unless you intend to permanently remove the data. A single VM is a single point of failure. Free-tier eligibility is not a guarantee that all usage is free. Monitor OCI costs, egress, storage and third-party Brevo/Twilio usage. Before handling real customers, address dependency security findings, configure monitoring, backups and recovery, review authentication and rate limits, and perform a security review.
