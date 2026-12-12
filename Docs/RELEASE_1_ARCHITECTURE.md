# SupportOps Release 1 Architecture

## Current dependency direction

The solution follows the intended Clean Architecture direction:

- `SupportOps.API` -> `SupportOps.Application`, `SupportOps.Infrastructure`, `SupportOps.Shared`
- `SupportOps.Infrastructure` -> `SupportOps.Application`, `SupportOps.Domain`
- `SupportOps.Application` -> `SupportOps.Domain`
- `SupportOps.Domain` -> no project dependencies

Key references:

- [Program.cs](../Backend/SupportOps.API/Program.cs)
- [SupportOps.API.csproj](../Backend/SupportOps.API/SupportOps.API.csproj)
- [SupportOps.Application.csproj](../Backend/SupportOps.Application/SupportOps.Application.csproj)
- [SupportOps.Infrastructure.csproj](../Backend/SupportOps.Infrastructure/SupportOps.Infrastructure.csproj)
- [SupportOps.Domain.csproj](../Backend/SupportOps.Domain/SupportOps.Domain.csproj)

## Existing components

### API

Controllers expose authentication, tickets, users, contact, health, AI, and CMS
operations. [Program.cs](../Backend/SupportOps.API/Program.cs) registers controllers,
Swagger, CORS, Identity, JWT, repositories, communication services, email worker,
Ollama integration, and the local attachment storage.

### Application

DTOs and interfaces live under `SupportOps.Application`. Ticket orchestration lives in
[TicketService.cs](../Backend/SupportOps.Application/Services/TicketService.cs).
Infrastructure interfaces preserve storage, repository, email, and notification
abstractions.

### Infrastructure

EF Core, Identity, repositories, ticket communication, local file storage, Ollama,
email outbox, and email delivery are implemented in `SupportOps.Infrastructure`.
The DbContext is [SupportOpsDbContext.cs](../Backend/SupportOps.Infrastructure/Data/SupportOpsDbContext.cs).

### Domain

The domain contains Ticket, TicketActivity, TicketNote, TicketAttachment, Email,
CMS, Contact, and legacy User entities. EF Identity currently uses
[ApplicationUser.cs](../Backend/SupportOps.Infrastructure/Identity/ApplicationUser.cs)
as the user entity rather than the Domain `User` entity.

## Required Release 1 architecture additions

### Tenant context

Add an application abstraction for resolved organization context containing:

- Authenticated user ID
- Active organization ID
- Verified organization role/membership
- Granted permissions

The API should resolve tenant context from authenticated Identity/membership only.
No frontend-supplied OrganizationId should be trusted.

### Organization entities

Introduce:

- `Organization`
- `OrganizationUser`
- `OrganizationSetting`
- `CustomerInvitation`
- `ServiceAgreement`

All tenant-owned entities should contain `OrganizationId` or reach it through a
non-ambiguous parent relationship.

### Permission authorization

Add permission claims/policies and resource-based authorization handlers for tickets,
notes, attachments, users, organizations, and platform operations.

### Data isolation

Use application-level tenant filters and explicit repository query predicates.
Defense in depth may also use EF query filters for ordinary tenant-owned entities,
but the active organization must be verified before any query filter is applied.

### Storage

Keep `ITicketAttachmentStorage` as the application abstraction. Add separate local
and Azure implementations. Store metadata in SQL Server and bytes outside SQL Server.

### Notifications

Keep notification enqueueing behind an application service. Transactionally coordinate
ticket changes, activities, and outbox rows where practical. The worker remains a
hosted infrastructure service.

### Error handling

Add centralized exception handling with `ProblemDetails`, request correlation IDs,
structured logging, startup configuration validation, and database-aware health checks.

## Migration strategy

Do not add required OrganizationId columns directly to existing data. For Sprint 3:

1. Create organization and membership tables.
2. Create nullable OrganizationId columns on existing tenant-owned records.
3. Create an explicit backfill plan that identifies the organization for each existing
   ticket and user using verified source data.
4. Block completion if existing records cannot be assigned safely.
5. Add required constraints and indexes after backfill verification.
6. Preserve migrations and add a rollback/validation plan.

## Angular architecture

Keep standalone components and typed services. Authentication state, role guards,
and HTTP handling remain centralized. Backend authorization remains authoritative.
Advanced organization, onboarding, ticket queue, and permission-aware UI surfaces
should consume typed API models from shared service files.

