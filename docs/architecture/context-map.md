# BookShop — context map and ACL

## 1. Subdomain classification
| Context | Classification | Main aggregates | Business justification | Module microarchitecture |
|---|---|---|---|---|
| Orders | Core | Order | Manages the main purchasing process, order lifecycle and business rules that directly control how customers buy books. | Rich Domain Model + Hexagonal / Clean Architecture — order state transitions and invariants require explicit domain logic. |
| Product | Supporting | Not specified in Lab 2 | Provides book catalogue information that customers need to discover and select books. | Transaction Script / Active Record — catalogue operations are primarily reading and updating book information. |
| Inventory | Supporting | InventoryItem | Ensures that the shop does not sell more books than are physically available and manages stock reservations. | Rich Domain Model + Hexagonal / Clean Architecture — stock reservations must enforce availability invariants. |
| Customer | Supporting | Not specified in Lab 2 | Manages customer registration and account information required for purchasing. | Transaction Script / Active Record — basic account management can use straightforward operations. |
| Payments | Supporting | Payment | Processes payments and protects the purchasing process from incorrect payment states and expired retry windows. | Rich Domain Model + Hexagonal / Clean Architecture — payment transitions and retry deadlines require business rules. |
| Shipment | Supporting | Shipment | Coordinates preparation of confirmed orders for dispatch when stock is available. | Rich Domain Model + Hexagonal / Clean Architecture — shipment preparation depends on order and stock conditions. |
| Delivery | Supporting | Delivery | Tracks delivery and confirms that the shipment has reached the customer. | Rich Domain Model + Hexagonal / Clean Architecture — delivery confirmation must follow the shipment lifecycle. |

## 2. Bounded context canvas

### Bounded Context: Orders

| Section | Description |
|---|---|
| Name and purpose | Orders manages the lifecycle of book orders, from order placement to confirmation or cancellation. |
| Strategic classification | Core |
| Main aggregate | Order |
| Ubiquitous Language | Order, OrderLine, Pending, Confirmed, Cancelled, PlaceOrder, ConfirmOrder, CancelOrder |
| Business rules | An order can be confirmed only when its status is Pending and payment has been received. An order that has already been cancelled cannot be cancelled again. Every order line must have a positive quantity. |
| Incoming commands | PlaceOrder, ConfirmOrder, CancelOrder |
| Incoming queries | GetOrderSummary |
| Outgoing events | OrderPlaced, OrderConfirmed, OrderCancelled |
| Dependencies | Product provides book information. Customer provides customer information. Inventory provides stock availability. Payments processes payments. Shipment receives confirmed order information. |
| External systems | External payment gateway |

## 3. Context Map

```mermaid
flowchart LR
    Customer["Customer [U]"]
    Product["Product [U]"]
    Inventory["Inventory [U]"]
    Orders["Orders [D / U]"]
    Payments["Payments [D / U]"]
    Shipment["Shipment [D / U]"]
    Delivery["Delivery [D]"]
    Gateway["External Payment Gateway [U]"]

    Customer -->|"[U] Customer-Supplier [D]"| Orders
    Product -->|"[U] Customer-Supplier [D]"| Orders
    Inventory -->|"[U] Customer-Supplier [D]"| Orders
    Orders <-->|"Partnership"| Payments
    Orders -->|"[U] OHS + Published Language [D]"| Shipment
    Shipment -->|"[U] Customer-Supplier [D]"| Delivery
    Gateway -->|"[U] Anti-Corruption Layer [D]"| Payments
```

## 4. Relationship rationale
| Relationship | Who dictates the model? | Why this pattern? | Main risk |
|---|---|---|---|
| Customer → Orders: Customer-Supplier | Customer | Orders needs customer identity and account information to create an order. | Changes in the customer contract may affect Orders. |
| Product → Orders: Customer-Supplier | Product | Orders needs book information to identify the products being purchased. | Changes in product data may require updates in Orders. |
| Inventory → Orders: Customer-Supplier | Inventory | Orders needs stock availability before the purchasing process can be completed. | Stock information may become outdated. |
| Orders ↔ Payments: Partnership | Both contexts | Order confirmation depends on payment confirmation, so both contexts must coordinate their contracts and changes. | Coordination and release coupling. |
| Orders → Shipment: OHS + Published Language | Orders | Orders publishes a stable order contract that Shipment can consume. | Changes to the published contract may break consumers. |
| Shipment → Delivery: Customer-Supplier | Shipment | Delivery needs shipment information to confirm the delivery process. | Changes to shipment information may affect Delivery. |
| Payment Gateway → Payments: Anti-Corruption Layer | External payment provider | Payments translates the external provider model into the BookShop domain language. | Translation complexity and external API changes. |

## 5. Anti-Corruption layer specification


### 5.1 Selected integration
The selected integration is between the Payments bounded context and an external Payment Gateway.

The external provider uses its own API, payment statuses, identifiers and error codes.

The Anti-Corruption Layer protects the BookShop domain model by translating external data into BookShop concepts.

The Payments domain continues to use its own Payment, Money and PaymentRetryWindow concepts.

### 5.2 ACL flow

flowchart TD
    A["Payments Domain"]
    B["IPaymentGatewayPort"]
    C["PaymentGatewayTranslator"]
    D["PaymentGatewayAdapter"]
    E["External Payment Gateway"]

    A --> B
    B --> C
    C --> D
    D --> E

    E -->|"Payment approved"| D
    D --> C
    C --> B
    B --> A

    E -.->|"Timeout / provider error"| D
    D -.->|"Translated domain exception"| A
### 5.3 Domain port

public interface IPaymentGatewayPort
{
    Task<PaymentGatewayResult> AuthorizeAsync(
        PaymentId paymentId,
        Money amount,
        CancellationToken cancellationToken);
}
### 5.4 Foreign-to-Domain mapping
| External field or code | Meaning in external system | BookShop equivalent |
|---|---|---|
| transaction_id | Payment transaction identifier | ProviderReference |
| amount_minor | Amount expressed in minor currency units | Money |
| currency_code | Three-letter currency code | Money.Currency |
| status = APPROVED | Payment approved by provider | Payment status Received |
| status = DECLINED | Payment declined by provider | PaymentRejected event |
| error_code = TIMEOUT | Provider did not respond in time | PaymentGatewayUnavailableException |

## 6. Architectural decisions summary

### Decision 1: Orders as the Core Bounded Context

Orders is classified as the Core subdomain because it manages the main purchasing process and contains important business invariants.

### Decision 2: Rich Domain Model for Business-Critical Contexts

Orders, Payments and Inventory use Rich Domain Model with Hexagonal / Clean Architecture because they contain important business rules and state transitions.

### Decision 3: Partnership Between Orders and Payments

Orders and Payments use the Partnership relationship because successful order confirmation depends on payment confirmation. Both contexts must coordinate changes to their integration contract.

### Decision 4: Anti-Corruption Layer for Payment Gateway Integration

The Payments context uses an Anti-Corruption Layer to protect its domain model from external payment provider formats, statuses and error codes.

### Decision 5: Published Language Between Orders and Shipment

Orders provides a stable published contract for Shipment so that shipment preparation does not depend on internal implementation details of the Orders context.

### Conclusion

The proposed architecture separates BookShop business responsibilities into bounded contexts. Orders remains the central purchasing context, while Payments, Inventory, Product, Customer, Shipment and Delivery support the overall business process. External payment integration is isolated behind an Anti-Corruption Layer.