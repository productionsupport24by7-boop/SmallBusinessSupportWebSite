# Ticketing upgrade validation

Run date: 2026-12-06

## Results

| Check | Result | Details |
| --- | --- | --- |
| Ticket queue unit tests | Passed | `npm run test:ticket-queue` — 4 tests passed. Covers text search, combined status/priority/assignment filters, filter reset, and queue counts. |
| Angular production build | Passed with warnings | `npm run build` completed. Existing size budgets warn: initial browser bundle is 805.79 kB against a 500 kB warning budget, and ticket-details CSS is 7.99 kB against a 4 kB warning budget. |
| .NET release build | Passed with warnings | `dotnet build Backend/SupportOps.slnx --configuration Release` completed. NuGet reported existing moderate advisories for `Microsoft.AspNetCore.WebUtilities` 2.3.9 (GHSA-6527-9fp8-r4x6) and `System.Security.Cryptography.Pkcs` 8.0.1 (GHSA-2fmv-rv2c-59x7). |
| Docker Compose and workflow YAML parsing | Passed | `docker compose config --quiet` and Prettier's YAML parser succeeded using temporary placeholder environment values; the temporary `.env` was removed. |
| Docker image builds | Blocked locally | The Docker CLI is installed, but the Docker Desktop Linux engine is not running (`dockerDesktopLinuxEngine` pipe unavailable). The CI workflow builds both images on GitHub-hosted runners. |
| Existing full Angular test command | Blocked by existing tests | `npm test -- --watch=false` cannot compile stale specs that import non-existent symbols/files (for example `Auth`, `./ticket`, `Login`, and `CreateTicket`). The pipeline runs the isolated ticket-queue spec configuration so the new tests are executable without rewriting unrelated legacy specs. |
| Live deployment | Not run | GitHub environment secrets, server `.env` files, GHCR read access, and target servers must be configured by the repository owner before deployment. |

There is no backend test project in the solution; the API was compile-validated but
not integration-tested against SQL Server or Ollama.
