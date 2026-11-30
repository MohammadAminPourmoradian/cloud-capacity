# Cloud Capacity architecture

Each order reserves CPU, memory, storage and optional public IPs for one VM in one region. Inventory is regional. The customer's quota covers reserved and allocated resources across all regions. The demo uses one SQL Server database, seeded inventory and fixed contract quotas.

## Components

```mermaid
flowchart LR
    subgraph OM[Order Management]
        API[HTTP API] --> Handlers[Order handlers]
        Worker[Expiry worker] --> Handlers
    end
    Client --> API
    Handlers -->|Quota on cache miss| Limits[Customer Limits API]
    Handlers --> SQL[(SQL Server)]
```

Order Management handles capacity queries and the reservation lifecycle. Customer Limits supplies contract quotas. SQL Server stores orders, IP assignments and the ledger of inventory movements.

## Reservation and consistency

- **Reserve.** Check regional stock and customer quota, then place a hold for ten minutes by default. Order history includes requests that successfully reserved capacity. If capacity or quota is insufficient, the API returns an error and keeps no order record. A retry after such an error checks stock and quota again. A valid retry with the same customer and a committed idempotency key returns the existing order.
- **Finalize.** Move a live hold from reserved to allocated. The VM resources stay assigned to the order.
- **Cancel or expire.** Return the resources, including any public IPs, to the original region. The worker checks persisted UTC deadlines every five seconds by default and processes overdue holds after restart. A late finalize call expires the hold and returns `ORDER_STATE_CONFLICT`.

SQL Server locks serialize changes for the same customer and protect shared stock rows across customers. EF Core checks row versions on writes. The order, balance changes, ledger entries and IP assignments commit in one transaction. Each ledger transfer records equal and opposite amounts so stock changes can be audited. Write conflicts roll back so the caller can retry.

## Failure and growth

Order Management caches quotas for 30 seconds by default. A timeout and circuit breaker bound dependency calls. During a Customer Limits outage, a cached quota can still be used for a new reservation. A cache miss fails before writing an order. Existing order reads, replays and transitions use stored data.

Multiple API instances can share the same database and locks. If regions move to separate databases, strict global limits need a shared quota authority or preallocated per-region quotas.
