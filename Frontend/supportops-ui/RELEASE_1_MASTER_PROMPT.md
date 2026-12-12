# SupportOps Release 1 – Master Implementation Prompt

## Project Objective

Implement Release 1 of SupportOps, a secure, multi-tenant production support and IT service management portal for small and medium-sized organizations.

The implementation must build upon the existing repository.

Do not generate a new application from scratch.

Do not discard existing working functionality.

First inspect the current source code and identify what has already been implemented.

The existing application uses:

- Angular 21
- ASP.NET Core 10
- Entity Framework Core 10
- SQL Server
- ASP.NET Core Identity
- JWT authentication
- Clean Architecture
- Existing ticket management
- Existing ticket activity tracking
- Existing support agent assignment
- Existing email infrastructure
- Existing Ollama integration

Preserve existing implementations whenever they are correct.

---

# PHASE 0 – Repository Assessment

Before writing code:

1. Inspect the complete repository structure.
2. Inspect all .NET projects and project references.
3. Inspect the Angular application.
4. Inspect existing database entities and EF configurations.
5. Inspect existing migrations.
6. Inspect Identity and JWT configuration.
7. Inspect role definitions and authorization.
8. Inspect ticket services and repositories.
9. Inspect ticket activity implementation.
10. Inspect email outbox and background service.
11. Inspect attachment and storage functionality, if present.
12. Inspect existing unit and integration tests.
13. Inspect environment configuration and secrets handling.

Create these assessment documents:

- docs/RELEASE_1_ASSESSMENT.md
- docs/RELEASE_1_ARCHITECTURE.md
- docs/RELEASE_1_IMPLEMENTATION_PLAN.md
- docs/RELEASE_1_SECURITY_CHECKLIST.md

For every requirement, classify it as:

- Complete
- Partially complete
- Missing
- Needs refactoring
- Blocked

Include the exact source files supporting each assessment.

Do not assume a feature is complete because a class or UI screen exists.

Verify its end-to-end behavior.

After completing the assessment, present the proposed implementation sequence and wait for approval before making broad architectural changes.

---

# SPRINT 1 – Architecture and Foundation

## Objectives

Establish a stable architecture for a multi-tenant application.

## Requirements

1. Review and preserve Clean Architecture.
2. Review dependency injection.
3. Introduce consistent error handling using ProblemDetails.
4. Introduce request correlation IDs.
5. Review application logging.
6. Introduce configuration validation.
7. Review health-check endpoints.
8. Review database migration strategy.
9. Review database indexing.
10. Review test project organization.
11. Introduce common audit fields where appropriate.
12. Plan organization and tenant relationships.

## Expected Deliverables

- Consistent exception middleware.
- Structured logging.
- Health checks.
- Configuration validation.
- Documented architecture.
- Initial automated tests.
- Database migration plan.

## Acceptance Criteria

- All projects build successfully.
- Existing endpoints continue to work.
- Errors return consistent responses.
- No secrets are committed.
- Health checks report application and database health.
- Existing functionality is not broken.

---

# SPRINT 2 – Authentication, Authorization and Security

## Objectives

Build secure identity and access management.

## Requirements

1. Review ASP.NET Core Identity.
2. Review JWT token creation and validation.
3. Review token expiration.
4. Implement or improve logout/session revocation.
5. Add account lockout.
6. Add login rate limiting.
7. Review password policies.
8. Add authorization policies.
9. Implement resource-based authorization.
10. Prepare MFA support for privileged accounts.
11. Add administrative audit events.
12. Prevent unauthorized role escalation.

## Roles

- PlatformAdmin
- OrganizationAdmin
- Customer
- SupportAgent
- SupportLead

Review existing roles before changing them.

Provide a safe migration for existing users and role assignments.

## Permissions

Implement a permission-based model.

Examples:

- Users.Manage
- Organizations.Manage
- Tickets.Create
- Tickets.Read.Own
- Tickets.Read.Organization
- Tickets.Assign
- Tickets.Update
- Notes.Create.Public
- Notes.Create.Internal
- Attachments.Upload
- Attachments.Download

Do not rely only on role-name checks scattered across controllers.

## Acceptance Criteria

- Anonymous users cannot access protected endpoints.
- Customers cannot access other customers' tickets.
- Agents can only access tickets they are authorized to handle.
- Organization administrators can only manage their organization.
- Platform administrators have only explicitly granted platform-level access.
- Unauthorized role changes are rejected.
- Security events are logged.

---

# SPRINT 3 – Multi-Tenant Organization Management

## Objectives

Introduce complete tenant isolation.

## Core Entities

Review and implement as appropriate:

### Organization

- Id
- Name
- Slug
- LegalName
- Status
- ContactEmail
- ContactPhone
- TimeZone
- CreatedOn
- UpdatedOn

### OrganizationUser

- Id
- OrganizationId
- UserId
- OrganizationRole
- IsActive
- JoinedOn

### OrganizationSetting

- Id
- OrganizationId
- SettingKey
- SettingValue
- UpdatedOn

Use appropriate unique constraints and indexes.

## Requirements

1. Create an organization.
2. Update organization details.
3. Activate or deactivate an organization.
4. Add users to an organization.
5. Remove or deactivate organization membership.
6. Assign organization-specific roles.
7. Support users belonging to multiple organizations only if the existing product design requires it.
8. Resolve the active organization from authenticated membership.
9. Apply tenant filters to organization-owned data.
10. Prevent cross-tenant access.
11. Record administrative actions.

## Critical Data Migration

Existing tickets and other records must be assigned to the correct organization.

Do not introduce non-null OrganizationId columns without a safe migration and backfill strategy.

Do not assign all existing records to an arbitrary tenant.

Use an explicit migration plan and verify data integrity before enforcing required tenant ownership.

## Acceptance Criteria

- Organization A cannot access Organization B data.
- All tenant-owned queries enforce organization boundaries.
- Membership is checked server-side.
- Tenant context cannot be overridden by an arbitrary frontend request.
- Existing data remains valid after migration.

---

# SPRINT 4 – Customer Onboarding and Service Agreements

## Objectives

Allow organizations to onboard customers and define their support relationship.

## Requirements

1. Organization administrator can invite customers.
2. Invitations use secure, time-limited tokens.
3. Invitation acceptance validates the token.
4. Prevent duplicate or unauthorized memberships.
5. Support user activation and deactivation.
6. Provide customer profile management.
7. Support organization-specific support contacts.
8. Implement service agreement records.

## ServiceAgreement Entity

Review and implement:

- Id
- OrganizationId
- Name
- Description
- EffectiveFrom
- EffectiveTo
- Status
- SupportHours
- CreatedOn
- UpdatedOn

Do not implement advanced SLA automation in this sprint.

## Acceptance Criteria

- Customers can join only through valid invitations or approved registration.
- Expired invitations cannot be accepted.
- Organization administrators cannot invite users to another organization.
- Service agreement information is tenant-isolated.
- Customer onboarding is auditable.

---

# SPRINT 5 – Advanced Ticket Management

## Objectives

Improve ticket management while preserving the existing implementation.

## Ticket Requirements

Review and extend the existing Ticket entity.

Potential fields:

- Id
- TicketNumber
- OrganizationId
- CustomerId
- Title
- Description
- Priority
- Status
- Category
- AssignedToUserId
- CreatedByUserId
- UpdatedByUserId
- ResolvedByUserId
- ResolutionDescription
- CreatedOn
- UpdatedOn
- ResolvedOn
- RowVersion

Only introduce fields that are not already present or represented correctly.

## Functionality

1. Create tickets.
2. View authorized tickets.
3. Update tickets.
4. Assign tickets to support agents.
5. Reassign tickets.
6. Filter tickets.
7. Search tickets.
8. Sort and paginate tickets.
9. Filter by status, priority, category, and assignee.
10. Support ticket resolution.
11. Support ticket reopening according to business rules.
12. Preserve ticket history.
13. Add concurrency protection.
14. Prevent unauthorized field modifications.

## Ticket Statuses

- Open
- In Progress
- Pending
- Resolved
- Closed

Define and validate allowed transitions.

## Priority

- Low
- Medium
- High
- Critical

## Acceptance Criteria

- All ticket operations enforce tenant and resource authorization.
- Customers can only access their authorized tickets.
- Agents can only access tickets within their authorized assignment or queue.
- Ticket assignment validates the target agent.
- Ticket transitions follow business rules.
- Pagination is performed server-side.
- Existing ticket activity continues to work.

---

# SPRINT 6 – Ticket Notes, Activities and Collaboration

## Objectives

Implement communication and audit history as separate features.

## TicketNote Entity

- Id
- TicketId
- OrganizationId
- Content
- Visibility
- CreatedByUserId
- CreatedOn
- UpdatedOn
- IsEdited

Visibility:

- Public
- Internal

## Business Rules

Customers:

- Can create public notes.
- Can read public notes.
- Cannot create internal notes.
- Cannot read internal notes.

Support agents:

- Can create public and internal notes if authorized.
- Can read notes for tickets they are authorized to access.

Administrators:

- Can access notes according to their organization or platform permissions.

Internal notes must never be returned to customer-facing API responses.

## TicketActivity

Continue using TicketActivity as the immutable audit timeline.

Record:

- Ticket creation.
- Ticket update.
- Assignment.
- Reassignment.
- Status change.
- Priority change.
- Resolution.
- Note creation.
- Attachment upload.
- Attachment deletion.

Avoid recording unnecessary PII in activity values.

## Angular UI

Add a ticket conversation section:

- Public/internal note indicator.
- Note author.
- Created timestamp.
- Note content.
- Add-note form.
- Permission-aware visibility.

Keep the audit timeline separate from user conversation.

## Acceptance Criteria

- Customers cannot read internal notes through any API.
- Customers cannot create internal notes.
- Unauthorized note updates or deletion are rejected.
- Activities are recorded correctly.
- Notes and activities are organization-scoped.
- Email notifications are triggered through the notification system, not directly from controllers.

---

# SPRINT 7 – Secure Attachments and File Management

## Objectives

Allow authorized users to attach documents and images to tickets.

## TicketAttachment Entity

- Id
- TicketId
- OrganizationId
- OriginalFileName
- StorageKey
- ContentType
- FileSize
- Visibility
- UploadedByUserId
- UploadedOn
- ScanStatus
- IsDeleted

Use actual project naming conventions where appropriate.

## Initial Upload Policy

Maximum file size: 10 MB per file.

Maximum files per upload: 5.

Initial permitted file types:

- JPG
- JPEG
- PNG
- PDF
- DOCX
- XLSX
- TXT
- CSV

These are configurable defaults, not permanent security guarantees.

## Security Requirements

1. Validate file extension.
2. Validate MIME type.
3. Validate file signature where appropriate.
4. Generate unique storage keys.
5. Store metadata in SQL Server.
6. Store file contents outside SQL Server.
7. Use private storage.
8. Enforce authorization on downloads.
9. Enforce organization ownership.
10. Prevent path traversal.
11. Prevent arbitrary file execution.
12. Add malware-scanning integration points.
13. Log upload and download events.
14. Support soft deletion where appropriate.
15. Apply note/ticket visibility rules to attachments.

Never expose internal storage paths or public file URLs.

## Storage Architecture

Implement an abstraction such as:

IFileStorageService

Development:

- Local file storage outside the webroot.

Production:

- Azure Blob Storage private containers.

Do not couple application services directly to Azure SDK classes.

## Angular UI

Implement:

- Upload control.
- File size/type validation.
- Upload progress.
- Attachment list.
- Download action.
- Delete action for authorized users.
- Clear error messages.

## Acceptance Criteria

- Unauthorized users cannot upload or download attachments.
- Cross-tenant downloads are rejected.
- Internal attachments are not exposed to customers.
- Files are stored privately.
- File metadata is stored consistently.
- Invalid and oversized files are rejected.

---

# SPRINT 8 – Email and Notification Management

## Objectives

Provide reliable email notifications and an extensible notification foundation.

## Requirements

Reuse the existing EmailOutbox implementation.

Review and improve:

- Outbox entity.
- Background email worker.
- Retry handling.
- Failure logging.
- Duplicate prevention.
- Notification templates.
- Configuration.
- Monitoring.

## Notification Events

Implement notifications for:

1. Ticket created.
2. Ticket assigned.
3. Ticket reassigned.
4. Ticket updated.
5. Public note added.
6. Internal note added, for authorized internal recipients only.
7. Ticket resolved.
8. Attachment uploaded, subject to visibility and recipient rules.
9. Customer invitation sent.

## Recipient Rules

Determine recipients from the ticket, organization membership, and notification preferences.

Potential recipients:

- Customer.
- Assigned agent.
- Authorized support lead.
- Organization administrator.

Do not automatically send every notification to every user.

Prevent duplicate recipients.

Never include internal notes or internal attachments in customer-facing notifications.

## Email Security

- Do not expose passwords or JWT tokens.
- Do not include sensitive PII unnecessarily.
- Do not attach confidential files directly.
- Use authenticated application links.
- Avoid exposing ticket content to unauthorized recipients.
- Keep email content tenant-aware.

## Reliability

- Queue emails asynchronously.
- Retry transient failures.
- Use bounded retry policies.
- Track failed and dead-letter messages.
- Prevent duplicate delivery where possible.
- Coordinate notification enqueueing with the underlying business transaction.
- Provide operational logs and health monitoring.

## Acceptance Criteria

- Ticket events enqueue the correct notifications.
- Failed emails are retried.
- Duplicate recipients are removed.
- Internal notes never reach customers.
- Notification failures do not silently lose the underlying ticket operation.
- Email templates are configurable.
- Email processing is observable.

---

# RELEASE 1 CROSS-CUTTING REQUIREMENTS

These requirements apply to every sprint.

## Application Security

- Follow OWASP ASVS principles.
- Use secure configuration.
- Use server-side authorization.
- Enforce tenant isolation.
- Protect against IDOR.
- Validate all input.
- Protect against SQL injection and XSS.
- Apply appropriate rate limits.
- Secure file storage and downloads.
- Keep sensitive data out of logs.
- Audit administrative actions.

## PII Protection

Identify personal information handled by the application.

Examples:

- Name.
- Email address.
- Phone number.
- Customer contact details.
- User identifiers.
- Support ticket contents.
- Uploaded documents.

Requirements:

- Collect only necessary data.
- Limit access according to permissions.
- Redact sensitive values from logs.
- Encrypt data in transit and at rest.
- Define retention requirements.
- Do not include sensitive information in unnecessary email notifications.

## Performance

Initial performance targets, subject to load testing:

- Common API requests: P95 below 500 ms.
- Pagination for large lists.
- Database indexes for frequently queried fields.
- Avoid N+1 queries.
- Avoid synchronous file processing.
- Use background workers for email.
- Support horizontal scaling where required.

## Availability and Recovery

Initial targets:

- Availability: 99.9%.
- RPO: 15 minutes.
- RTO: 4 hours.

Document the backup, restore, and disaster recovery approach.

These are target objectives, not claims that the system already meets them.

## Angular UX

Provide:

- Responsive layouts.
- Accessible controls.
- Consistent navigation.
- Loading indicators.
- Empty states.
- Error messages.
- Form validation.
- Confirmation dialogs for destructive actions.
- Role-aware menus and actions.

## Testing

Every sprint must include tests.

Required security scenarios:

- Cross-tenant ticket access.
- Unauthorized ticket assignment.
- Unauthorized organization management.
- Internal note exposure.
- Unauthorized attachment download.
- Role escalation.
- Invalid JWT.
- Expired invitation.
- Duplicate notification.

---

# RELEASE 1 DEFINITION OF DONE

A feature is complete only when:

1. Domain implementation is complete.
2. Application service/use case is complete.
3. Infrastructure implementation is complete where required.
4. API endpoint is complete.
5. API validation is implemented.
6. Server-side authorization is implemented.
7. Tenant isolation is verified.
8. Angular integration is complete where applicable.
9. Error handling is implemented.
10. Logging and audit requirements are implemented.
11. Database migrations are included.
12. Unit tests are passing.
13. Integration tests are passing where applicable.
14. Frontend build succeeds.
15. Backend build succeeds.
16. Existing functionality remains operational.
17. Documentation is updated.
18. No unresolved critical or high security issue is knowingly introduced.

---

# HOW COPILOT MUST WORK

Implement only one sprint or approved feature at a time.

For each sprint:

1. Inspect existing code.
2. Identify reusable code.
3. Provide a gap analysis.
4. List proposed file changes.
5. Explain database changes.
6. Explain security and authorization implications.
7. Implement backend in small steps.
8. Build and test backend.
9. Implement frontend.
10. Build and test frontend.
11. Run relevant integration tests.
12. Provide manual verification steps.
13. Update documentation.
14. Provide a completion report.

Do not start the next sprint automatically.

Wait for approval before moving to the next sprint.

If a requirement conflicts with existing architecture, explain the conflict and recommend the safest solution before making major changes.

Do not fabricate successful build or test results.

The final objective is a maintainable, secure, production-ready Release 1 of SupportOps.
