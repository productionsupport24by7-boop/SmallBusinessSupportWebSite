# SupportOps Release 1 Security Checklist

## Authentication and identity

- [x] Replace hard-coded development/production JWT key in configuration.
- [x] Validate JWT key length and startup configuration.
- [x] Use `CheckPasswordSignInAsync` or equivalent lockout-enforced sign-in.
- [x] Add login throttling/rate limiting.
- [x] Implement logout/session revocation.
- [ ] Prepare MFA support for privileged accounts.
- [x] Add `PlatformAdmin` to legacy `Admin` users without removing the legacy role.
- [x] Add `OrganizationAdmin`, `PlatformAdmin`, and `SupportLead` roles.
- [ ] Prevent unauthorized role escalation.
- [x] Record organization create/update/status/member/setting actions in an audit table and structured logs.
- [ ] Add security/audit events for login and general user changes.

## Authorization

- [x] Replace key administrative and assignment role checks with permission policies.
- [ ] Add resource-based authorization for tickets, notes, and attachments.
- [x] Verify customer ownership.
- [x] Verify support-agent assignment or queue authorization.
- [x] Verify organization-administrator organization membership.
- [x] Verify platform-administrator scope for organization management; platform
  administrators still need active membership for tenant ticket access.
- [x] Ensure inaccessible ticket IDs return non-disclosing 404 responses.

## Tenant isolation

- [x] Add OrganizationId and OrganizationUser entities.
- [x] Resolve active organization from verified membership.
- [x] Ignore client-supplied OrganizationId; assign new tickets from server-side context.
- [x] Add tenant predicates to ticket and organization-owned queries.
- [x] Filter notes and activities by ticket organization.
- [x] Filter attachments by organization and visibility.
- [x] Filter notifications and email recipients by organization.
- [x] Backfill legacy tickets only when active membership verifies ownership; keep unmapped rows unassigned.
- [x] Add tenant-isolation integration tests for ticket reads and organization management.

## API and input security

- [x] Centralize ProblemDetails and exception handling.
- [x] Add correlation IDs to requests and logs.
- [ ] Add server-side validation for all request DTOs.
- [ ] Protect against mass assignment.
- [ ] Prevent XSS and encoded output issues.
- [ ] Preserve SQL injection protections through parameterized EF Core queries.
- [ ] Apply HTTPS in production.
- [ ] Configure secure headers and CORS allowlists.
- [x] Add rate limits to login; sensitive non-login operations remain to be evaluated.

## Ticket security

- [x] Customers can only access their own tickets.
- [x] Agents can only access assigned or explicitly authorized tickets.
- [x] Organization administrators cannot cross organization boundaries.
- [x] Assignment validates target agent, active state, and membership.
- [x] Enforce status transition rules.
- [x] Add RowVersion/concurrency handling.
- [x] Prevent unauthorized field updates.
- [x] Preserve immutable activity history.

## Invitations and organization onboarding

- [x] Store invitation token hashes rather than raw tokens.
- [x] Enforce one-time acceptance, revocation, and seven-day expiry.
- [x] Require HTTPS for the configured frontend URL outside loopback development.

## Notes
-
- [x] Customers can create/read public notes only.
- [x] Internal notes are never returned to customer API responses.
- [x] Internal notes are never included in customer emails.
- [x] Note operations verify ticket authorization and tenant ownership.
- [x] Record note creation in immutable activity history.

## Attachments
-
- [x] Verify extension, MIME type, size, and file signature.
- [x] Use unique storage keys and reject path traversal.
- [x] Store files outside SQL Server and outside the webroot.
- [x] Require authentication and ticket-level authorization for download.
- [x] Hide internal attachments from customers.
- [x] Add OrganizationId and soft deletion.
- [x] Add malware-scan status fields and integration points.
- [ ] Add Azure private-storage implementation for production.
- [x] Log upload/download/delete events without logging storage paths or PII.

## Email and notifications
-
- [x] Reuse EmailOutbox with bounded retries.
- [x] Route exhausted emails to Failed/dead-letter status.
- [x] Deduplicate recipients.
- [x] Exclude customers from internal-only notifications.
- [x] Exclude internal note/attachment content from customer email.
- [x] Do not expose passwords, JWTs, or confidential file URLs.
- [x] Redact recipient and raw exception details from worker logs.
- [ ] Add duplicate notification tests and outbox monitoring.

## PII and privacy

- [ ] Keep PII in DTOs/entities only where needed.
- [ ] Redact emails and user identifiers from verbose logs.
- [ ] Avoid ticket descriptions in unnecessary operational logs.
- [ ] Encrypt data in transit and at rest according to deployment controls.
- [ ] Document retention and deletion requirements.

## Supply chain and configuration

- [ ] Review the NuGet vulnerability warnings for
  `Microsoft.AspNetCore.WebUtilities`,
  `System.Security.Cryptography.Xml`, and
  `System.Security.Cryptography.Pkcs`.
- [ ] Move SMTP passwords and JWT keys to deployment secrets.
- [ ] Ensure `.env`, user-secrets, and private keys are excluded from source control.
- [ ] Verify Docker and reverse proxy deployment boundaries.
