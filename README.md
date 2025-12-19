# OrderMicroservice — Test Task

A minimal microservice that accepts “orders” over HTTP, persists them to PostgreSQL, and processes them asynchronously via RabbitMQ. Processing reserves inventory and marks the order as `Processed` (or `Failed` with a reason).

> Not production-grade by design — the goal is a small, complete, runnable example.

---

## Tech Stack

- **.NET 8 / ASP.NET Core** (Web API)
- **PostgreSQL 16** (persistent storage)
- **EF Core + migrations** (schema + seed data)
- **RabbitMQ** (asynchronous queue)
- **OpenTelemetry Metrics + Prometheus exporter** (basic observability)
- **Docker / Docker Compose** (run full environment)

---

## High-level Flow

1. `POST /orders` validates the request, calculates the order total from inventory prices, **stores** an `Order` + `OrderItems` with status `Pending`, then **enqueues** its `OrderId` to RabbitMQ.
2. The HTTP request returns **immediately** with `202 Accepted`.
3. Background worker (`RabbitMqOrderConsumer`) consumes the message and calls `ProcessOrderAsync`.
4. Processing:
    - reserves inventory (decrements `AvailableQuantity`)
    - simulates business logic (e.g., discount/enrichment) via a short delay
    - sets `Status = Processed` and stores `ProcessedAt`
    - on error, sets `Status = Failed` and stores `FailureReason`
5. A metric counter increments on successful processing: `orders_processed_total`.

---

## API Endpoints

### Submit an order (async)
`POST /orders`

- Returns **202 Accepted** (does not wait for processing).
- Request body includes `CustomerId` and `Items`.
- `TotalAmount` is computed server-side from inventory unit prices (to avoid trusting client totals).

**Body example**
```json
{
  "customerId": "cust-123",
  "items": [
    { "sku": "SKU-001", "quantity": 2 },
    { "sku": "SKU-002", "quantity": 1 }
  ]
}
```

**Response example**
```json
{
    "orderId": "GUID",
    "status": "Pending"
}
```
**Optional idempotency**
- Optional query parameter: `idempotencyKey`
- Unique constraint in DB: `(CustomerId, IdempotencyKey)` prevents duplicates.
- If the same `(CustomerId, idempotencyKey)` is submitted again, the service returns the previously created order id/status.

Example:
`POST /orders?idempotencyKey=abc-123`

>Note: This is “good enough” idempotency for the test task. In production I’d prefer an `Idempotency-Key` header + request hash + expiration strategy.

### Get an order
`GET /orders/{orderId}`

Returns stored order details and status:

- `Pending` / `Processed` / `Failed`
- includes items, totals, timestamps, and failure reason (if any).

### List Inventory
`GET /inventory`

Returns seeded inventory items including SKU, name, unit price, and available quantity.

>I intentionally kept inventory as read-only for this task: enough to validate orders and show stock, without building a full CRUD subsystem.

## Running the Service (Docker Compose)
### Prerequisites
- Docker + Docker Compose

### Start everything
```
docker compose up --build
```

This starts:
- app (API + background worker)
- postgres
- rabbitmq (with management UI)

### URLs
- API (Swagger): http://localhost:8080/swagger
- Prometheus metrics: http://localhost:8080/metrics
- RabbitMQ management UI: http://localhost:15672
  - user: `rabbit`
  - pass: `rabbitpass`
- PostgreSQL exposed locally on localhost:5434 (inside compose it’s postgres:5432)

### Apply migrations / seed data

Migrations are applied automatically on startup:
```
db.Database.Migrate();
```
Inventory is seeded via EF Core `HasData(...)`.

## Quick Test (Swagger)
### Open Swagger UI:

http://localhost:8080/swagger

#### 1) Check seeded inventory

1. Open Inventory → GET /inventory
2. Click Try it out → Execute
3. You’ll get a list of SKUs, prices, and available quantities.
   - Use one of these SKUs when creating an order.

### 2) Submit an order (async)

1. Open Orders → POST /orders
2. Click Try it out
3. (Optional) Set idempotencyKey query param (e.g. demo-1)
4. Use a SKU from step #1, example body:
```json
{
  "customerId": "cust-123",
  "items": [
    { "sku": "SKU-001", "quantity": 2 }
  ]
}
```
5. Click Execute
6. Response is 202 Accepted and returns:
   - orderId
   - initial status (usually Pending)

### 3) Check order status

1. Copy orderId from the create response
2. Open Orders → GET /orders/{orderId}
3. Click Try it out, paste the orderId, then Execute
4. First it may be Pending, then it should become Processed (or Failed with failureReason).
### 4) Metrics (basic observability)

Open:
 - http://localhost:8080/metrics

Look for the counter:
 - `orders_processed_total`

## Design Decisions & Trade-offs
### Why RabbitMQ (vs Redis / others)?

I chose RabbitMQ because:
- It’s a classic fit for async work queues.
- Supports durable queues, message acknowledgements, requeueing, and backpressure (BasicQos).
- Easy to run in Docker Compose (including a management UI).
- The consumer code is straightforward and demonstrates “real” queue semantics (ack/nack).

Trade-off:
- Adds an extra moving part compared to an in-memory channel.
- For production you’d likely add retries/backoff/dead-lettering and a structured message contract/versioning.

### Database choice: PostgreSQL + EF Core

- PostgreSQL is the preferred DB in the task.
- EF Core migrations keep the project reproducible.
- Seed inventory data makes it easy to run locally without extra setup.

### Order totals and validation

- API calculates totals based on current inventory unit prices.
- Validation includes:
  - required CustomerId
  - at least one item
  - non-empty SKU
  - quantity > 0
  - SKU must exist in inventory

Assumption:
- Inventory price at submit time is the price used for the order. (No price history/versioning for this task.)

### Inventory reservation

During processing, the worker reserves inventory by decrementing AvailableQuantity inside a DB transaction.

Assumptions:
- “Reservation” == immediate stock decrement (simplified).
- No multi-warehouse, no partial fulfillment.

Trade-off:
- No explicit ReservedQuantity bookkeeping is used in business logic (the entity includes it, but the demo focuses on AvailableQuantity).

### Failure handling and retries

- If processing fails, the order is marked Failed and FailureReason is saved.
- The consumer does BasicNack(requeue: true) when an exception occurs before ack — this can retry transient errors.

Trade-off:

- No retry limit / exponential backoff / dead-letter queue (“poison message” risk).

- For production I’d add:

  - retry policy with max attempts
  - dead-letter exchange/queue

### Idempotency

- Optional idempotencyKey prevents duplicate orders for the same customer.
- Implemented with:
  - a DB unique constraint (CustomerId, IdempotencyKey)
  - pre-check + fallback to read on unique constraint violation

Trade-off:

- Only covers “create order” idempotency, not the whole pipeline.
- Production approach could include idempotency headers, request hashing, and key expiration.

### Testing

Testing is intentionally light (per task guidance).

### Project Structure (brief)

- `Controllers/` — HTTP endpoints (OrdersController, InventoryController)
- `Services/` — business logic (OrderService, InventoryService)
- `BackgroundServices/` — RabbitMQ consumer worker
- `Queue/` — queue abstractions and RabbitMQ implementation
- `Data/` — EF Core DbContext, entities, migrations/seeding
- `Options/` — RabbitMQ settings
- `Dockerfile + docker-compose.yml` — containerization