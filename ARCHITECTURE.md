# Clean Architecture for this API

Read this file before changing application code. Keep the project API-only and preserve existing HTTP routes, response shapes, localization, authorization, soft deletion, and catalog relationships unless the task explicitly changes them.

## Dependency direction

```text
Ecommerce.API ────────> Ecommerce.Application ────────> Ecommerce.Domain
       │                         ▲
       └── composition root ─────┼──> Ecommerce.Infrastructure ──> Ecommerce.Domain
                                 └─────────────────────────────────┘
```

- **Domain** contains entities, value objects, and business invariants. It must not reference API, Application, EF Core, SQL Server, or ASP.NET Identity.
- **Application** contains use cases, input/output models, result types, and interfaces for persistence, identity, and other external capabilities. Business decisions belong here. It references Domain only.
- **Infrastructure** implements Application interfaces with EF Core, SQL Server, Identity, file logging, and other external systems. It may reference Application and Domain, never API.
- **API** handles routing, authentication middleware, authorization policies, validation, localization, Swagger, and mapping Application results to HTTP. Controllers must not use `DbContext`, `UserManager`, `RoleManager`, SQL exceptions, or EF transactions directly. `Program.cs` is the composition root.

## Implementing a change

1. Check the Notion business requirements and existing feature before adding business behavior. Keep explicit user decisions.
2. Put entity/invariant changes in Domain; put orchestration and rules in an Application use case.
3. Add or extend an Application port when the use case needs persistence, identity, time, or another external service. Implement it in Infrastructure and register it through `AddInfrastructure`.
4. Keep API request validation and localization in API. Translate an Application result to the existing HTTP status and response contract in a thin controller.
5. Keep EF configurations and migrations in Infrastructure. Never let EF or SQL exception types cross into Application.
6. Verify dependency direction, build, migration compatibility, Swagger, and relevant API smoke tests. Do not add a parallel endpoint or duplicate use case.

## Current boundaries

- Catalog CRUD use cases live in Application and use catalog persistence ports implemented in Infrastructure.
- Identity and role use cases live in Application and use an Identity port implemented with ASP.NET Identity in Infrastructure. Bearer token issuance is HTTP authentication behavior in API.
- The Admin authorization handler is in API; it asks an Application port whether the current account is eligible.
- File logging is implemented in Infrastructure; HTTP failure middleware stays in API.
- User and Role IDs are GUIDs. Company, Brand, Category, and Product IDs are integers.
