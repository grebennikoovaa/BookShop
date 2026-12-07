
# BookShop — Resilience Policies

## 1. Scope

This document defines the resilience policy for the synchronous payment gateway integration.

- Calling service: `BookShop.Orders`
- Target: External Payment Gateway
- Outgoing Port: `IPaymentGatewayPort`
- ACL Facade: `PaymentGatewayFacade`
- ACL Adapter: `PaymentGatewayAdapter`
- Translator: `PaymentGatewayTranslator`
- HTTP method: `POST`
- HTTP endpoint: `payments/authorize`
- Base URL configuration: `PaymentGateway:BaseUrl`
- Idempotency: one Idempotency-Key is generated before the Retry loop and reused for every attempt.

The integration is implemented inside the Orders service through the Anti-Corruption Layer in `BookShop.Orders.Infrastructure/Acl`.

## 2. Resilience parameters

| Layer | Parameter | Value |
|---|---|---|
| 1 | Fallback | Controlled Fail Fast: HTTP 503 + Retry-After: 15 |
| 2 | TotalRequestTimeout | 16.0 s |
| 3 | MaxRetryAttempts | 3 retries |
| 3 | Backoff | Exponential |
| 3 | BaseDelay | 1.0 s |
| 3 | Jitter | Enabled |
| 3 | ShouldHandle | 502, 503, 504, 408, 429, Timeout, Network errors |
| 3 | Excluded errors | 400, 401, 403, 404, 422 |
| 4 | Circuit Breaker SamplingDuration | 30 s |
| 4 | Circuit Breaker MinimumThroughput | 10 |
| 4 | Circuit Breaker FailureRatio | 50% |
| 4 | Circuit Breaker BreakDuration | 15 s |
| 4 | Bulkhead PermitLimit | 50 |
| 4 | Bulkhead QueueLimit | 25 |
| 5 | AttemptTimeout | 2.0 s |

### 2.1 Timeout budget

There are 3 retries, which means 4 total attempts.

- 4 attempts × 2.0 s = 8.0 s
- Exponential backoff: 1.0 s + 2.0 s + 4.0 s = 7.0 s
- Total required budget = 15.0 s

The configured TotalRequestTimeout is 16.0 s.

Therefore:

`16.0 s > (3 + 1) × 2.0 s + 7.0 s = 15.0 s`

The timeout budget is valid.

## 3. Retry policy and error classification

The Retry policy handles transient infrastructure failures:

- HTTP 502
- HTTP 503
- HTTP 504
- HTTP 408
- HTTP 429
- Attempt timeout
- Network errors

The following errors are excluded from automatic Retry:

| HTTP status | BookShop errorCode | Retry |
|---|---|---|
| 400 | validation.contract_violation | No |
| 404 | resource.not_found | No |
| 422 | orders.invalid_order_quantity | No |
| 422 | payments.retry_window_expired | No |
| 422 | payments.invalid_payment_amount | No |
| 422 | idempotency.payload_mismatch | No |
| 409 | orders.order_cannot_be_confirmed | No |
| 409 | orders.order_cannot_be_cancelled | No |

The `payments.gateway_unavailable` error represents a temporary payment gateway failure and is returned through the controlled HTTP 503 fallback.

A retry must reuse the same Idempotency-Key. A new key must not be generated inside the Retry loop.

## 4. Diagram 1 — Five-layer resilience pipeline

```mermaid
flowchart LR
    Client["BookShop.Orders<br/>Payment Command Handler"]
    Key["Generate one Idempotency-Key<br/>before Retry loop"]
    Port["IPaymentGatewayPort<br/>AuthorizeAsync"]
    Facade["PaymentGatewayFacade<br/>ACL"]
    Fallback["1. Fallback<br/>Controlled Fail Fast<br/>HTTP 503 + Retry-After: 15"]
    Total["2. TotalRequestTimeout<br/>16.0 seconds"]
    Retry["3. Retry + Exponential Backoff + Jitter<br/>3 retries<br/>BaseDelay: 1.0 s<br/>Delays: 1 + 2 + 4 s"]
    CB["4. Circuit Breaker + Bulkhead<br/>CB: 50% / 30 s / Min 10 / Break 15 s<br/>Bulkhead: 50 parallel / 25 queued"]
    Attempt["5. AttemptTimeout<br/>2.0 seconds per attempt"]
    Adapter["PaymentGatewayAdapter<br/>HttpClient"]
    Gateway["External Payment Gateway<br/>POST payments/authorize<br/>Base URL: PaymentGateway:BaseUrl"]

    Client --> Key
    Key --> Port
    Port --> Facade
    Facade --> Fallback
    Fallback --> Total
    Total --> Retry
    Retry --> CB
    CB --> Attempt
    Attempt --> Adapter
    Adapter --> Gateway

    Retry -.->|"Retry only: 502, 503, 504, 408, 429, Timeout, Network"| Retry
    Retry -.->|"Do not retry: 400, 401, 403, 404, 422"| Fallback
    CB -.->|"OPEN: BrokenCircuitException"| Fallback
    Attempt -.->|"Timeout after 2.0 s"| Retry
```

The pipeline order from outside to inside is:

1. Fallback
2. TotalRequestTimeout
3. Retry with Exponential Backoff and Jitter
4. Circuit Breaker and Bulkhead
5. AttemptTimeout

The Idempotency-Key is generated once before Retry and reused for every HTTP attempt.

## 5. Diagram 2 — Circuit Breaker, Retry and Fallback during an outage

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant Orders as BookShop.Orders
    participant Port as IPaymentGatewayPort
    participant Retry as Retry Policy
    participant CB as Circuit Breaker
    participant Adapter as PaymentGatewayAdapter
    participant Gateway as External Payment Gateway
    participant Fallback as Fallback

    Customer->>Orders: Initiate payment
    Orders->>Orders: Generate Idempotency-Key K1 once
    Orders->>Port: AuthorizeAsync(paymentId, amount)
    Port->>Retry: Send request with K1

    loop Up to 4 total attempts, same K1
        Retry->>CB: Send attempt
        CB->>Adapter: Forward authorization
        Adapter->>Gateway: POST payments/authorize
        Gateway-->>Adapter: HTTP 503 or Timeout
        Adapter-->>CB: Transient failure
        CB-->>Retry: Transient failure
        Note over Retry,CB: Exponential Backoff + Jitter
    end

    Note over CB: At least 10 calls in 30 s<br/>and failure ratio >= 50%
    CB->>CB: CLOSED -> OPEN

    Customer->>Orders: New payment request
    Orders->>Orders: Generate new key K2
    Orders->>Port: AuthorizeAsync(paymentId, amount)
    Port->>Retry: Send request with K2
    Retry->>CB: Send attempt
    CB-->>Retry: BrokenCircuitException (0 ms)
    Note over Retry: BrokenCircuitException is not retried
    Retry->>Fallback: Final failure
    Fallback-->>Orders: payments.gateway_unavailable
    Orders-->>Customer: HTTP 503 + Retry-After: 15

    Note over CB: After BreakDuration = 15 s
    CB->>CB: OPEN -> HALF-OPEN
    Retry->>CB: Probe request
    CB->>Adapter: Forward probe
    Adapter->>Gateway: POST payments/authorize
    Gateway-->>Adapter: Probe response
    Adapter-->>CB: Probe result

    alt Payment gateway is healthy
        CB->>CB: HALF-OPEN -> CLOSED
        CB-->>Retry: Success
    else Payment gateway still fails
        CB->>CB: HALF-OPEN -> OPEN
        Note over CB: Reset BreakDuration = 15 s
        CB-->>Retry: BrokenCircuitException
        Retry->>Fallback: Final failure
        Fallback-->>Orders: payments.gateway_unavailable
        Orders-->>Customer: HTTP 503 + Retry-After: 15
    end
```

## 6. Fallback strategy

Payment authorization is a critical financial write operation.

The system must never return a fake successful or declined payment when the payment gateway is unavailable.

When the Circuit Breaker is OPEN, or all permitted retries fail, the system uses Controlled Fail Fast:

- Return HTTP 503 Service Unavailable.
- Return RFC 9457 Problem Details.
- Set errorCode to `payments.gateway_unavailable`.
- Set `Retry-After: 15`.
- Do not perform another network call inside the Fallback.
- Do not report a fake authorization result.

## 7. Acceptance criteria

- [x] Five resilience layers are in the required order.
- [x] TotalRequestTimeout is greater than the full retry budget.
- [x] Retry uses Exponential Backoff and Jitter.
- [x] The same Idempotency-Key is used for every retry.
- [x] Business errors 400, 404 and 422 are excluded from ShouldHandle.
- [x] Circuit Breaker uses a 30-second sampling window, 10 minimum calls, 50% failure ratio and 15-second break duration.
- [x] Bulkhead isolates the outgoing payment dependency.
- [x] Circuit Breaker OPEN rejects calls without a network request.
- [x] Half-Open allows a probe and transitions according to its result.
- [x] Payment fallback returns HTTP 503 with Retry-After: 15.
- [x] Both required Mermaid diagrams are included.
