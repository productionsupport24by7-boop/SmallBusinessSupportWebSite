# MASTER INSTRUCTIONS — SUPPORTOPS JAVA MICROSERVICES

Act as a Principal Java Architect, AWS Cloud Architect, and Senior Spring Boot Engineer.

## Existing application

Repository: ProductionSupportRepo/SmallBusinessSupportWebSite

Existing technology:

- Angular 21 frontend.
- ASP.NET Core Web API (.NET 10).
- Existing SQL Server Production Support database.
- Existing authentication and JWT implementation.
- Existing roles: Admin, Customer, SupportAgent.
- Existing ticket management, ticket activities, attachments, and notification functionality.

## Objective

Extend the existing SupportOps platform by introducing Java Spring Boot microservices without rewriting the existing Angular or .NET application.

## Architecture principles

1. Follow Clean Architecture / Hexagonal Architecture.
2. Apply Domain-Driven Design.
3. Apply SOLID principles and dependency inversion.
4. Use constructor-based dependency injection.
5. Keep controllers thin.
6. Keep business logic in application/domain layers.
7. Keep JPA entities out of API responses.
8. Use DTOs and MapStruct.
9. Use repository interfaces and infrastructure implementations.
10. Keep each microservice independently deployable.
11. Implement database ownership per microservice.
12. Avoid distributed database transactions.
13. Use asynchronous messaging wherever appropriate.
14. Apply the Transactional Outbox and Inbox patterns.
15. Implement idempotent event processing.

## Technology standards

- Java 21 LTS.
- Spring Boot 4.x.
- Spring Web MVC.
- Spring Data JPA.
- Hibernate.
- Spring Transaction Management.
- Spring Security.
- OAuth2 Resource Server and JWT.
- Spring Validation.
- Spring Cache.
- Redis.
- Flyway.
- Spring Boot Actuator.
- Micrometer and OpenTelemetry.
- Resilience4j.
- Springdoc OpenAPI.
- JUnit 5.
- Mockito.
- Testcontainers.
- Docker.
- AWS SDK for Java v2.
- Spring Cloud AWS compatible with the selected Spring Boot version.

Use Maven with dependency management through compatible BOMs. Do not independently override managed dependency versions without justification.

## Existing database rules

The existing .NET application owns its current users, customers, tickets, and ticket activities.

Java services must not directly insert, update, or delete records in tables owned by .NET.

Integrate with existing data using:

- Authenticated REST APIs.
- Versioned domain events.
- Read-only integration where explicitly approved.

Give each Java microservice ownership of its own tables/schema and database credentials.

Reuse the existing SQL Server infrastructure initially if practical. Keep the design portable to AWS RDS.

## Coding standards

- Use meaningful package names.
- Use Java records for suitable immutable DTOs.
- Use BigDecimal for monetary values.
- Use OffsetDateTime or Instant for timestamps.
- Use UUID for distributed identifiers where appropriate.
- Implement centralized exception handling.
- Use standardized error responses.
- Implement pagination and sorting.
- Add request correlation IDs.
- Add structured logging.
- Never log passwords, JWTs, sensitive PII, or confidential customer information.
- Externalize configuration.
- Never hardcode credentials or secrets.

## AWS compatibility

Design for:

- Amazon ECS Fargate.
- Amazon ECR.
- Application Load Balancer.
- Amazon RDS.
- Amazon ElastiCache for Redis.
- Amazon SQS and SNS.
- Amazon EventBridge.
- Amazon S3.
- AWS Secrets Manager.
- AWS CloudWatch.
- AWS X-Ray or OpenTelemetry-compatible tracing.
- AWS IAM.
- Terraform.
- GitHub Actions or AWS CodePipeline.

The application must also run locally using Docker Compose and appropriate local development dependencies.

## Development workflow

Before implementing anything:

1. Inspect the entire existing repository.
2. Identify existing entities, database tables, relationships, APIs, authentication, and business rules.
3. Identify which capabilities are already implemented.
4. Prepare an architecture proposal.
5. Identify integration dependencies.
6. Avoid duplicating existing functionality.
7. Do not modify existing working .NET functionality unless explicitly required.

For every implementation:

- Create production-quality code.
- Include unit and integration tests.
- Include database migrations.
- Include API documentation.
- Include sample requests and responses.
- Include configuration examples.
- Include Docker configuration.
- Include security considerations.
- Include README documentation.

Implement only the sprint explicitly requested.

Do not generate the entire platform in one operation.

After each sprint:

1. Summarize implemented functionality.
2. List created and modified files.
3. Explain architectural decisions.
4. Report test results.
5. Identify outstanding issues.
6. Provide commands to build and run.
7. Confirm that existing .NET functionality remains unaffected.

Do not claim a feature is implemented unless working code and appropriate tests exist.
