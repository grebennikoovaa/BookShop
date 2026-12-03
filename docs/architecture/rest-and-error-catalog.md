
# BookShop — REST Resource and Error Catalog

## 1. Scope and architectural boundaries

This document defines the target REST contracts for two cooperating BookShop services:

- **Orders** — owns the Order aggregate and its order lifecycle.
- **Fulfilment** — owns Shipment and Delivery processing.

The design follows the existing `stateDiagram-order-lifecycle.md` and `context-map.md`.

The Order lifecycle is:

`Pending → Confirmed → Prepared → Delivered`

Alternative transitions:

- `Pending → Cancelled`
- `Confirmed → Cancelled` when a refund has been initiated.

`Prepared` and `Delivered` are Fulfilment-owned lifecycle states. Orders publishes the order information required by Fulfilment.

The endpoints below are target API contracts. They do not claim that every route is already implemented in the current controllers.

## 2. REST resource catalog

| Microservice | HTTP method and URI path | CQRS command / query | Initial state → target state | Success code | Safe? | Idempotent |
|---|---|---|---|---:|---|---|
| Orders | `POST /api/v1/orders` | `PlaceOrderCommand` | No Order → Pending | 201 Created, `Location` header | No | Through `Idempotency-Key` |
| Orders | `GET /api/v1/orders` | `GetOrdersQuery` | No state change | 200 OK | Yes | By definition |
| Orders | `GET /api/v1/orders/{orderId}` | `GetOrderByIdQuery` | No state change | 200 OK | Yes | By definition |
| Orders | `PUT /api/v1/orders/{orderId}/lines` | `UpdateOrderLinesCommand` | Pending → Pending | 204 No Content | No | By definition |
| Orders | `POST /api/v1/orders/{orderId}/confirmation` | `ConfirmOrderCommand` | Pending → Confirmed (only after payment is received) | 200 OK | No | Through `Idempotency-Key` |
| Orders | `POST /api/v1/orders/{orderId}/cancellation` | `CancelOrderCommand` | Pending → Cancelled; Confirmed → Cancelled only when a refund has been initiated | 200 OK | No | Through `Idempotency-Key` |
| Orders | `POST /api/v1/orders/{orderId}/payments` | `InitiatePaymentCommand` | Order Pending; Payment absent → Payment Pending | 201 Created, `Location` header | No | Through `Idempotency-Key` |
| Fulfilment | `POST /api/v1/shipments` | `PrepareShipmentCommand` | Order: Confirmed; Shipment: absent → Prepared | 201 Created, `Location` header | No | Through `Idempotency-Key` |
| Fulfilment | `GET /api/v1/shipments/{shipmentId}` | `GetShipmentByIdQuery` | No state change | 200 OK | Yes | By definition |
| Fulfilment | `POST /api/v1/shipments/{shipmentId}/delivery-confirmations` | `ConfirmDeliveryCommand` | Shipment: Prepared → Delivered | 200 OK | No | Through `Idempotency-Key` |
### 2.1 Resource modeling rules

The API uses noun-based intention sub-resources. Commands are represented by creating or changing a resource associated with the aggregate.

Examples:

- `POST /orders/{orderId}/confirmation` expresses the intention to confirm an order.
- `POST /orders/{orderId}/cancellation` expresses the intention to cancel an order.
- `POST /shipments` creates a shipment for a confirmed order.
- `POST /shipments/{shipmentId}/delivery-confirmations` records delivery confirmation.

There is no universal `PUT /orders/{orderId}` that overwrites the entire aggregate.

`PUT /orders/{orderId}/lines` changes only the order lines and is allowed only while the order is Pending. The server must enforce this rule in the domain layer.

### 2.2 HTTP semantics and success codes

- `GET` is safe and idempotent because it does not change aggregate state.
- `PUT` is idempotent by definition: repeating the same order-lines representation produces the same intended resource state.
- `POST` is not idempotent by definition. Critical POST operations use the `Idempotency-Key` mechanism described below.
- `201 Created` is returned when a new resource is created. The response includes a `Location` header with the URI of the created resource.
- `200 OK` is returned when an intention operation completes and returns a representation.
- `204 No Content` is returned when an update succeeds and no response body is required.
- `409 Conflict` is used when the operation is not allowed in the current aggregate state.
- `422 Unprocessable Entity` is used when a business invariant is violated.

### 2.3 Collection query, filtering and pagination

Endpoint:

`GET /api/v1/orders`

Pagination strategy: **Keyset / Cursor pagination**.

Allowed query parameters:

| Parameter | Meaning |
|---|---|
| `cursor` | Opaque cursor returned by the previous response |
| `pageSize` | Number of items requested; default 20, maximum 100 |
| `status` | Filter by Order status: Pending, Confirmed, Cancelled |
| `customerId` | Filter by customer identifier |
| `createdFrom` | Include orders created from this UTC date |
| `createdTo` | Include orders created until this UTC date |
| `sort` | `createdAt` only |
| `direction` | `asc` or `desc`; default `desc` |

The cursor represents the last returned `(CreatedAtUtc, OrderId)` pair. The next page uses that pair as the keyset boundary. The server must apply a stable ordering by `CreatedAtUtc` and `OrderId`.

Maximum page size: **100**.

Example response:

```json
{
  "items": [
    {
      "orderId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
      "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "status": "Pending",
      "totalAmount": 249.00,
      "currency": "PLN"
    }
  ],
  "pageSize": 20,
  "hasNextPage": true,
  "nextCursor": "eyJjcmVhdGVkQXRVdGMiOiIyMDI2LTEyLTAz..."
}
```

### 2.4 HATEOAS links

`GET /api/v1/orders/{orderId}` may include `_links` calculated from the current Order state.

For a Pending order:

```json
{
  "orderId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "status": "Pending",
  "_links": {
    "self": {
      "href": "/api/v1/orders/7c9e6679-7425-40de-944b-e07fc1f90ae7",
      "method": "GET"
    },
    "confirm": {
      "href": "/api/v1/orders/7c9e6679-7425-40de-944b-e07fc1f90ae7/confirmation",
      "method": "POST"
    },
    "cancel": {
      "href": "/api/v1/orders/7c9e6679-7425-40de-944b-e07fc1f90ae7/cancellation",
      "method": "POST"
    }
  }
}
```

For a Delivered order, the `confirm` and `cancel` links are not returned. The server is the authority for allowed state transitions.

### 2.5 REST, gRPC and GraphQL decision

Classic REST is used for public resource-oriented operations and for commands that change aggregate state.

gRPC may be considered for internal service-to-service communication when Fulfilment and Orders require frequent, low-latency, strongly typed communication and streaming is useful.

GraphQL may be considered for a frontend read model that needs to combine order, payment, shipment and delivery information in one flexible query. It is not used for state-changing domain commands in this design.

## 3. Idempotency-Key execution architecture

### 3.1 Critical operation

The selected critical operation is:

`POST /api/v1/orders/{orderId}/payments`

The operation initiates a payment for an order. Repeating the same request must not create another payment.

The client sends:

```http
POST /api/v1/orders/7c9e6679-7425-40de-944b-e07fc1f90ae7/payments
Idempotency-Key: 7f3f6b6a-54b3-4f34-9b1d-1a9c5e0b1234
Content-Type: application/json
```

Example body:

```json
{
  "amount": 249.00,
  "currency": "PLN"
}
```

### 3.2 Server-side sequence diagram

```mermaid
sequenceDiagram
    autonumber
    participant Client as Calling Service
    participant API as Orders API / Idempotency Middleware
    participant DB as Orders SQL Database
    participant Handler as InitiatePaymentCommandHandler

    Client->>API: POST /orders/{id}/payments<br/>Idempotency-Key: K1
    API->>API: Calculate SHA-256(RequestPayloadHash)
    API->>DB: Find record by (IdempotencyKey, RequestPath)

    alt Path 1 — New key
        DB-->>API: Record does not exist
        API->>DB: INSERT InProgress record
        DB-->>API: Reservation committed
        API->>Handler: Execute InitiatePaymentCommand
        Handler->>DB: Begin SQL transaction
        Handler->>DB: Save Payment aggregate
        Handler->>DB: Update IdempotentRequest to Completed<br/>Save response status and JSON
        Handler->>DB: COMMIT transaction
        DB-->>Handler: Commit successful
        Handler-->>API: Saved response
        API-->>Client: HTTP 201 Created<br/>Location: /api/v1/payments/{paymentId}

    else Path 2 — Retry after success, matching hash
        DB-->>API: Completed record, matching RequestPayloadHash
        API-->>Client: Saved response body and status<br/>Idempotent-Replayed: true

    else Path 3 — Parallel request, InProgress
        DB-->>API: Existing record has InProgress status
        API-->>Client: HTTP 409 Conflict<br/>Retry-After: 2

    else Path 4 — Same key, different payload
        DB-->>API: Existing record has different RequestPayloadHash
        API-->>Client: HTTP 422 Unprocessable Entity<br/>errorCode: idempotency.payload_mismatch
    end
```

### 3.3 IdempotentRequests data model

The `IdempotentRequests` table is stored in the **same SQL database as the Payment aggregate**. The aggregate state and the completed idempotency response are committed in the same SQL transaction.

| Column | SQL data type | Constraints / meaning |
|---|---|---|
| `IdempotencyKey` | `uniqueidentifier` | Part of composite primary key; value from HTTP header |
| `RequestPath` | `nvarchar(200)` | Part of composite primary key; operation path |
| `RequestPayloadHash` | `char(64)` | SHA-256 hash of the request body |
| `Status` | `nvarchar(20)` | `InProgress` or `Completed` |
| `ResponseStatusCode` | `int` | Nullable while InProgress; saved HTTP response code |
| `ResponseBodyJson` | `nvarchar(max)` | Nullable while InProgress; serialized response body |
| `CreatedAtUtc` | `datetime2` | Time when the key was first accepted |
| `ExpiresAtUtc` | `datetime2` | Expiration time; TTL is 24 hours |

Primary key:

`PRIMARY KEY (IdempotencyKey, RequestPath)`

The combination of key and request path identifies one operation. The unique constraint prevents two concurrent requests from reserving the same key for the same operation.

The server removes expired records after `ExpiresAtUtc`. The TTL is 24 hours.

### 3.4 Transaction and concurrency rules

1. The server validates that the `Idempotency-Key` header is present and valid.
2. The server calculates the SHA-256 hash of the request body.
3. The server attempts to insert an `InProgress` record for `(IdempotencyKey, RequestPath)`.
4. The insertion is protected by the composite primary key.
5. If another request already owns the key and its status is `InProgress`, the server returns `409 Conflict` with `Retry-After: 2`.
6. If the record is `Completed` and the payload hash matches, the server returns the saved status code and response body with `Idempotent-Replayed: true`. Domain logic is not executed again.
7. If the payload hash does not match, the server returns `422 Unprocessable Entity` with `idempotency.payload_mismatch`.
8. For a new key, the domain command executes.
9. The Payment aggregate and the `Completed` idempotency record, including the exact response status and JSON body, are saved in one SQL transaction.
10. If the transaction fails, neither the aggregate change nor the Completed response is committed.

The initial `InProgress` reservation is committed before the domain command starts. The final aggregate update and the `Completed` response are committed atomically.

The InProgress reservation and the final aggregate transaction are separate database transactions. The unique primary key prevents duplicate reservations. The aggregate state change and the Completed idempotency response must always be committed or rolled back together.

### 3.5 Client-side key generation rule

The calling service creates the idempotency key **before entering the HTTP Retry loop** and passes it into the request operation.

The key is tied to one business intention, such as one payment attempt for one order.

All retries of that same business intention must send exactly the same `Idempotency-Key`.

**Forbidden implementation:**

```csharp
// Incorrect: every Retry iteration creates a new key.
public async Task SendPaymentAsync(
    PaymentRequest request,
    CancellationToken cancellationToken)
{
    var key = Guid.NewGuid();
    // Send HTTP request with key.
}
```

**Correct rule:**

```csharp
// The key is created once, before the Retry loop.
var idempotencyKey = Guid.NewGuid();

await retryPolicy.ExecuteAsync(async () =>
{
    await paymentClient.InitiatePaymentAsync(
        request,
        idempotencyKey,
        cancellationToken);
});
```

`InitiatePaymentAsync` receives the key as an argument and only adds it to the HTTP header. It must not generate a new key internally.

## 4. Error catalog — RFC 9457 Problem Details

All API errors use:

`Content-Type: application/problem+json`

The response follows RFC 9457 and contains:

- `type` — stable URI identifying the error.
- `title` — short human-readable error category.
- `status` — HTTP status code.
- `detail` — explanation of this occurrence.
- `instance` — request path.
- `errorCode` — stable BookShop error code.
- `traceId` — distributed trace identifier.

### 4.1 Domain and integration exception mapping

| Service / context | Domain exception or integration error | `errorCode` | HTTP status | Retry |
|---|---|---|---:|---|
| Orders | `OrderCannotBeConfirmedException` | `orders.order_cannot_be_confirmed` | 409 | No |
| Orders | `OrderCannotBeCancelledException` | `orders.order_cannot_be_cancelled` | 409 | No |
| Orders | Invalid order-line quantity (`ArgumentOutOfRangeException` at the current boundary) | `orders.invalid_order_quantity` | 422 | No |
| Payments | `PaymentRetryWindowExpiredException` | `payments.retry_window_expired` | 422 | No |
| Payments | Invalid payment amount | `payments.invalid_payment_amount` | 422 | No |
| Payments ACL | `PaymentGatewayUnavailableException` / provider timeout | `payments.gateway_unavailable` | 503 | Yes, with the same Idempotency-Key |
| Fulfilment | `OrderNotReadyForShipmentException` | `fulfilment.order_not_ready_for_shipment` | 409 | No |
| Fulfilment | `ShipmentNotReadyForDeliveryException` | `fulfilment.shipment_not_ready_for_delivery` | 409 | No |
| Idempotency | Request with the same key but a different payload hash | `idempotency.payload_mismatch` | 422 | No |
| Idempotency | A matching request is still InProgress | `idempotency.request_in_progress` | 409 | Yes, after Retry-After |
| API contract | Invalid JSON or request fields | `validation.contract_violation` | 400 | No |
| Any service | Requested aggregate does not exist | `resource.not_found` | 404 | No |
| Any service | Unexpected internal error | `internal.unexpected_error` | 500 | No |

The exception names above follow the BookShop architecture documentation. The `errorCode` values are the stable REST contract identifiers used by this catalog. `orders.invalid_order_quantity` represents the current invalid-quantity validation boundary; it does not assert that a dedicated exception class already exists.

### 4.2 RFC 9457 response example

Example: an order cannot be confirmed because payment has not been received.

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json
```

```json
{
  "type": "https://bookshop.local/errors/orders.order_cannot_be_confirmed",
  "title": "Order state conflict",
  "status": 409,
  "detail": "The order cannot be confirmed because payment has not been received.",
  "instance": "/api/v1/orders/7c9e6679-7425-40de-944b-e07fc1f90ae7/confirmation",
  "errorCode": "orders.order_cannot_be_confirmed",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

### 4.3 HTTP status and retry policy

| HTTP status | Meaning | Automatic retry |
|---|---|---|
| 400 Bad Request | Invalid JSON or input contract | Forbidden |
| 404 Not Found | Aggregate or resource does not exist | Forbidden |
| 409 Conflict | Current aggregate state conflict or InProgress idempotency request | Only for InProgress, after Retry-After |
| 422 Unprocessable Entity | Domain invariant or payload mismatch | Forbidden |
| 503 Service Unavailable | Temporary external dependency failure | Allowed with the same Idempotency-Key |
| 500 Internal Server Error | Unexpected programming error | Forbidden by default |

### 4.4 Centralized exception translation

Controllers and CQRS handlers do not implement repeated `try-catch` blocks for domain errors.

A centralized exception handler in the Presentation layer maps domain and integration exceptions to the RFC 9457 Problem Details structure.

The handler must:

- Preserve the stable `errorCode`.
- Return the correct HTTP status.
- Set `Content-Type: application/problem+json`.
- Include the request path in `instance`.
- Include the distributed `traceId`.
- Never expose stack traces or internal database details to the client.

The HTTP adapter translating a remote Problem Details response must preserve the remote `errorCode` and `traceId` when propagating an integration failure.

## 5. API design decisions summary

1. Orders owns the Order aggregate and its Pending, Confirmed and Cancelled states.
2. Fulfilment owns shipment preparation and delivery confirmation.
3. REST intention sub-resources represent business commands and protect aggregate invariants.
4. GET is safe and idempotent; PUT is idempotent by definition; critical POST operations use `Idempotency-Key`.
5. The Orders collection uses keyset pagination with a maximum page size of 100.
6. Payment aggregate persistence and idempotency completion are committed in the same SQL transaction.
7. All API errors follow RFC 9457 Problem Details.
8. The API exposes allowed transitions through HATEOAS links where applicable.

## 6. References

- Existing BookShop documentation: `docs/architecture/stateDiagram-order-lifecycle.md`
- Existing BookShop documentation: `docs/architecture/aggregates-and-invariants.md`
- Existing BookShop documentation: `docs/architecture/context-map.md`
- IETF RFC 9110 — HTTP Semantics: https://www.rfc-editor.org/rfc/rfc9110
- IETF RFC 9457 — Problem Details for HTTP APIs: https://www.rfc-editor.org/rfc/rfc9457
- IETF HTTPAPI — Idempotency-Key HTTP Header Field: https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/
- Richardson Maturity Model: https://martinfowler.com/articles/richardsonMaturityModel.html
- Microsoft — Web API design best practices: https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design
- Zalando RESTful API Guidelines: https://opensource.zalando.com/restful-api-guidelines/
