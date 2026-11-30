# Cloud Capacity

See the [architecture overview](ARCHITECTURE.md) for design decisions and failure handling.

From the repository root, run with Docker Compose in x86-64 Linux container mode.

```sh
docker compose up --build -d
```

Before trying the API, wait for `http://localhost:5080/health/ready` to return HTTP 200.

## Try an order

```sh
curl 'http://localhost:5080/api/capacity?region=tehran'

curl http://localhost:5080/api/customers/alice/orders \
  -H 'Idempotency-Key: demo-1' \
  --json '{"region":"tehran","item":{"cpu":2,"ramMiB":1024,"storageGiB":20,"publicIpCount":1}}'

# Replace ORDER_ID with data.id from the response above.
curl http://localhost:5080/api/customers/alice/orders/ORDER_ID
curl http://localhost:5080/api/customers/alice/orders
```

To release the reservation, cancel the order.

```sh
curl -X POST http://localhost:5080/api/customers/alice/orders/ORDER_ID/cancel
```

To allocate the reserved resources, finalize the order instead.

```sh
curl -X POST http://localhost:5080/api/customers/alice/orders/ORDER_ID/finalize
```

Use a new idempotency key for each new order.
