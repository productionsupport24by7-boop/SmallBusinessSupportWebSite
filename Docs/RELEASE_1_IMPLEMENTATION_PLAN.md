# SupportOps Release 1 Implementation Plan

## Proposed sequence

The master prompt requires one sprint at a time. The next proposed sprint is
**Sprint 1 – Architecture and Foundation**.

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

Add Organization and OrganizationUser entities, active-organization resolution,
tenant queries, memberships, organization management APIs, and backfill migrations.

### Sprint 4

Add secure invitation tokens, acceptance/expiration workflow, customer activation,
organization support contacts, and service agreements.

### Sprint 5

Add server-side pagination/filter/sort contracts, approved transition rules,
row-version concurrency, and tenant/permission checks for assignment and updates.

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

Broad implementation must start only after Sprint 1 is approved. This plan recommends
starting with Sprint 1 rather than Sprint 3 or another feature because organization
work depends on a stable foundation and permission model.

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
- Full role migration for every existing `Admin` user requires an approved tenant
  and organization mapping.


