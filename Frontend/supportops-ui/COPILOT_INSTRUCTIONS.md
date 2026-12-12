# SupportOps – GitHub Copilot Project Instructions

## 1. Project Overview

You are working on SupportOps, a production-grade, multi-tenant IT Service Management (ITSM) and production support portal designed for small and medium-sized organizations.

The application must support customers, support agents, organization administrators, and platform administrators.

The goal is to build a secure, scalable, maintainable SaaS application following Clean Architecture and SOLID principles.

Do not treat this as a demonstration or tutorial application. Implement production-quality functionality with appropriate validation, authorization, logging, error handling, testing, and documentation.

## 2. Existing Technology Stack

Preserve the existing technology stack unless a technical change is explicitly approved.

### Backend

- ASP.NET Core 10 Web API
- C#
- Entity Framework Core 10
- SQL Server
- ASP.NET Core Identity
- JWT authentication
- Clean Architecture
- Dependency Injection
- Background services
- Swagger / OpenAPI

### Frontend

- Angular 21
- TypeScript
- Angular standalone components where appropriate
- Reactive Forms
- Angular Signals where useful
- RxJS
- Responsive CSS

### Integrations

- Email notifications through the existing email infrastructure.
- Local file storage for development.
- Azure Blob Storage abstraction for production.
- Ollama AI integration already present in the application.

## 3. Existing Solution Architecture

Maintain the following dependency direction:

SupportOps.API
-> SupportOps.Application
-> SupportOps.Domain

SupportOps.Infrastructure
-> SupportOps.Application
-> SupportOps.Domain

SupportOps.Application
-> SupportOps.Domain

SupportOps.Domain
-> No project dependencies

Never introduce circular project dependencies.

### Domain

Contains:

- Entities
- Enums
- Value objects
- Domain rules
- Domain events where appropriate

### Application

Contains:

- DTOs
- Interfaces
- Business services
- Use cases
- Validators
- Authorization requirements
- Application-level exceptions

### Infrastructure

Contains:

- EF Core DbContext
- Entity configurations
- Repository implementations
- Identity implementation
- Email services
- File storage implementations
- Background services
- External integrations

### API

Contains:

- Controllers
- Middleware
- Authentication configuration
- Authorization configuration
- Dependency registration
- API exception handling
- Swagger configuration

### Angular

Contains:

- Core services
- Authentication
- Route guards
- HTTP interceptors
- Feature modules or feature areas
- Shared components
- Models
- Responsive layouts

## 4. Mandatory Development Rules

1. Inspect the existing solution before modifying anything.
2. Reuse existing entities, DTOs, interfaces, services, and components wherever possible.
3. Do not create duplicate implementations.
4. Do not replace working functionality without a clear technical reason.
5. Do not introduce unnecessary NuGet or npm packages.
6. Follow SOLID principles and Clean Architecture.
7. Use asynchronous operations for I/O.
8. Use CancellationToken for asynchronous operations where appropriate.
9. Use dependency injection.
10. Keep controllers thin. Business logic belongs in Application services.
11. Use DTOs rather than exposing EF entities directly through APIs.
12. Validate all incoming requests on the server.
13. Never trust frontend authorization.
14. Never hardcode secrets, passwords, tokens, or connection strings.
15. Use database migrations for schema changes.
16. Preserve existing API contracts unless a change is required and documented.
17. Avoid unnecessary breaking changes.
18. Use UTC for stored timestamps.
19. Use structured logging.
20. Add tests for new business logic and security-sensitive behavior.

## 5. Multi-Tenant Architecture

SupportOps must support multiple independent organizations.

Every tenant-owned record must be associated with an OrganizationId directly or through a well-defined parent relationship.

Tenant isolation must be enforced in the backend.

Requirements:

- Resolve the organization context from the authenticated user and validated membership.
- Never trust OrganizationId supplied by the frontend without authorization checks.
- Apply tenant filtering to all tenant-owned queries.
- Validate tenant ownership before reading, modifying, deleting, or downloading resources.
- Prevent cross-tenant access through guessed IDs.
- Ensure background jobs and email notifications preserve tenant boundaries.
- Include OrganizationId in audit and operational logs where appropriate.
- Plan and test migrations for existing records before introducing tenant constraints.

Platform administrators may access multiple organizations according to explicit permissions.

Organization administrators must only manage their own organization.

## 6. Authentication and Authorization

Use ASP.NET Core Identity and JWT.

Support the following roles:

- PlatformAdmin
- OrganizationAdmin
- Customer
- SupportAgent
- SupportLead

Existing role names must be reviewed and migrated safely rather than replaced blindly.

Use permission-based authorization for sensitive operations.

Examples:

- Organizations.Manage
- Users.Manage
- Tickets.Create
- Tickets.Read.Own
- Tickets.Read.Organization
- Tickets.Assign
- Tickets.Update
- Notes.Create.Public
- Notes.Create.Internal
- Attachments.Upload
- Attachments.Download
- Reports.View

Apply authorization at the API/application boundary.

Use resource-based authorization for tickets, notes, and attachments.

A user must never gain access merely because they know another resource's ID.

## 7. Security and Privacy

Follow OWASP ASVS principles and secure coding practices.

Mandatory protections:

- HTTPS in production.
- Secure JWT validation.
- Password policies.
- Account lockout and rate limiting.
- MFA readiness for privileged accounts.
- Server-side authorization.
- Input validation.
- Output encoding.
- Protection against SQL injection, XSS, CSRF where applicable, IDOR, SSRF, and mass assignment.
- Secure HTTP headers.
- Secrets stored outside source control.
- Safe file upload and download.
- Private file storage.
- PII minimization.
- Sensitive-data redaction in logs.
- Audit logging for administrative and security-sensitive actions.

Never return internal notes to customers.

Never expose secrets, passwords, access tokens, internal storage keys, or sensitive customer information in API responses.

## 8. Ticket Management Rules

Ticket activities and ticket notes are separate concepts.

TicketActivity:

- System audit history.
- Records changes such as creation, assignment, status changes, and updates.
- Must not be editable by normal users.

TicketNote:

- User communication and progress updates.
- Supports Public and Internal visibility.
- Customers can create and read public notes only.
- Agents and authorized administrators may create public or internal notes.
- Internal notes must never be visible to customers or included in customer emails.

Ticket updates must enforce role, tenant, assignment, and ticket-status rules.

## 9. File Attachment Rules

Do not store large file contents directly in SQL Server ticket records.

Store attachment metadata in SQL Server and file contents in a storage provider.

Implement an abstraction so development can use local storage and production can use Azure Blob Storage.

Validate:

- File extension.
- MIME type.
- File signature where applicable.
- File size.
- Upload authorization.
- Tenant ownership.
- Ticket access.

Use unique storage keys.

Never expose physical storage paths or public blob URLs.

Require authenticated authorization for downloads.

Provide a malware-scanning integration point before production deployment.

## 10. Email and Notifications

Reuse the existing email outbox infrastructure.

Email delivery must be asynchronous.

Business operations and notification enqueueing should be transactionally coordinated where possible.

Requirements:

- Retry transient failures.
- Prevent duplicate notifications.
- Log failures without exposing sensitive information.
- Avoid including internal notes in customer emails.
- Send secure links rather than sensitive file attachments.
- Support notification templates.
- Support customer, agent, and administrator recipients according to notification rules.

## 11. Database Rules

Use EF Core migrations.

Use explicit entity configurations.

Add appropriate:

- Primary keys
- Foreign keys
- Unique constraints
- Indexes
- Maximum lengths
- Required fields
- Delete behaviors

Consider concurrency handling for records that can be modified by multiple users.

Do not use cascade deletion for important audit history without explicit justification.

Avoid storing unnecessary PII.

## 12. Angular Development Rules

Use Angular best practices.

- Prefer standalone components.
- Use Reactive Forms for complex forms.
- Use Signals for appropriate local UI state.
- Centralize HTTP communication in services.
- Use typed API models.
- Use HTTP interceptors for authentication and standardized error handling.
- Use route guards for navigation convenience, not as a replacement for backend authorization.
- Show meaningful loading, empty, success, and error states.
- Keep UI responsive and accessible.
- Avoid duplicate API calls.
- Avoid putting business logic in templates.
- Never store sensitive authentication information in localStorage.
- Preserve the existing sessionStorage token strategy unless a security review approves a change.

## 13. Testing Requirements

For new functionality, add appropriate tests.

Backend:

- Unit tests for business rules.
- Authorization tests.
- Tenant isolation tests.
- API integration tests.
- Validation tests.

Frontend:

- Component tests.
- Service tests.
- Form validation tests.
- Permission-based UI tests.

Critical security tests:

- Customer cannot access another customer's ticket.
- Agent cannot access an unauthorized ticket.
- Organization administrator cannot access another tenant.
- Customer cannot view internal notes.
- Unauthorized users cannot download attachments.
- Cross-tenant API requests are rejected.

## 14. Error Handling and Logging

Use centralized exception handling.

Return consistent API error responses, preferably ProblemDetails.

Do not expose:

- Stack traces in production.
- SQL errors.
- Internal implementation details.
- Secrets.
- Sensitive PII.

Use structured logging and correlation IDs.

## 15. Copilot Working Instructions

Before implementing a feature:

1. Inspect the current codebase.
2. Identify relevant files and dependencies.
3. Explain the intended changes.
4. Identify database migration requirements.
5. Identify authorization and tenant-isolation requirements.
6. Identify tests that must be added.

Then implement the feature in small, reviewable steps.

After implementation:

1. Build the affected .NET projects.
2. Run relevant backend tests.
3. Run Angular build.
4. Run relevant frontend tests.
5. Review security implications.
6. Report all changed files.
7. Report migrations and commands.
8. Explain manual verification steps.
9. Identify incomplete items honestly.

Never claim that a feature is complete if it only has a frontend implementation or a placeholder backend.

Do not silently skip failing tests or builds.

## 16. Release 1 Scope Control

Release 1 includes:

- Architecture foundation.
- Authentication and authorization.
- Multi-tenant organization management.
- Customer onboarding.
- Service agreements.
- Advanced ticket management.
- Ticket notes and activity history.
- Secure file attachments.
- Email and notifications.

Do not begin advanced SLA automation, billing, dynamic CMS, advanced AI automation, or enterprise reporting unless specifically requested.

The existing Ollama AI integration must remain functional, but advanced agentic AI is outside Release 1.

Prioritize secure, complete, testable functionality over generating large amounts of code quickly.
