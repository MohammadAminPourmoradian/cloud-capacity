# Cloud Capacity

From the repository root, run with Docker Compose in x86-64 Linux container mode.

```sh
docker compose up --build -d
```

## Try an order

Run in Bash with `curl` and `jq`. The calls check capacity, reserve a VM, read the order, cancel it, and show the order history.

```bash
api=http://localhost:5080/api
orders="$api/customers/alice/orders"

curl -fsS --retry 20 --retry-connrefused --retry-delay 2 "$api/capacity?region=tehran" | jq .
id=$(curl -fsS "$orders" \
  -H "Idempotency-Key: demo-$(date +%s)-$$" \
  --json '{"region":"tehran","item":{"cpu":2,"ramMiB":1024,"storageGiB":20,"publicIpCount":1}}' |
  jq -er '.data.id')
curl -fsS "$orders/$id" | jq .
curl -fsS -X POST "$orders/$id/cancel" | jq .
curl -fsS "$orders" | jq .
```

Use `/finalize` in the transition call to keep the VM resources allocated.
