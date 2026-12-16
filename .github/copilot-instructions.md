# JobHub Repository Guidance

## Repository state

This repository contains the JobHub design documentation and a .NET 10 Clean Architecture solution. The source of truth is:

- `JobHub/docs/spec/Dac ta JobHub.html`: software requirements, actors/RBAC, business rules, state workflows, acceptance criteria, entities, and key endpoints.
- `JobHub/docs/spec/tech-spec-jobhub-dotnet10.html`: technical architecture, target project layout, persistence, API conventions, security, testing, and operations.
- `README.md`: project name and course metadata only.

`JobHub.sln` contains four .NET 10 projects under `src/`: `JobHub.Domain`, `JobHub.Application`, `JobHub.Infrastructure`, and `JobHub.WebApi`. Domain entities, value objects, state enums, business rules, and domain events are implemented. Application contains CQRS requests/handlers, validators, pipeline behaviors, and service abstractions. Infrastructure contains EF Core/Npgsql mappings and migrations, ASP.NET Identity/JWT, refresh-token rotation, unit of work, audit/concurrency handling, and an encrypted transactional email outbox. Web API contains the traditional controllers, RFC 9457 error handling, security headers, rate limits, auth policies, and development-only OpenAPI; test projects are still pending.

## Intended build and test commands

The technical specification targets **.NET 10/C# 14**, **ASP.NET Core MVC Controllers**, **PostgreSQL 17**, **EF Core 10**, **MediatR**, **FluentValidation**, and **xUnit/Testcontainers**.

Build the solution with:

```powershell
dotnet restore
dotnet build JobHub.sln --warnaserror
```

No test project exists yet. EF Core migrations are under `src/JobHub.Infrastructure/Persistence/Migrations`. Set `JOBHUB_CONNECTION_STRING` for design-time commands; runtime configuration also requires `ConnectionStrings:DefaultConnection`, `Jwt`, `Smtp`, and `Frontend` settings. Run migrations or create a bundle with:

```powershell
dotnet test JobHub.sln
dotnet ef database update --project src/JobHub.Infrastructure --startup-project src/JobHub.WebApi
dotnet ef migrations bundle --project src/JobHub.Infrastructure --startup-project src/JobHub.WebApi
```

For local Docker development, create an ignored `.env` from `.env.example` and replace its development secrets, then run `docker compose up -d --build`. PostgreSQL is exposed only on localhost, and Development automatically applies migrations before seeding Identity roles. The API listens on `http://localhost:5259`; its OpenAPI document is `http://localhost:5259/openapi/v1.json`. Mailpit's inbox UI is `http://localhost:8025`.

Run one test project or test class:

```powershell
dotnet test <path-to-test-project>.csproj
dotnet test JobHub.sln --filter "FullyQualifiedName~<TestClassName>"
dotnet test JobHub.sln --filter "FullyQualifiedName=<fully.qualified.TestClass.TestMethod>"
```

The spec requires unit tests for domain rules and integration tests for database/concurrency behavior using Testcontainers.

## Target architecture

Implement a four-project Clean Architecture solution:

- `src/JobHub.Domain`: rich entities, value objects, domain events, and business rules. It must not depend on application, infrastructure, or web packages.
- `src/JobHub.Application`: CQRS vertical slices and interfaces. Features use MediatR `IRequest`/commands/queries, FluentValidation, and pipeline behaviors.
- `src/JobHub.Infrastructure`: EF Core/PostgreSQL, ASP.NET Identity, JWT, mail/ICS integration, storage, and background workers.
- `src/JobHub.WebApi`: traditional MVC `ControllerBase` endpoints, middleware, and composition root.

Dependency direction is:

```text
WebApi -> Application -> Domain
WebApi -> Infrastructure
Infrastructure -> Application
Infrastructure -> Domain
```

Controllers send MediatR requests and must not contain business logic. Validation and EF transactions are expected to run through pipeline behaviors before handlers execute. Read queries should use `AsNoTracking()` and map to DTOs; state-changing operations should use commands.

## Project conventions

- Use **strict vertical feature organization**. Put command/query, validator, handler, and DTO under its own feature folder, for example `Features/Jobs/ReviewJob/`.
- Use **one endpoint per controller file** and one action per controller. Do not introduce Minimal APIs or aggregate unrelated actions into a general-purpose controller.
- Keep EF entity configurations in separate files under `Infrastructure/Persistence/Configurations/`, with one configuration per persisted table/entity.
- Use UUIDv7 primary keys with `Guid.CreateVersion7()` for new domain identifiers. PostgreSQL naming must use snake_case. Business tables use `uuid` foreign keys to ASP.NET Identity users.
- Use immutable `record` types for commands, queries, validators' request types, and DTOs where appropriate. Prefer `TimeProvider` for time-sensitive logic.
- Use RFC 9457 `ProblemDetails` for API errors and traditional MVC `ControllerBase` for all endpoints.
- Preserve the existing language: user-facing and specification concepts use `Student`, `Employer`, `Admin`, and the BR-01 through BR-06 rule names.

## Mandatory business invariants

Keep these rules at both the domain/application and database layers:

- **BR-01 job moderation:** only `APPROVED` jobs within `[publish_date, expire_date]` are public. `DRAFT`, `PENDING`, `REJECTED`, and `CLOSED` jobs are not public. Rejecting a job requires at least 15 characters of `reject_reason`; changing key approved-job fields returns it to `PENDING`.
- **BR-02 application workflow:** use the strict sequence `APPLIED -> SCREENING -> INTERVIEW_INVITED -> INTERVIEW_CONFIRMED -> OFFERED/HIRED`. Reject is terminal and may only follow active states. Non-adjacent transitions return HTTP 422.
- **BR-03 interview links:** calculate `expires_at = MIN(created_at + 48h, interview_start_time - 4h)`. Scheduling requires at least 6 hours lead time. Store only a SHA-256 hash of the 64-character confirmation token. Links are one-time use and become `USED` or `EXPIRED`.
- **BR-04:** prevent duplicate active applications for `(job_id, student_id)` and reject reapplication after rejection.
- **BR-05:** allow at most one reschedule request per interview schedule.
- **BR-06:** close jobs at `expire_date` or when hired applicants reach `headcount`; already-processing applications are not cancelled.

Use append-only `application_status_logs` for every valid application transition. Enforce database constraints and optimistic concurrency as well as application checks:

- unique application index on `(job_id, student_id)`;
- unique interview confirmation-token hash index;
- PostgreSQL `xmin` row versioning for critical state changes;
- check constraints for rejection reasons, headcount/hired counts, and reschedule limits.

## Security and data conventions

- Roles: `Student`, `Employer`, and `Admin`; enforce policy/ownership at the API and query/handler layers.
- Never use a wildcard CORS origin. Do not commit database secrets or JWT keys.
- Keep passwords through ASP.NET Identity (PBKDF2-SHA512), refresh-token rotation, account lockout, and JWT/access-token rules defined in the technical spec.
- Store timestamps as PostgreSQL `timestamptz` in UTC and display them in `Asia/Ho_Chi_Minh` where relevant.
- Redact email, phone, and interview confirmation tokens from logs. Use Serilog JSON output and trace IDs.
- Public interview links must be rate-limited, and token values must not be stored in plaintext.

## Testing priorities

Tests should cover BR-01 through BR-06 and the OWASP scenarios documented in the specifications, especially:

- rejected jobs and key-field re-approval;
- no public visibility for non-approved jobs;
- invalid application-state transitions;
- interview expiration formula using a fake `TimeProvider`;
- one-time/reused/expired interview token behavior;
- duplicate application submissions;
- concurrent interview confirmation versus expiration;
- cross-employer ownership checks and role restrictions.
