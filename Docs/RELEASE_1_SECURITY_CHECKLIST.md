# SupportOps Release 1 Security Checklist

## Authentication and identity

- [x] Replace hard-coded development/production JWT key in configuration.
- [x] Validate JWT key length and startup configuration.
- [x] Use `CheckPasswordSignInAsync` or equivalent lockout-enforced sign-in.
- [x] Add login throttling/rate limiting.
- [x] Implement logout/session revocation.
- [ ] Prepare MFA support for privileged accounts.
- [ ] Safely migrate `Admin` to `OrganizationAdmin`/`PlatformAdmin`.
- [x] Add `OrganizationAdmin`, `PlatformAdmin`, and `SupportLead` roles.
- [ ] Prevent unauthorized role escalation.
- [ ] Add security/audit events for login, role changes, user changes, and tenant changes.

## Authorization

- [x] Replace key administrative and assignment role checks with permission policies.
- [ ] Add resource-based authorization for tickets, notes, and attachments.
- [ ] Verify customer ownership.
- [ ] Verify support-agent assignment or queue authorization.
- [ ] Verify organization-administrator organization membership.
- [ ] Verify platform-administrator platform scope.
- [ ] Ensure deleted or inaccessible resource IDs return non-disclosing responses.

## Tenant isolation

- [ ] Add OrganizationId and OrganizationUser entities.
- [ ] Resolve active organization from verified membership.
- [ ] Reject frontend-supplied OrganizationId unless explicitly authorized.
- [ ] Add tenant predicates to all ticket and organization-owned queries.
- [ ] Filter notes and activities by ticket organization.
- [ ] Filter attachments by organization and visibility.
- [ ] Filter notifications and email recipients by organization.
- [ ] Backfill existing tickets through an explicit reviewed migration plan.
- [ ] Add tenant-isolation tests for every critical operation.

## API and input security

- [ ] Centralize ProblemDetails and exception handling.
- [ ] Add correlation IDs to requests and logs.
- [ ] Add server-side validation for all request DTOs.
- [ ] Protect against mass assignment.
- [ ] Prevent XSS and encoded output issues.
- [ ] Preserve SQL injection protections through parameterized EF Core queries.
- [ ] Apply HTTPS in production.
- [ ] Configure secure headers and CORS allowlists.
- [ ] Add rate limits to login and sensitive operations.

## Ticket security

- [ ] Customers can only access their own tickets.
- [ ] Agents can only access assigned or explicitly authorized tickets.
- [ ] Organization administrators cannot cross organization boundaries.
- [ ] Assignment validates target agent, active state, and membership.
- [ ] Enforce status transition rules.
- [ ] Add RowVersion/concurrency handling.
- [ ] Prevent unauthorized field updates.
- [ ] Preserve immutable activity history.

## Notes

- [ ] Customers can create/read public notes only.
- [ ] Internal notes are never returned to customer API responses.
- [ ] Internal notes are never included in customer emails.
- [ ] Note operations verify ticket authorization and tenant ownership.
- [ ] Record note creation in immutable activity history.

## Attachments

- [ ] Verify extension, MIME type, size, and file signature.
- [ ] Use unique storage keys and reject path traversal.
- [ ] Store files outside SQL Server and outside the webroot.
- [ ] Require authentication and ticket-level authorization for download.
- [ ] Hide internal attachments from customers.
- [ ] Add OrganizationId and soft deletion.
- [ ] Add malware-scan status/integration.
- [ ] Add Azure private-storage implementation for production.
- [ ] Log upload/download/delete events without logging storage paths or PII.

## Email and notifications

- [ ] Reuse EmailOutbox with bounded retries.
- [ ] Remove failed/dead-letter silent-loss behavior.
- [ ] Deduplicate recipients.
- [ ] Exclude customers from internal-only notifications.
- [ ] Exclude internal note/attachment content from customer email.
- [ ] Do not expose passwords, JWTs, or confidential file URLs.
- [ ] Validate SMTP configuration and redact credentials/log values.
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
