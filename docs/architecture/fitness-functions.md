
# BookShop — Fitness Functions (Lab 4)

## 1. Scope and implementation status

This document defines architecture and operational fitness functions for the target architecture described in `docs/architecture/context-map.md`.

**Target architecture:** Orders and Payments are separate microservices and cooperating bounded contexts (Partnership). The external Payment Gateway is accessed only through the Payments Anti-Corruption Layer (ACL).

**Current repository status:** the current solution does not yet contain a separate `BookShop.Payments.*` service. The `Payment` aggregate is currently implemented in `src/Services/Orders/BookShop.Orders.Domain/Aggregates/Payment.cs`, and payment HTTP endpoints are exposed by `src/Services/Orders/BookShop.Orders.Presentation/Controllers/PaymentsController.cs`. The Payments contract in this Lab 4 is a target-state contract, not evidence that a separate Payments service is already deployed.

## 2. Architecture fitness functions

| ID | Concern | Rule | Verification |
|---|---|---|---|
| FF-01 | Domain dependencies | `BookShop.Orders.Domain` and future `BookShop.Payments.Domain` MUST NOT reference Application, Infrastructure, Presentation, ORM/Entity Framework, ASP.NET/Web frameworks, HTTP clients, message brokers, or infrastructure SDKs. | CI checks project references and package references in each `*.Domain.csproj`. |
| FF-02 | Encapsulation and invariants | Aggregates, entities and Value Objects MUST NOT expose public setters for domain state. Value Objects MUST be immutable. `Order` owns `OrderLine`; `Payment` owns payment state and its retry window. State changes must use domain methods. | CI scans domain source code for public setters. Unit tests verify aggregate invariants. |
| FF-03 | Application dependencies | `BookShop.Orders.Application` and future `BookShop.Payments.Application` MUST NOT reference Infrastructure or Presentation. CQRS command/query handlers, if introduced, MUST be `internal sealed` or otherwise non-public. | CI checks project references and handler visibility. The current Orders Application project does not yet contain CQRS handlers. |
| FF-04 | Anti-Corruption Layer | External Payment Gateway DTOs and adapter/translator implementations MUST be placed in `*.Infrastructure.Acl` and be `internal`. Application and Domain port signatures MUST NOT expose provider DTOs, provider status strings or provider SDK types. | CI checks namespaces, visibility and public Application/Domain signatures. Target names: `IPaymentGatewayPort`, `PaymentGatewayTranslator`, `PaymentGatewayAdapter`. |
| FF-05 | Microservice isolation | Code under `src/Services/Orders/**` MUST NOT reference code under `src/Services/Payments/**`, and vice versa. Services MUST NOT share database tables, use cross-service foreign keys or execute cross-service SQL JOINs. | CI checks project references and imports. Database checks reject cross-service foreign keys and shared table ownership. |
| FF-06 | HTTP contract | Every HTTP response from Orders and Payments MUST conform to its OpenAPI 3.1 response schema. Contract tests MUST achieve 100% schema conformance for all exercised endpoint/status combinations. | CI validates `docs/contracts/openapi-orders.yaml` and `docs/contracts/openapi-payments.yaml` and runs provider/consumer contract tests. |
| FF-07 | Performance and reliability | p95 latency MUST be below 400 ms under the agreed baseline load. HTTP 5xx responses MUST remain below 1% over a rolling 15-minute window. Repeating a POST with the same `Idempotency-Key` and identical request MUST NOT create a second business operation. | Performance tests measure p95. Monitoring measures 5xx rate. Integration tests submit the same idempotency key twice and verify only one operation is created. |

## 3. Domain invariants (FF-02)

### Orders

- `BookShop.Orders.Domain.Aggregates.Order`: an order can be confirmed only when its status is `Pending` and payment has been received. Violation is represented by `OrderCannotBeConfirmedException`.
- `BookShop.Orders.Domain.Aggregates.Order`: an already cancelled order cannot be cancelled again. Violation is represented by `OrderCannotBeCancelledException`.
- `BookShop.Orders.Domain.Entities.OrderLine`: `ProductId` must not be empty, `Quantity` must be greater than zero, and `UnitPrice` must be greater than zero.
- `Order` controls its `OrderLines` collection. Callers must not mutate aggregate state through public setters.

### Payments — target bounded context

- `Payment` is the aggregate root in the target Payments bounded context. In the current repository, its class is still `BookShop.Orders.Domain.Aggregates.Payment`.
- Payment amount must be greater than zero and `OrderId` must not be empty.
- Payment can be confirmed only with a non-empty provider reference and before the retry deadline.
- Payment state transitions must use `InitiatePayment`, `RejectPayment`, `ConfirmPayment` and `ExpirePayment`.
- `PaymentRetryWindow` must have a deadline later than its start; restart duration must be positive.

## 4. Architecture guard flow

```mermaid
flowchart TB
    subgraph ORD["Orders microservice"]
        OD["Orders.Domain"]
        OA["Orders.Application"]
        OI["Orders.Infrastructure"]
        OACL["Orders.Infrastructure.Acl"]
        OP["Orders.Presentation / HTTP API"]
        OD -->|"FF-01, FF-02"| OA
        OA -->|"FF-03"| OI
        OI --> OACL
        OP --> OA
    end

    subgraph PAY["Payments microservice — target state"]
        PD["Payments.Domain"]
        PA["Payments.Application"]
        PI["Payments.Infrastructure"]
        PACL["Payments.Infrastructure.Acl"]
        PP["Payments.Presentation / HTTP API"]
        PD -->|"FF-01, FF-02"| PA
        PA -->|"FF-03"| PI
        PI --> PACL
        PP --> PA
    end

    OA <-->|"Versioned HTTP / events — FF-05, FF-06, FF-07"| PP
    G["External Payment Gateway"] <-->|"Provider protocol"| PACL
    PACL -->|"FF-04: translation boundary"| PD
```

## 5. CI acceptance checklist

- [ ] FF-01: Domain dependency checks pass for Orders and Payments.
- [ ] FF-02: no public setters on domain state; aggregate invariant tests pass.
- [ ] FF-03: Application references only allowed inner-layer projects; handlers are non-public if present.
- [ ] FF-04: provider DTOs and adapters are internal and isolated in `*.Infrastructure.Acl`.
- [ ] FF-05: no code dependencies between microservices; no shared tables, cross-service foreign keys or cross-service JOINs.
- [ ] FF-06: OpenAPI documents validate and contract tests demonstrate 100% response-schema conformance for exercised responses.
- [ ] FF-07: p95 latency < 400 ms, 5xx rate < 1% over 15 minutes, duplicate POST with the same idempotency key creates only one operation.
- [ ] Mermaid architecture guard diagram is present and renders.
- [ ] At least one service contract contains three or more operations, and all POST operations require `Idempotency-Key`.
