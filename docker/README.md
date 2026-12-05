# Development Docker environment

This environment runs SQL Server, applies the `HrmTeContext` EF migrations once, then starts the API and UI with HTTPS. It is intentionally separate from any local or production database.

## First run

1. Copy `.env.example` to `.env` and set strong, unique values for both passwords.
2. Generate the certificate required by the application's HTTPS-origin validation:

   ```powershell
   .\docker\dev-cert.ps1 -Password '<the HTTPS_CERT_PASSWORD from .env>'
   ```

3. Start the environment:

   ```powershell
   docker compose up --build
   ```

Open `https://localhost:8443`. The API is available at `https://localhost:8444`; its readiness endpoint is `https://localhost:8444/health/ready`.

The self-signed certificate will cause a browser warning unless you explicitly trust it for local development. Never use this certificate or `.env` values in production.

## Operations

```powershell
# Stop containers while retaining SQL data and data-protection keys.
docker compose down

# Remove the development databases and keys as well.
docker compose down --volumes

# Re-run only the schema migration job after adding a migration.
docker compose run --rm migrations
```

The migration container applies the main `HrmTeContext` migration history. The API's development-only startup bootstrap creates the separate audit and activity schemas. Review and apply database migrations as a controlled release step in production; do not point this Compose file at a production SQL Server.

## Production handoff

Use the same multi-stage Dockerfiles, but place TLS termination at a reverse proxy/load balancer and inject production secrets through your platform secret store. Configure explicit public HTTPS origins, `AllowedHosts`, trusted proxy addresses, persistent data-protection keys, and certificate material. Run the `migrations` job as a one-off deployment stage before updating the API service.
