# SmallBusinessSupportWebSite

## Role-based dashboard

Authenticated customers, support agents, support leads, organization administrators,
and platform administrators can open `/admin/dashboard`. The dashboard uses the
authenticated ticket API to show role-scoped ticket totals and recent tickets, and
provides quick links based on the user's role. Dashboard access is only a navigation
convenience; the API continues to enforce authorization and tenant scope.

## Ticket notes and attachments

Ticket details support public customer/agent notes, staff-only internal notes, and
private attachments. Customers can access only their tickets; Support Agents can
access tickets assigned to them; Admins can access all tickets. Internal notes and
attachments are omitted from customer responses and notifications.

The database migration for notes and attachment metadata is applied by the existing
startup migration process. Attachment bytes are stored outside `wwwroot` in
`Backend/SupportOps.API/App_Data/TicketAttachments` by default; override this with
the `TicketAttachments:LocalPath` configuration setting. The filesystem provider is
for local/single-instance use; configure a private shared storage provider before
running multiple production instances.

Uploads accept JPG, PNG, PDF, DOCX, XLSX, TXT, and CSV files, with a 10 MB per-file
limit and up to 5 files per request. The API validates the extension, supplied MIME
type, and file signature. Downloads require authentication and ticket-level
authorization.

Ticket notifications and organization invitations are written to `EmailOutbox`.
The Docker Compose deployment enables the `EmailOutbox` worker by default; set
`EMAIL_OUTBOX_ENABLED=false` to disable delivery or
`EMAIL_OUTBOX_POLLING_INTERVAL_SECONDS` to change its polling interval. Configure
SMTP in the deployment environment using `SmtpSettings__Host`,
`SmtpSettings__Port`, `SmtpSettings__UserName`, `SmtpSettings__Password`,
`SmtpSettings__FromEmail`, and optionally `SmtpSettings__FromName` and
`SmtpSettings__UseStartTls`. The development configuration intentionally leaves
email delivery disabled; enable it with `EmailOutbox__Enabled=true` and configure
SMTP if local delivery is required. An invitation response means the email was
queued, not that the SMTP server accepted or delivered it.

## Ticket queue and AI assistance

The ticket queue provides text search, status/priority/category filters, assignment
filters for Admins, and clickable queue counts. The ticket detail page includes a
read-only AI assistant for summaries and troubleshooting suggestions. It uses the
existing Ollama-backed agent and permission-checked ticket lookup; it cannot edit,
assign, resolve, or close tickets. AI suggestions are advisory and should be
reviewed before use. Configure `Ollama__BaseUrl` and `Ollama__Model` for the API
environment and ensure the configured Ollama endpoint is reachable from the API.

## Database-driven website content

The public Home, About, Services, and Contact pages load published content from
`/api/site-content`; additional published pages are routed by their slug. Admins
can create, edit, publish, reorder, and delete custom pages and sections at
`/admin/site-content`. Built-in page URLs and records are protected from deletion.
The first application startup seeds editable starter content after applying the
`AddSiteContentPages` migration. Contact submissions remain in the existing
contact workflow, while service choices are populated from published Services
sections.

The CMS API has public read routes and Admin-only management routes. Example
requests are in
[`Backend/SupportOps.API/SupportOps.API.http`](./Backend/SupportOps.API/SupportOps.API.http).
Run the backend unit and HTTP integration tests with
`dotnet test Backend/SupportOps.Tests/SupportOps.Tests.csproj`; run the focused
CMS frontend tests from `Frontend/supportops-ui` with `npm run test:site-content`.

## Docker and CI/CD

The API and Angular SSR UI have Dockerfiles and are orchestrated by
[`docker-compose.yml`](./docker-compose.yml). The web container proxies `/api`
requests to the API container, so the public reverse proxy only needs to route to
the web container. Compose binds the web and API ports to loopback by default;
configure the host's reverse proxy to reach `127.0.0.1:WEB_PORT` (default `8521`).

On each test and production server:

1. Install Docker Engine and the Docker Compose plugin. The deployment account
   must own its deployment directory and be allowed to run Docker.
2. Authenticate that account to GHCR with a token that has `read:packages`
   access. Do not put that token in the repository.
3. Create a private `.env` file in the deployment directory before the first
   deploy. Set `DEFAULT_CONNECTION`, `JWT_KEY`, `JWT_ISSUER`, and `JWT_AUDIENCE`.
   Use a unique, high-entropy JWT key for each environment. Optional settings
   include `API_PORT`, `WEB_PORT`, `OLLAMA_BASE_URL`, `OLLAMA_MODEL`,
   `EMAIL_OUTBOX_ENABLED`, `EMAIL_OUTBOX_POLLING_INTERVAL_SECONDS`, and the SMTP
   settings listed above. The configured SQL Server must be reachable from the
   API container; attachments persist in a Docker volume.
4. In GitHub, create the `test` and `production` environments and configure each
   with `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`, `DEPLOY_KNOWN_HOSTS`, and
   `DEPLOY_PATH`. `DEPLOY_PATH` must be an absolute path using letters, numbers,
   `/`, `_`, or `-`; the deployment user must be able to write there. Configure
   required reviewers on `production` to gate production deployments.

Pull requests run the .NET build and unit/integration tests, ticket-queue and CMS
frontend tests/build, and Docker image builds.
Pushing to `Develop` deploys to `test`; pushing to `main` deploys to
`production`. A manual deployment can target either GitHub environment. The
deploy workflow runs .NET tests/build and frontend tests/build before publishing images.
The workflow does not provision SQL Server, Ollama, DNS, or a reverse proxy.

The local validation results for this change are recorded in
[`Docs/ticketing-upgrade-validation-2026-12-06.md`](./Docs/ticketing-upgrade-validation-2026-12-06.md).
CMS-specific test results are recorded in
[`Docs/cms-test-results-2026-12-07.md`](./Docs/cms-test-results-2026-12-07.md).

For local development, Angular proxies `/api` requests to
`http://localhost:5263`; start the API before using the UI.