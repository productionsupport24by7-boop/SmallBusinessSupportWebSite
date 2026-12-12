# SupportOps Release 1 Assessment

Date: 2026-12-10

## Repository and baseline

The repository is a .NET 10 / Angular 21 application with existing ticket, activity,
notes, attachments, CMS, email-outbox, and Ollama functionality. The backend solution
contains Domain, Application, Infrastructure, API, Shared, and Tests projects.

Verified baseline:

- `dotnet build Backend/SupportOps.slnx`: passed.
- `dotnet test Backend/SupportOps.Tests/SupportOps.Tests.csproj`: 6 passed.
- `npm run build`: passed with Angular bundle/CSS budget warnings.
- `npm run test:ticket-queue`: 4 passed.
- `npm run test:site-content`: 2 passed.
- The first parallel .NET build/test attempt encountered a temporary DLL file-lock
  conflict; a serial rerun passed.
- NuGet reports known vulnerability warnings for
  `Microsoft.AspNetCore.WebUtilities`, `System.Security.Cryptography.Xml`, and
  `System.Security.Cryptography.Pkcs`. These require supply-chain review.

## Status vocabulary

- **Complete**: implemented and validated end-to-end.
- **Partially complete**: implementation exists but misses Release 1 requirements.
- **Missing**: no implementation or insufficient implementation found.
- **Needs refactoring**: working behavior exists but does not meet a production requirement.
- **Blocked**: cannot be completed until a required decision, secret, service, or migration is provided.

## Phase 0 assessment

| Requirement | Status | Evidence |
|---|---|---|
| Clean Architecture foundation | Partially complete | Project references and folders are established. Inspect [Program.cs](../Backend/SupportOps.API/Program.cs), [DependencyInjection.cs](../Backend/SupportOps.Infrastructure/DependencyInjection/DependencyInjection.cs), and the four project `csproj` files. Some service registration is duplicated. |
| ASP.NET Identity and JWT | Needs refactoring | [ApplicationUser.cs](../Backend/SupportOps.Infrastructure/Identity/ApplicationUser.cs), [AuthenticationService.cs](../Backend/SupportOps.Infrastructure/Services/AuthenticationService.cs), [JwtTokenGenerator.cs](../Backend/SupportOps.Infrastructure/Security/JwtTokenGenerator.cs), and [Program.cs](../Backend/SupportOps.API/Program.cs). Login uses password validation but does not use `CheckPasswordSignInAsync`, so lockout and sign-in policies are not fully enforced. |
| Roles | Needs refactoring | Existing roles are `Admin`, `Customer`, and `SupportAgent`. The required Release 1 names include `PlatformAdmin`, `OrganizationAdmin`, and `SupportLead`, and `Admin` should be migrated safely rather than replaced blindly. Evidence: [Dbseeder.cs](../Backend/SupportOps.Infrastructure/Data/Dbseeder.cs) and ticket role checks. |
| Permission model | Missing | Authorization is role-name based in [TicketsController.cs](../Backend/SupportOps.API/Controllers/TicketsController.cs) and Angular route guards. No permission claims or permission policies exist. |
| Organization/tenant entities | Missing | No Organization, OrganizationUser, or OrganizationSetting entity or DbSet exists. [SupportOpsDbContext.cs](../Backend/SupportOps.Infrastructure/Data/SupportOpsDbContext.cs) has no tenant context. |
| Ticket tenant ownership | Missing | [Ticket.cs](../Backend/SupportOps.Domain/Entities/Ticket.cs) has no OrganizationId. Tickets are isolated only by CustomerId or AssignedToUserId. |
| Ticket create/read/update/assign | Partially complete | [TicketService.cs](../Backend/SupportOps.Application/Services/TicketService.cs), [TicketRepository.cs](../Backend/SupportOps.Infrastructure/Repositories/TicketRepository.cs), and [TicketsController.cs](../Backend/SupportOps.API/Controllers/TicketsController.cs). Basic operations exist, but pagination, search/sort/filter API contracts, and transition validation are incomplete. |
| Ticket status transitions | Needs refactoring | Allowed status values are checked in [TicketService.cs](../Backend/SupportOps.Application/Services/TicketService.cs), but there is no centralized transition matrix and reopening/closing rules are not fully explicit. |
| Concurrency protection | Missing | [Ticket.cs](../Backend/SupportOps.Domain/Entities/Ticket.cs) has no RowVersion; repository updates overwrite entity values. |
| Ticket notes | Complete for core behavior | [TicketNote.cs](../Backend/SupportOps.Domain/Entities/TicketNote.cs), [TicketNoteConfiguration.cs](../Backend/SupportOps.Infrastructure/Data/Configurations/TicketNoteConfiguration.cs), and [TicketCommunicationService.cs](../Backend/SupportOps.Infrastructure/Services/TicketCommunicationService.cs). Public/internal filtering and customer restrictions are implemented. No note edit/delete API exists, but Release 1 does not require it. |
| Ticket activity | Complete for core behavior | [TicketActivity.cs](../Backend/SupportOps.Domain/Entities/TicketActivity.cs), [TicketActivityConfiguration.cs](../Backend/SupportOps.Infrastructure/Data/Configurations/TicketActivityConfiguration.cs), [TicketActivityService.cs](../Backend/SupportOps.Infrastructure/Services/TicketActivityService.cs), and activity controller endpoints. |
| Attachments | Partially complete | [TicketAttachment.cs](../Backend/SupportOps.Domain/Entities/TicketAttachment.cs), [LocalTicketAttachmentStorage.cs](../Backend/SupportOps.Infrastructure/Services/LocalTicketAttachmentStorage.cs), and communication endpoints. Signature/MIME/size/visibility checks exist. Missing OrganizationId, soft deletion, malware scanning, Azure abstraction, production storage, and deletion API. |
| Email outbox | Partially complete | [EmailOutbox.cs](../Backend/SupportOps.Domain/Entities/EmailOutbox.cs), [EmailOutboxBackgroundService.cs](../Backend/SupportOps.Infrastructure/Email/EmailOutboxBackgroundService.cs), and repositories. Retries and disabled state exist. Missing bounded exponential retry/dead-letter behavior, duplicate prevention, configuration validation, and complete tenant-aware recipient rules. |
| Customer invitations/service agreements | Missing | No invitation entity/token workflow or ServiceAgreement entity found. |
| Organization onboarding/profile support | Missing | [UserProfileService.cs](../Backend/SupportOps.Infrastructure/Services/UserProfileService.cs) provides profile behavior, but no organization-specific customer onboarding or support contacts. |
| Centralized ProblemDetails handling | Missing | [Program.cs](../Backend/SupportOps.API/Program.cs) has no exception middleware or `ProblemDetails` pipeline. Controllers return inconsistent ad hoc and `BadRequest` responses. |
| Correlation IDs | Missing | No correlation-ID middleware or response header found. |
| Configuration validation | Missing | JWT, SMTP, database, and email settings are bound but not consistently validated at startup. A hard-coded JWT key exists in [appsettings.json](../Backend/SupportOps.API/appsettings.json) and [appsettings.Development.json](../Backend/SupportOps.API/appsettings.Development.json). |
| Health checks | Needs refactoring | [HealthController.cs](../Backend/SupportOps.API/Controllers/HealthController.cs) returns a static application response and does not check database connectivity or outbox/worker state. |
| Database migrations | Partially complete | Migration history exists from InitialCreate through AddTicketNotesAndAttachments and AddSiteContentPages. No organization or tenant migrations exist. Startup migrations are performed in [DbSeeder.cs](../Backend/SupportOps.Infrastructure/Data/Dbseeder.cs). |
| Database indexing | Needs refactoring | Ticket number, notes, attachments, and email status indexes exist. Ticket lists need indexes for status, priority, category, assignee, customer, organization (once added), and sort fields. |
| Angular ticket UI | Complete for core flows | Ticket list, detail, create, notes, AI, and attachment components exist. Ticket service/models use typed API models. Pagination and role-aware advanced queue controls are incomplete. |
| Angular security | Needs refactoring | Authentication uses session storage; route guards are convenience checks. Verify [auth.ts](../Frontend/supportops-ui/src/app/core/services/auth.ts), [auth-interceptor.ts](../Frontend/supportops-ui/src/app/core/interceptors/auth-interceptor.ts), and [role.guard.ts](../Frontend/supportops-ui/src/app/core/guards/role.guard.ts). |
| Tests | Needs refactoring | [SupportOps.Tests.csproj](../Backend/SupportOps.Tests/SupportOps.Tests.csproj) has only CMS unit/controller tests. Missing tenant isolation, authorization, role escalation, internal note, attachment download, invitation, and notification duplicate tests. |

## Sprint gap summary

1. **Sprint 1 - Architecture and Foundation:** partially complete; central work remains.
2. **Sprint 2 - Authentication and Security:** partially complete; permissions, lockout enforcement, logout/revocation, and audit events remain.
3. **Sprint 3 - Organizations:** missing.
4. **Sprint 4 - Customer Onboarding:** missing.
5. **Sprint 5 - Advanced Tickets:** partially complete.
6. **Sprint 6 - Notes and Activities:** core notes/activities complete; tenant and permission refactoring remain.
7. **Sprint 7 - Attachments:** partially complete.
8. **Sprint 8 - Email:** partially complete.
9. **CMS/Azure/Ollama:** out of the master prompt’s Release 1 core for later sprints, but existing CMS and Ollama functionality must be preserved.

