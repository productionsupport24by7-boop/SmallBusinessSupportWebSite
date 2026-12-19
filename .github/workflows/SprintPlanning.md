# COPILOT IMPLEMENTATION PROMPT — SPRINT 1

## Java Spring Boot Microservices Foundation

Follow the SupportOps master architecture instructions.

### Objective

Create the foundational Java Spring Boot microservices solution inside the existing ProductionSupportRepo/SmallBusinessSupportWebSite repository.

Do not rewrite the existing Angular or .NET application.

### Tasks

1. Inspect the existing repository and document the current architecture.
2. Identify existing SQL Server tables, relationships, API endpoints, and business rules.
3. Create a new Java microservices workspace using Maven.
4. Create the following initial projects:
   - supportops-common
   - supportops-incident-service
   - supportops-sla-service
   - supportops-notification-service
   - supportops-knowledge-service

5. Establish Clean Architecture package structures:
   - domain
   - application
   - infrastructure
   - presentation

6. Implement shared technical components without introducing shared business-domain dependencies.

### Implement

- Spring Boot application configuration.
- REST API conventions.
- Centralized exception handling.
- Standard API response and error models.
- Jakarta Bean Validation.
- Spring Security JWT validation.
- OpenAPI documentation.
- Spring Boot Actuator health endpoints.
- Structured logging.
- Correlation ID propagation.
- Dockerfiles.
- Docker Compose for local development.
- Maven build configuration.
- Environment-specific configuration profiles.

### Database integration

- Inspect the existing SQL Server database.
- Document existing table ownership.
- Configure independent database connections for Java services.
- Configure Flyway migrations for Java-owned tables.
- Never modify existing .NET-owned records.

### Security

Implement OAuth2 Resource Server JWT validation.

Ensure Java services can validate tokens issued by the existing .NET authentication system.

Validate issuer, audience, expiration, and signing key.

Map existing roles:

- Admin
- Customer
- SupportAgent

Do not create a second authentication system.

### Testing

Implement:

- Unit tests.
- Spring Boot integration tests.
- Security tests.
- JWT validation tests.
- Health endpoint tests.
- Database connectivity tests using Testcontainers.

### Deliverables

1. Java project structure.
2. Architecture documentation.
3. Docker Compose.
4. SQL Server connectivity.
5. JWT integration.
6. Flyway configuration.
7. CI build pipeline.
8. README with build and run instructions.

### Acceptance criteria

- All Java projects compile successfully.
- Services can start independently.
- Existing .NET API remains functional.
- Java services validate existing JWT tokens.
- Health endpoints return correct status.
- Database migrations execute successfully.
- Automated tests pass.

Stop after Sprint 1. Do not implement incident, SLA, notification, or knowledge business functionality yet.

# COPILOT IMPLEMENTATION PROMPT — SPRINT 2

## Incident Management Microservice

Follow the master instructions and Sprint 1 architecture.

### Objective

Implement a production-ready Incident Management microservice using Java Spring Boot, Spring Data JPA, Hibernate, Spring Transactions, and Redis.

### Business requirements

The existing .NET application remains responsible for creating and managing customer tickets.

The Java Incident Service manages the incident lifecycle associated with those tickets.

### Domain model

Create the following domain concepts:

1. Incident
2. IncidentStatus
3. IncidentPriority
4. IncidentCategory
5. IncidentAssignment
6. IncidentHistory
7. IncidentComment
8. IncidentEvent

Suggested incident fields:

- id (UUID)
- incidentNumber
- sourceTicketId
- customerId
- title
- description
- priority
- status
- category
- assignedAgentId
- createdAt
- updatedAt
- resolvedAt

Do not duplicate the entire ticket entity. Store the source ticket ID and only the information required by the incident domain.

### Business functionality

Implement:

- Create incident from TicketCreated event.
- Retrieve incident by ID.
- Retrieve incident by ticket ID.
- Search incidents using filters.
- Assign incident to support agent.
- Change incident priority.
- Update incident status.
- Add incident comments.
- Maintain incident history.
- Resolve incident.
- Reopen incident.
- Record audit information.

### Spring Data JPA

Use:

- JpaRepository.
- Custom repository queries.
- Specifications or suitable dynamic filtering.
- Entity relationships where appropriate.
- Lazy loading where appropriate.
- DTO projections for read-heavy operations.
- Pagination and sorting.

Do not expose JPA entities through REST controllers.

### Spring transaction management

Use @Transactional at application service boundaries.

Implement read-only transactions using @Transactional(readOnly = true).

Demonstrate appropriate transaction propagation.

Ensure incident creation and its initial history record are committed atomically.

Use optimistic locking with @Version to prevent concurrent updates.

Explain and test rollback behavior.

Do not perform remote REST calls while holding database transactions open.

### Redis

Integrate Redis using Spring Cache.

Cache:

- Frequently requested incident summaries.
- Incident status reference data.
- Suitable read-heavy queries.

Implement:

- Cache-aside strategy.
- Explicit TTL.
- Cache invalidation after successful updates.
- Appropriate serialization.
- Cache failure handling.

Never cache confidential data without appropriate security controls.

Do not use Redis as the system of record.

### Events

Publish:

- IncidentCreated
- IncidentAssigned
- IncidentStatusChanged
- IncidentResolved

Implement the Transactional Outbox pattern.

Ensure events are published only after the corresponding database transaction commits, using an outbox relay.

### APIs

Implement versioned REST endpoints:

POST /api/v1/incidents

GET /api/v1/incidents/{id}

GET /api/v1/incidents/by-ticket/{ticketId}

GET /api/v1/incidents

PUT /api/v1/incidents/{id}/assignment

PATCH /api/v1/incidents/{id}/status

POST /api/v1/incidents/{id}/comments

POST /api/v1/incidents/{id}/resolve

### Integration

Consume TicketCreated events from the integration messaging infrastructure.

Support idempotent event processing.

Do not directly access .NET ticket tables.

### Testing

Include:

- JUnit 5.
- Mockito.
- @DataJpaTest.
- Testcontainers SQL Server.
- Redis integration tests.
- Transaction rollback tests.
- Optimistic locking tests.
- Event processing tests.
- API security tests.

### Acceptance criteria

- Incident is created exactly once logically for each source ticket.
- Duplicate events do not create duplicate incidents.
- Database transactions maintain consistency.
- Redis caching works and invalidates correctly.
- Incident history is maintained.
- Existing ticket APIs continue working.
- OpenAPI documentation is available.

Provide implementation documentation and stop after Sprint 2.

# COPILOT IMPLEMENTATION PROMPT — SPRINT 3

## SLA Management and Escalation Microservice

Follow the master instructions and previously implemented services.

### Objective

Build an independent SLA Management microservice using Spring Boot, Spring Data JPA, Redis, and asynchronous messaging.

### Domain entities

Implement:

1. SlaPolicy
2. SlaTarget
3. SlaInstance
4. SlaDeadline
5. BusinessCalendar
6. BusinessHours
7. Holiday
8. EscalationRule
9. EscalationHistory
10. SlaBreach

### Business requirements

Support SLA configuration based on:

- Customer.
- Incident priority.
- Incident category.
- Service type.
- Business hours.
- Holidays.
- Time zone.

Example SLA configuration:

Critical:

- Response: 15 minutes.
- Resolution: 4 hours.

High:

- Response: 30 minutes.
- Resolution: 8 hours.

Medium:

- Response: 4 business hours.
- Resolution: 2 business days.

Low:

- Response: 8 business hours.
- Resolution: 5 business days.

Make these configurable through Admin APIs rather than hardcoding business rules.

### Functional requirements

Implement:

- Create and update SLA policies.
- Assign SLA policy to an incident.
- Calculate response deadline.
- Calculate resolution deadline.
- Track elapsed business time.
- Pause and resume SLA when permitted by policy.
- Detect approaching SLA breaches.
- Detect actual SLA breaches.
- Trigger escalation.
- Maintain escalation history.
- Recalculate deadlines when permitted by policy.
- Retrieve SLA status by incident ID.
- Generate SLA performance reports.

### Spring Boot techniques

Implement:

- Spring Data JPA.
- Hibernate.
- @Transactional.
- Optimistic locking.
- Scheduled processing.
- Configurable scheduling.
- Spring Validation.
- Redis caching.
- Resilience4j.

Use Instant or OffsetDateTime consistently.

Handle daylight-saving transitions and customer-specific time zones correctly.

### Redis

Cache:

- Active SLA policies.
- Business calendars.
- Holiday information.
- Frequently requested SLA configurations.

Define TTL and invalidation policies.

Ensure database remains authoritative.

### Event-driven integration

Consume:

- IncidentCreated.
- IncidentPriorityChanged.
- IncidentResolved.
- IncidentReopened.
- IncidentStatusChanged.

Publish:

- SlaAssigned.
- SlaApproachingBreach.
- SlaBreached.
- SlaPaused.
- SlaResumed.
- EscalationTriggered.

Use the Transactional Outbox pattern.

Implement idempotent event consumers.

### Escalation rules

Example:

- First escalation: notify assigned agent.
- Second escalation: notify support team lead.
- Third escalation: notify administrator.

Make escalation levels configurable.

Do not hardcode employee email addresses.

### APIs

POST /api/v1/sla/policies

GET /api/v1/sla/policies

PUT /api/v1/sla/policies/{id}

GET /api/v1/sla/incidents/{incidentId}

GET /api/v1/sla/incidents/{incidentId}/history

GET /api/v1/sla/reports/breaches

GET /api/v1/sla/reports/performance

### Testing

Include:

- Business calendar calculations.
- Holiday calculations.
- Time-zone calculations.
- Daylight-saving tests.
- SLA deadline tests.
- Escalation tests.
- Transaction rollback tests.
- Duplicate event tests.
- Redis cache tests.
- Integration tests using Testcontainers.

### Acceptance criteria

- SLA deadlines are calculated correctly.
- Customer-specific calendars are supported.
- SLA breaches are detected.
- Escalation events are generated.
- Duplicate events do not create duplicate SLA instances.
- SLA history is auditable.
- All business rules are configurable.

Stop after Sprint 3 and document the implementation.

# COPILOT IMPLEMENTATION PROMPT — SPRINT 4

## Notification and Event Processing Microservice

Follow the master instructions and previous sprint implementations.

### Objective

Build a centralized, independently deployable Notification Service using Java Spring Boot and AWS messaging technologies.

### Functional requirements

Support:

1. Email notifications.
2. Incident assignment notifications.
3. Incident status notifications.
4. SLA approaching breach notifications.
5. SLA breach notifications.
6. Escalation notifications.
7. Customer ticket updates.
8. Administrative notifications.

### Domain entities

Implement:

- Notification.
- NotificationTemplate.
- NotificationRecipient.
- NotificationPreference.
- NotificationDeliveryAttempt.
- NotificationStatus.
- NotificationOutbox.
- ProcessedEvent.

### AWS messaging integration

Use:

- Amazon SQS.
- Amazon SNS.
- Amazon EventBridge where appropriate.

Use Spring Cloud AWS and AWS SDK for Java v2 with versions compatible with the selected Spring Boot version.

Support local development using LocalStack or an appropriate messaging test environment.

### Event consumers

Consume:

- IncidentCreated.
- IncidentAssigned.
- IncidentStatusChanged.
- IncidentResolved.
- SlaApproachingBreach.
- SlaBreached.
- EscalationTriggered.

### Event processing requirements

Implement:

- Idempotent event consumers.
- Event versioning.
- Correlation IDs.
- Retry policies.
- Exponential backoff.
- Dead-letter queues.
- Poison message handling.
- Duplicate event detection.
- Event processing audit logs.

Never assume message delivery is exactly once.

Design consumers to safely handle at-least-once delivery.

### Notification templates

Create configurable templates for:

- New incident.
- Incident assignment.
- Incident resolution.
- SLA warning.
- SLA breach.
- Escalation.

Templates should support placeholders and validation.

Allow Admin users to manage templates through secured APIs.

### Email delivery

Integrate with the existing email infrastructure where appropriate.

Use a provider abstraction so the implementation can support Amazon SES.

Implement:

- Delivery status tracking.
- Retry handling.
- Failed delivery handling.
- Delivery history.
- Provider response logging without exposing sensitive information.

### Spring transactions

Use @Transactional for notification persistence and delivery state transitions.

Implement the Outbox/Inbox pattern.

Never send external emails inside a database transaction.

Persist the notification first, then process delivery asynchronously.

### APIs

POST /api/v1/notifications

GET /api/v1/notifications/{id}

GET /api/v1/notifications

GET /api/v1/notifications/{id}/history

GET /api/v1/notification-templates

POST /api/v1/notification-templates

PUT /api/v1/notification-templates/{id}

### Redis

Use Redis for appropriate template caching and notification configuration lookups.

Avoid storing sensitive notification content unnecessarily.

### Security

- Restrict template administration to Admin.
- Restrict customer notification access to authorized recipients.
- Validate recipient permissions.
- Protect email addresses and personal information.
- Audit administrative changes.

### Testing

Implement:

- Event consumer tests.
- Duplicate event tests.
- Retry tests.
- DLQ tests.
- Notification template tests.
- Email provider mock tests.
- Transaction tests.
- Integration tests.
- Security tests.

### Acceptance criteria

- Events trigger the correct notifications.
- Duplicate events do not generate duplicate notifications.
- Failed deliveries are retried.
- Poison messages are handled safely.
- DLQ processing is documented.
- Delivery history is available.
- Notification templates are configurable.
- The service can operate independently.

Stop after Sprint 4.

# COPILOT IMPLEMENTATION PROMPT — SPRINT 5

## Knowledge Management Microservice and AWS Production Readiness

Follow all master instructions and previous sprint implementations.

### Objective

Implement a Knowledge Management microservice and prepare the complete SupportOps Java microservices ecosystem for AWS deployment.

### Part A — Knowledge Management Service

Create the following domain entities:

- KnowledgeArticle.
- KnowledgeCategory.
- KnowledgeTag.
- ArticleVersion.
- ArticleAttachment.
- ArticleFeedback.
- ArticleAccessHistory.

### Functional requirements

Implement:

- Create knowledge articles.
- Edit knowledge articles.
- Publish and unpublish articles.
- Maintain article versions.
- Categorize articles.
- Add tags.
- Search articles.
- Retrieve articles by category.
- Record customer feedback.
- Track article usage.
- Maintain article audit history.

### Authorization

Admin:

- Create, edit, approve, publish, and delete articles.

SupportAgent:

- Create drafts.
- Suggest article updates.
- View published articles.

Customer:

- Search and view published articles.
- Submit feedback.

### Search

Implement database-backed search initially.

Use suitable database indexes and query optimization.

Design a search abstraction that can later support Amazon OpenSearch Service.

Use Redis for frequently accessed article summaries and search results.

### Attachments

Use Amazon S3-compatible object storage.

Implement:

- Secure uploads.
- File type validation.
- File size restrictions.
- Metadata persistence.
- Access authorization.
- Presigned URL support where appropriate.
- Malware scanning integration point.

Never expose private S3 bucket contents publicly.

### Part B — AWS architecture

Prepare all Java services for:

- Amazon ECS Fargate.
- Amazon ECR.
- Application Load Balancer.
- Amazon RDS.
- Amazon ElastiCache for Redis.
- Amazon SQS.
- Amazon SNS.
- Amazon EventBridge.
- Amazon S3.
- AWS Secrets Manager.
- AWS IAM.
- Amazon CloudWatch.

### Infrastructure as Code

Create Terraform modules for:

1. VPC.
2. Public and private subnets.
3. Security groups.
4. ECS cluster.
5. ECS Fargate services.
6. ECR repositories.
7. RDS configuration.
8. Redis configuration.
9. SQS queues and DLQs.
10. SNS topics.
11. S3 buckets.
12. IAM roles.
13. Secrets Manager.
14. CloudWatch log groups.
15. Application Load Balancer.

Use secure defaults and least-privilege permissions.

Do not commit actual credentials or secrets.

### Part C — Observability

Implement:

- Spring Boot Actuator.
- Micrometer.
- OpenTelemetry.
- Distributed tracing.
- Structured JSON logging.
- Correlation IDs.
- Request metrics.
- Database connection pool metrics.
- Redis metrics.
- Message processing metrics.
- Error and latency monitoring.

Ensure trace context propagates across REST calls and asynchronous messaging.

### Part D — Resilience

Use Resilience4j for:

- Circuit breakers.
- Retry policies.
- Time limiters.
- Bulkheads.
- Rate limiting where appropriate.

Implement graceful degradation when Redis is unavailable.

Handle unavailable messaging infrastructure safely.

Avoid unlimited retries.

### Part E — Security review

Perform a complete security review:

- JWT validation.
- OAuth2 resource server configuration.
- Role-based authorization.
- Method-level authorization.
- OWASP API Security risks.
- SQL injection prevention.
- Input validation.
- Sensitive data protection.
- Secure file uploads.
- Secrets management.
- Dependency vulnerability scanning.
- Container image scanning.
- Audit logging.

### Part F — CI/CD

Create a CI/CD pipeline that:

1. Checks out source code.
2. Runs Maven validation.
3. Executes unit tests.
4. Executes integration tests.
5. Performs static analysis.
6. Performs dependency vulnerability scanning.
7. Builds Docker images.
8. Pushes images to Amazon ECR.
9. Deploys to ECS Fargate.
10. Performs post-deployment health checks.

Support development, staging, and production environments.

### Part G — Performance testing

Implement performance test scenarios for:

- Concurrent incident creation.
- Incident searches.
- SLA processing.
- Redis cache hit/miss.
- Message throughput.
- Notification processing.

Use k6 or an equivalent load-testing framework.

Establish measurable performance baselines instead of inventing guaranteed throughput targets.

### Final acceptance criteria

- All services build independently.
- All services run in Docker.
- AWS infrastructure is defined using Terraform.
- Database migrations are repeatable.
- Event processing is idempotent.
- Distributed tracing works across services.
- Redis failures do not cause uncontrolled application failures.
- Security checks are included in CI/CD.
- Existing .NET and Angular functionality remains operational.
- Deployment and rollback procedures are documented.

Produce final architecture documentation, deployment documentation, API documentation, and operational runbooks.

Do not declare production readiness until all acceptance criteria have been tested.
