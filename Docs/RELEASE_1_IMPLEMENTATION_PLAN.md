# SupportOps Release 1 Implementation Plan

## Proposed sequence

The master prompt requires one sprint at a time. Sprints 1–5 are implemented; the
next proposed sprint is **Sprint 6 – Tenant-Aware Notes and Activities**.

The master-prompt work should proceed in this order:

1. Sprint 1: stable foundation
2. Sprint 2: authentication, permissions, and security
3. Sprint 3: organizations and tenant isolation
4. Sprint 4: invitations and service agreements
5. Sprint 5: ticket queue, filtering, pagination, and transitions
6. Sprint 6: tenant-aware notes and activities
7. Sprint 7: tenant-aware attachments and storage
8. Sprint 8: notification reliability

CMS work is already implemented and should be preserved. Ollama remains an existing
functional integration and must not be replaced or expanded in Release 1.

## Sprint 1 proposed file changes

Likely code changes:

- `Backend/SupportOps.API/Program.cs`
- `Backend/SupportOps.API/Configuration/*`
- `Backend/SupportOps.API/Middleware/*` (new)
- `Backend/SupportOps.API/Controllers/HealthController.cs`
- `Backend/SupportOps.Infrastructure/DependencyInjection/DependencyInjection.cs`
- `Backend/SupportOps.Infrastructure/Data/SupportOpsDbContext.cs`
- `Backend/SupportOps.Tests/*`
- Configuration files and deployment environment documentation

Proposed work:

- Add centralized `ProblemDetails` exception handling.
- Add correlation-ID middleware and structured log properties.
- Add startup configuration validation for database, JWT, SMTP, and email settings.
- Replace the static health endpoint with application/database health checks.
- Consolidate duplicate service registrations.
- Add/adjust entity indexes and migration-plan documentation.
- Add focused tests for error responses and health/configuration behavior.

## Sprint 1 database changes

Sprint 1 itself should not add tenant columns. It should assess existing migrations,
indexes, and startup migration behavior. If index-only migration work is approved,
create an EF migration that is backward-compatible.

## Sprint 1 security implications

- Remove committed JWT secrets and replace them with environment/user-secret
  configuration.
- Prevent stack traces and internal database details in API responses.
- Ensure correlation IDs do not include secrets or PII.
- Verify health endpoints do not expose sensitive operational data.

## Sprint 1 acceptance checks

- .NET solution builds.
- Existing backend tests pass.
- Angular build and focused tests pass.
- Protected endpoints return consistent problem responses.
- Health endpoint reports application and database state.
- No secret is newly committed.

## Sprint 2 and later planning

### Sprint 2

Add permission claims/policies, lockout sign-in enforcement, login throttling, logout
or revocation, audit events, and migration-safe role aliases. Update identity seeding
and test role escalation.

### Sprint 3

Implemented: organization entities and management APIs, active-membership resolution,
tenant-scoped ticket access, and the first nullable tenant migration. The migration
does not guess tenant ownership; startup seeding backfills a legacy ticket only when
its customer has a verified active organization membership.

### Sprint 4

Implemented: hashed, one-time invitation tokens with a seven-day expiry, invitation
acceptance and revocation, customer activation, organization support contacts, and
service-agreement management with audit events.

### Sprint 5

Implemented: tenant-scoped server-side pagination, filtering and sorting, the
approved ticket-transition rules, row-version concurrency, and tenant/permission
checks for assignment and updates. Angular queue controls use these server-side
contracts and surface stale-update conflicts.

### Sprint 6

Add tenant-aware note queries and immutable activity coverage while preserving public
and internal filtering.

### Sprint 7

Add OrganizationId and soft-delete fields to attachments, Azure storage
implementation, deletion endpoints, and scan-status workflow.

### Sprint 8

Add notification templates, deduplicated recipients, bounded retry/dead-letter
handling, and tenant-aware email events.

## Approval gate

Sprints 1–5 are implemented. Continue with Sprint 6 only after review of the current
changes.

## Sprint 1 completion report

Status: Implemented and verified.

Completed:

- Added centralized correlation-ID middleware.
- Added centralized exception middleware that returns RFC-style ProblemDetails.
- Added startup configuration validation for database and JWT settings.
- Replaced the static health response with a database-aware health check.
- Removed the committed JWT key from source configuration.
- Consolidated the duplicate DbContext registration.
- Added middleware unit coverage.

Verified:

- `dotnet build Backend/SupportOps.slnx`: passed.
- `dotnet test Backend/SupportOps.Tests/SupportOps.Tests.csproj`: 8 passed.
- `npm run build`: passed with existing bundle/CSS budget warnings.
- `npm run test:ticket-queue`: 4 passed.
- `npm run test:site-content`: 2 passed.

Remaining Sprint 1 items:

- Serilog correlation/log configuration can be expanded after the current foundation
  is approved.
- Database health execution uses a raw `SELECT 1` probe and can be replaced with the
  repository's standard EF health package if that package is introduced intentionally.
- NuGet vulnerability warnings require supply-chain review.

## Sprint 2 completion report

Status: Implemented and verified.

Completed:

- Added permission constants and centralized role-based authorization policies.
- Added `PlatformAdmin`, `OrganizationAdmin`, and `SupportLead` roles to seeding.
- Preserved `Admin` for migration-safe compatibility.
- Granted the seeded default admin both `Admin` and `PlatformAdmin`.
- Changed login to Identity lockout-aware sign-in using
  `CheckPasswordSignInAsync`.
- Added login rate limiting for five attempts per minute.
- Added JWT security-stamp claims and security-stamp validation.
- Added a server-side logout endpoint that rotates the user's security stamp.
- Updated Angular logout to notify the server before clearing session storage.
- Applied permission policies to ticket assignment, user administration, and CMS
  administration.

Verified:

- `dotnet build Backend/SupportOps.slnx`: passed.
- `dotnet test Backend/SupportOps.Tests/SupportOps.Tests.csproj`: 8 passed.
- `npm run build`: passed with existing bundle/CSS budget warnings.
- `npm run test:ticket-queue`: 4 passed.
- `npm run test:site-content`: 2 passed.

Remaining Sprint 2 items:

- MFA enrollment and verification for privileged accounts.
- Dedicated administrative audit-event storage; this sprint currently provides
  structured logout/security logging.

## Sprint 3 completion report

Status: Implemented and verified.

Completed:

- Added Organization, OrganizationUser, OrganizationSetting, and OrganizationAuditLog
  entities, indexes, constraints, and EF configuration.
- Added organization create/read/update, activate/deactivate, membership, role,
  settings, and audit endpoints. Platform administrators manage organizations
  platform-wide; organization administrators are restricted to their active
  membership.
- Enforced one organization membership per user at a time.
- Resolved tenant scope server-side from the authenticated user and active database
  membership; ticket APIs do not accept a client-selected organization.
- Scoped ticket reads, writes, assignments, activities, notes, attachments, support
  agent lookups, and notification recipients by the current organization.
- Added a backward-compatible migration with nullable Tickets.OrganizationId. It
  deliberately leaves all existing tickets unassigned; no default tenant is created.
- Added an additive startup role assignment from legacy Admin to PlatformAdmin and
  revoke existing tokens when the role is added.

Verified:

- Backend API build passed.
- Full backend test suite passed (10 tests), including organization tenant-isolation
  integration tests (2 tests).
- EF Core reports no pending model changes after the migration snapshot update.

Migration follow-up:

- Verify ticket/organization references and the remaining unmapped rows before any
  future required-OrganizationId migration.
- Apply and verify the migration against the target SQL Server before deployment.

## Sprint 4 and Sprint 5 completion report

Status: Implemented and focused checks passed.

Completed:

- Added the organization, invitation, acceptance, and service-agreement management
  pages, plus navigation and a public invitation acceptance page.
- Added hashed invitation persistence, seven-day expiry, revocation, acceptance,
  membership creation, outbox email, and organization audit records.
- Added service-agreement create, read, update, and cancel endpoints and pages.
- Added a paged ticket queue API with tenant, role, search, status, priority,
  category, assignment, sorting, and page-size filters.
- Kept the existing `GET /api/tickets/my` array contract.
- Added ticket transition enforcement, customer-field restrictions, SQL rowversion
  persistence, conflict responses, and stale-update handling in the UI.
- Added focused integration coverage for tenant isolation, ticket pagination and
  transitions, assignment authorization/concurrency, invitation acceptance/expiry,
  and service-agreement permissions.

Verified:

- Backend solution build passed.
- Sprint 4/5 integration tests passed (7 tests).
- Ticket queue UI tests passed (3 tests).
- Angular production build passed with existing bundle/style budget warnings.
- EF migration and model snapshot include the invitation, agreement, ticket
  rowversion, and queue-index changes.

Deployment configuration:

- Set `Frontend:BaseUrl` to the public HTTPS frontend URL. HTTP is permitted only
  for loopback development.

## Sprint 6, 7, and 8 completion report

Status: Implemented and verified in the current workspace.

Completed:

- Tenant-scoped ticket notes and immutable activities are preserved, with public/internal
  filtering enforced for customer-facing responses.
- Platform-administrator activity and communication access now resolves through ticket
  ownership instead of requiring an active organization context.
- Attachment metadata now includes organization ownership, soft deletion, deletion time,
  and scan status.
- Added a staff-only attachment deletion endpoint and Angular deletion confirmation flow.
- Attachment reads exclude deleted files and customer reads exclude internal attachments.
- Attachment storage remains outside the web root and private local storage is used for
  development/single-instance deployments.
- Email failures are bounded to five retries and reach `Failed` dead-letter status.
- Outbox logging excludes recipient email addresses and avoids storing raw exception messages.

Remaining deployment items:

- Add an Azure Blob Storage implementation for multi-instance production storage.
- Add a malware scanner integration and operational scan-status transitions.
- Add retry backoff scheduling and an admin-visible failed-outbox monitoring endpoint.


