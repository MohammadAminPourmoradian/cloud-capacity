# Cloud Capacity

A .NET 10 backend for reserving VM capacity across regions. Docker Compose starts Order Management, its SQL Server database, and a standalone Customer Limits API with fixed demo quotas.

## Quick start

Use Docker Compose with x86-64 Linux containers. Run these commands from the repository root.

```sh
docker compose up --build -d
curl --fail --retry 30 --retry-connrefused --retry-delay 2 'http://localhost:5080/api/capacity?region=tehran'
```

The first startup applies database migrations. The capacity endpoint returns Tehran's demo inventory. Run `docker compose down` to stop the stack. For an order walkthrough, see [Demo](#demo) and [ORDER_FLOW.md](ORDER_FLOW.md).

## API

| Method and path | Behavior |
|---|---|
| `GET /api/capacity?region=tehran` | Free CPU, RAM, storage and public IP capacity for the required region. A missing or blank region returns `400`. |
| `POST /api/customers/{customerId}/orders` | Atomically reserves resources for one VM. Send the required order-level `region`, one `item` object and the `Idempotency-Key` header. |
| `GET /api/customers/{customerId}/orders/{id}` | Reads one order, including its `items` array and expiration time. New orders have one item. |
| `GET /api/customers/{customerId}/orders?page=1&pageSize=20` | Lists persisted customer orders, newest first. Rejected registration attempts leave the history unchanged. |
| `POST /api/customers/{customerId}/orders/{id}/finalize` | Moves an active hold to allocated. |
| `POST /api/customers/{customerId}/orders/{id}/cancel` | Returns held capacity to the regional pool. |
| `GET /internal/customers/{customerId}/limits` | Reads a fixed demo quota from the Customer Limits API on port 5081. |

Order Management wraps successful payloads under `data` and failures under `error`. Errors include `code`, `message`, and optional `details`. The Customer Limits endpoint returns its fixed quota under `data` and a short `error` for unknown customers.

Registration validates the request before looking up the order. A valid request with the same customer ID and idempotency key returns `200` with the existing order, even when the submitted item differs. Insufficient capacity or quota returns `400` with `CAPACITY_UNAVAILABLE` or `CUSTOMER_QUOTA_EXCEEDED`. These errors leave the order history unchanged and the key available for another attempt. A write conflict during registration rolls back the transaction and returns `500` with `INTERNAL_ERROR`. Retrying with the same key returns the existing order if it has been committed.

Finalization and cancellation are idempotent by order ID and action. Repeating the successful action returns the current order. A concurrent write can return `500` with `INTERNAL_ERROR`. Retry the same action on the same order. An incompatible terminal state returns `400` with the current order in `error.details`.

## Demo

The seed data includes Tehran and Tabriz and the customers `alice`, `bob`, and `carol`. Tehran starts with one public IP.

```powershell
$base = 'http://localhost:5080'
$body = '{"region":"tehran","item":{"cpu":2,"ramMiB":1024,"storageGiB":20,"publicIpCount":1}}'
$headers = @{ 'Idempotency-Key' = [guid]::NewGuid().ToString() }
$url = "$base/api/customers/alice/orders"
$order = (Invoke-RestMethod $url -Method Post -Headers $headers -ContentType application/json -Body $body).data
$replay = (Invoke-RestMethod $url -Method Post -Headers $headers -ContentType application/json -Body $body).data
$order.id -eq $replay.id
Invoke-RestMethod "$base/api/capacity?region=tehran"
Invoke-RestMethod "$url/$($order.id)/cancel" -Method Post
```

- **Last IP.** With Tehran's IP free, register the same VM simultaneously for Alice and Bob with distinct keys. Only one order can reserve the IP. The other request returns `400` with `CAPACITY_UNAVAILABLE`, or `500` with `INTERNAL_ERROR` if there is a write conflict. A retry after the conflict returns `CAPACITY_UNAVAILABLE` while the IP is held. The losing customer's history stays unchanged. Cancel the winning order to release the IP, then retry the rejected request with its original key.
- **Expiry and recovery.** In PowerShell, set `$env:RESERVATION_SECONDS='10'` and `$env:WORKER_ENABLED='false'`. Run `docker compose up -d --force-recreate order-management`, create a hold, and wait past `expiresAt`. A late finalize returns `400` with `ORDER_STATE_CONFLICT` and releases that hold atomically. To demo worker catch-up independently, let another hold lapse without calling finalize or cancel, set `$env:WORKER_ENABLED='true'`, recreate Order Management again, then check the order and free capacity. Clear these environment overrides and recreate Order Management to restore defaults.
- **Dependency outage.** Run `docker compose stop customer-limits`. A new registration for a customer with a warm quota cache can proceed until the cache entry expires. A cache miss returns `500` with `INTERNAL_ERROR` and creates no order. An existing order replay or transition still works. Run `docker compose start customer-limits` to restore the dependency. Allow up to 10 seconds for an open circuit to probe again.

Run this query to inspect the journal during the demo.

```powershell
@'
SELECT e.[OrderId], e.[Operation], l.[Owner], l.[Region], l.[Resource],
       l.[Purpose], l.[Amount], l.[BalanceAfter]
FROM [LedgerEntries] e JOIN [LedgerLine] l ON l.[EntryId] = e.[Id]
WHERE e.[OrderId] IS NOT NULL
ORDER BY e.[CreatedAt], l.[Sequence];
'@ | docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -d CloudCapacityOrders'
```

## Design

```mermaid
flowchart LR
    Client --> Orders[Order Management API]
    Orders -->|cache miss| Limits[Customer Limits API]
    Orders --> ODB[(Order and Ledger database)]
    Worker[Expiry Worker] --> ODB
```

Order Management uses the API, Core, Service, and DAL.EF layout. API owns endpoints, transport DTOs and HTTP response formatting. Core owns domain models and persistence contracts. Service owns MediatR handlers, the order expiry worker, reservation rules, and the outbound Customer Limits client. DAL.EF owns EF contexts, repositories, transaction boundaries, mappings, and migrations. Scrutor registers repositories, reservation rules, validators, and the customer limits client using the `IScopeLifetime`, `ISingletonLifetime`, and `ITransientLifetime` markers. Customer Limits is a single API project with an in-memory table of demo quotas.

The worker dispatches expiry through the same command handler as order finalization and cancellation. If an expiry conflicts with another write, the worker checks again on a later sweep. The ordered Rule Engine checks the available capacity and the customer's current usage.

System inventory accounts are regional. A customer has reserved and allocated accounts per resource across all regions. Customer account and line keys store an empty region. Each new order stores one region on the order itself. Cancellation and expiry use that region to return capacity to the original stock. The migration moves the region to the order for existing single-region orders. Existing multi-region orders keep a null order region and retain their item regions so they can still be finalized, cancelled, or expired.

Registration checks whether the region exists before opening the transaction. Capacity, quota and IP availability checks run inside `IOrderUnitOfWork.ExecuteTransactionalAsync`, along with reservation and persistence.

Order, inventory, ledger account, and ledger entry repositories share that scoped EF context. A ledger entry is saved together with its lines.

Order commands take a SQL Server application lock scoped to the customer. If it is busy, the API returns `500` immediately. Registration replays an existing key. Customers can hold multiple reservations with different keys, subject to capacity and quota.

Inside the transaction, Order Management takes update locks on the ledger accounts involved in the operation in a consistent order. Requests that use the same stock account wait for that row. Requests for different customers with disjoint accounts can proceed independently.

Order status, ledger lines, balance summaries and IP assignment commit together. EF checks SQL Server `RowVersion` on each changed order, ledger account and IP address. Unique database keys also protect simultaneous creation of customer accounts, duplicate registration and duplicate ledger entries. A write conflict rolls back the transaction. Order Management uses the application system clock (UTC) for reservation timestamps and expiry. Until the worker or an attempted transition processes an expired hold, reads can still show its persisted `Reserved` status and past `expiresAt`.

The Customer Limits API owns the contract cap. Order Management owns measured consumption, including both held and allocated resources across all regions. It fetches caps before opening the transaction and caches them for 30 seconds per instance by default. The demo assumes contract changes can take effect after that cache window. Previously accepted holds can finish against their reservation terms. The limits client has a two-second timeout and a circuit breaker. Per-customer registration rate limiting and an API concurrency limit bound incoming work. Both are per instance.

Order Management uses one SQL Server database with a binary collation for consistent identifier comparisons. If you provision the database outside Compose, enable `READ_COMMITTED_SNAPSHOT` for consistent reads of customer balances. If each region eventually owns a separate database, keeping global contract quotas strict would require one authority to grant quota permits, or preassigned regional sub-quotas.

The demo covers VM capacity, contract limits and the reservation lifecycle. It uses sample customer IDs in the URL, documentation-range public IP addresses and demo database credentials. Real authentication, billing and VM provisioning are outside the challenge scope.
