# Deploy ShopFlow to an Azure Linux VM with GitHub Actions

The workflow builds seven application images on a GitHub-hosted x86_64 runner, transfers them over SSH and starts the Compose stack on the VM. PostgreSQL, RabbitMQ and Redis run on the VM with persistent named volumes. The Angular container listens on VM loopback port 8088. An existing or separately configured HTTPS reverse proxy must forward the public site to that port.

This workflow targets an Ubuntu x86_64 VM with Docker Compose v2, SSH access and passwordless sudo for Docker. It uses the Compose project name `shopflow`. Review the existing deployment and take a backup before adopting it. It does not create a VM or modify Azure networking or the public reverse proxy.

## 1. Inspect the existing VM

In Azure Portal open **Virtual machines → your VM → Overview** and copy its public DNS name or IP. Connect using your existing SSH key from PowerShell.

```powershell
ssh -i "C:\Users\YOUR_NAME\Downloads\your-vm-key.pem" YOUR_USER@YOUR_VM_HOST
```

On the VM, inspect the current setup without changing it.

```bash
uname -m
sudo docker version
sudo docker compose version
sudo docker compose ls
sudo docker ps --format 'table {{.Names}}\t{{.Ports}}'
sudo docker volume ls
sudo ss -ltnp
```

Confirm x86_64, Compose v2, the current Compose project name and the volumes holding existing data. Back up PostgreSQL and the existing JWT key. The workflow uses `shopflow` and therefore expects volumes such as `shopflow_postgres_data`. If your existing stack uses other names, plan and verify a volume migration before proceeding. Stop or migrate conflicting services only after identifying them. Do not run `down -v`.

Install Docker Engine and Compose if needed using the [Docker Ubuntu guide](https://docs.docker.com/engine/install/ubuntu/). Check that `sudo -n docker compose version` succeeds. Ensure the VM has enough memory and disk for the stack and image archives.

## 2. Prepare the VM

Run as your SSH user on the VM. Replace `YOUR_USER` with the SSH username.

```bash
sudo install -d -m 755 -o YOUR_USER -g YOUR_USER /opt/shopflow /opt/shopflow/releases
sudo install -d -m 700 -o YOUR_USER -g YOUR_USER /opt/shopflow/shared
mkdir -p /opt/shopflow/shared/postgres-init
nano /opt/shopflow/shared/.env
chmod 600 /opt/shopflow/shared/.env
```

Use the values in [the environment template](../infra/azure/env.example). Set strong, distinct passwords. For an existing PostgreSQL or RabbitMQ volume, use the credentials already configured in that service. Changing `.env` alone does not rotate them. Add Brevo and Twilio credentials if notifications should work. Keep secrets out of Git.

Copy the existing JWT private key to `/opt/shopflow/shared/jwt-private.pem` if you have one. For a brand-new installation only, generate one.

```bash
sudo openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out /opt/shopflow/shared/jwt-private.pem
sudo chown 1654:1654 /opt/shopflow/shared/jwt-private.pem
sudo chmod 600 /opt/shopflow/shared/jwt-private.pem
```

Replacing an existing key invalidates issued tokens. Store a secure backup. After reviewing the current project, ports, volume names and credentials, enable deployment on the VM.

```bash
touch /opt/shopflow/shared/DEPLOYMENT_READY
```

## 3. Configure SSH for GitHub Actions

Create a dedicated key on Windows. Keep the private key secure. The workflow needs the private key as a GitHub secret.

```powershell
ssh-keygen -t ed25519 -f "$env:USERPROFILE\.ssh\shopflow_github_actions" -C "shopflow-github-actions"
```

Add the public key to the VM user's `~/.ssh/authorized_keys` using your existing authorized SSH access. For example, from PowerShell

```powershell
Get-Content "$env:USERPROFILE\.ssh\shopflow_github_actions.pub" | ssh -i "C:\Users\YOUR_NAME\Downloads\your-vm-key.pem" YOUR_USER@YOUR_VM_HOST "umask 077; mkdir -p ~/.ssh; cat >> ~/.ssh/authorized_keys"
```

Verify the VM host key. In Azure Portal use **VM → Run command → RunShellScript** to run `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`. On Windows collect the public host key and compare its fingerprint to the portal output before trusting it.

```powershell
ssh-keyscan -t ed25519 YOUR_VM_HOST | Set-Content -Encoding ascii "$env:TEMP\shopflow-known-hosts"
ssh-keygen -lf "$env:TEMP\shopflow-known-hosts"
Get-Content "$env:TEMP\shopflow-known-hosts"
```

The GitHub runner must reach TCP 22 through the VM's network security group and host firewall. Standard hosted runners have changing IP addresses. Prefer a self-hosted runner with restricted network access or a runner with static egress if you cannot securely allow inbound SSH. Avoid opening SSH to the whole internet. If you must use public SSH for a demo, enforce key-only authentication and monitor access. See [GitHub's runner networking guidance](https://docs.github.com/en/actions/reference/runners/github-hosted-runners).

## 4. Add GitHub environment secrets

In GitHub open **Repository → Settings → Environments → New environment** and create `azure-vm`. Add these environment secrets.

| Secret | Value |
| --- | --- |
| `AZURE_VM_HOST` | Bare VM public DNS name or IP, for example `shopflow-vm.example.com` or `203.0.113.10` |
| `AZURE_VM_USER` | SSH username |
| `AZURE_VM_SSH_KEY` | Entire dedicated private key file |
| `AZURE_VM_KNOWN_HOSTS` | Verified host-key line from the previous step |
| `AZURE_VM_ENV_CONTENT` | Optional. Existing `/opt/shopflow/shared/.env` contents for an existing ShopFlow installation. If both the secret and shared file are missing, bootstrap tries to recover matching credentials from existing `shopflow` containers. |
| `AZURE_VM_JWT_PRIVATE_KEY` | Optional. Existing `/opt/shopflow/shared/jwt-private.pem` contents for an existing ShopFlow installation. If both the secret and shared file are missing, bootstrap tries to recover the key from the existing identity container. |

Restrict the environment to the deployment branch and optionally require approval. Never commit keys or `.env`. GitHub secrets are entered in the GitHub settings UI.

## 5. Run the workflow

Commit and push the workflow, Compose override, Azure template, deployment script, .dockerignore update and the four API Program.cs migration changes to the repository. Review the Git changes and exclude local archives, credentials and unrelated changes.

1. Open **GitHub → Actions → Deploy ShopFlow to Azure VM**.
2. Select **Run workflow** and the intended branch.
3. Set **Apply database migrations** to true for a new database or a reviewed schema update. Back up existing data first. Leave false for ordinary releases.
4. Click **Run workflow**. Inspect the build and SSH deployment logs.

After a successful migration, the script recreates the APIs with migration startup disabled. The workflow does not delete volumes. To enable automatic deployment after pushes to `master`, add the repository Actions variable `AZURE_AUTO_DEPLOY=true` under **Settings → Secrets and variables → Actions → Variables**. Automatic pushes use migrations=false.

## 6. Open the website

The VM's frontend is available at `http://127.0.0.1:8088` from the VM. For private testing, forward it from Windows.

```powershell
ssh -i "C:\Users\YOUR_NAME\Downloads\your-vm-key.pem" -L 8088:127.0.0.1:8088 YOUR_USER@YOUR_VM_HOST
```

Open http://localhost:8088. For the public HTTPS site, configure the existing reverse proxy to forward all paths to `http://127.0.0.1:8088`. For Nginx the location is

```nginx
location / {
    proxy_pass http://127.0.0.1:8088;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
}
```

Preserve the site's existing TLS certificate and server block. Validate with `sudo nginx -t` before reloading Nginx. Check Azure NSG rules for TCP 80/443 if exposing the site publicly. Do not expose database or RabbitMQ ports.

## 7. Verify and troubleshoot

```bash
curl -fsS http://127.0.0.1:8088/health
sudo docker ps
sudo docker logs --tail 100 shopflow-identity-1
sudo docker logs --tail 100 shopflow-notification-1
```

Container names may vary. Use `sudo docker ps --format '{{.Names}}'` to find them. Check the browser's Network tab for `/api` requests. Register, sign in, place an order and verify payment and notification logs. Provider acceptance does not guarantee email or SMS delivery.

For SSH failures, check the host fingerprint, username, authorized key and NSG. For a missing `DEPLOYMENT_READY` file, finish VM setup. For unhealthy services, inspect their logs and confirm the existing database credentials and migration state. A failed deployment can leave some services updated. Check the state and restore a known-good release only after checking schema compatibility. Releases are retained under `/opt/shopflow/releases` and tagged images remain in Docker. Monitor disk space and remove old releases only after confirming they are unused.
