
# AGENTS.md — BookShop Engineering Rules

## 1. Architecture Documentation

Before changing C# code, inspect:

- docs/architecture/aggregates-and-invariants.md
- docs/architecture/context-map.md
- docs/architecture/stateDiagram-order-lifecycle.md

These files define domain terminology, Value Objects, identifiers, invariants, lifecycle transitions, bounded contexts and ACL contracts.

Do not invent domain classes, Value Objects, identifiers or exceptions when they are already defined in these files.

## 2. Build and Test

After changes, run:

- dotnet build BookShop.slnx
- dotnet test BookShop.slnx

All tests must pass before a task is considered complete.

## 3. Workflow

Follow Plan → Red → Green:

1. Plan: inspect architecture and define contracts.
2. Red: write tests before implementation and verify that they fail for the expected reason.
3. Green: implement the minimum code required to pass the tests.
4. Verify: run tests and inspect git diff.

Do not generate an entire feature in one step.

## 4. Clean Architecture

Domain:
- Contains business entities, aggregates, Value Objects and domain exceptions.
- Must not depend on Application, Infrastructure or Presentation.
- Must not reference Entity Framework Core or other ORM libraries.
- Entities, aggregates and Value Objects must not expose public setters.

Application:
- Contains use cases, CQRS commands, queries, handlers, repository interfaces and outbound ports.
- Must not depend on Infrastructure or Presentation.
- Must not expose external provider DTOs.

Infrastructure:
- Contains database context, ORM configurations, repository implementations and external integrations.
- ACL implementations and external DTOs must remain internal.
- Database-specific configuration must not be placed in Domain.

Presentation:
- Contains HTTP controllers and API request/response contracts.
- Controllers delegate operations to Application handlers.

## 5. CQRS

- Commands modify state through aggregate methods.
- Write operations load tracked aggregates.
- Queries do not modify state.
- Read operations use AsNoTracking where Entity Framework Core is used.
- Queries return DTOs, not domain entities.
- Do not bypass aggregate invariants with direct property assignments.

## 6. Anti-Corruption Layer

- Port interfaces belong in Application/Ports.
- External provider DTOs belong in Infrastructure/Acl.
- Translators, adapters and ACL facades must be internal.
- External provider types must never leak into Domain or Application.
- Translators must be independently unit tested.

## 7. Tests

- Use xUnit.
- Follow Arrange, Act, Assert.
- Test real domain behavior, not only configured mocks.
- Verify exact exception types and relevant domain state.
- Architecture rules must be automated tests.
