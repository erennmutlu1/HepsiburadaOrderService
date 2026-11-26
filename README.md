# HepsiburadaOrderService

Background worker service on .NET 10 LTS (`net10.0`) that polls the Hepsiburada OMS API and persists orders and line items to SQLite via Entity Framework Core.

## Requirements

- .NET 10 SDK (`10.0`)

## Configuration

The service validates `HepsiburadaApi` options at startup. Provide credentials via environment variables, `dotnet user-secrets`, or `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "HepsiburadaDb": "Data Source=hepsiburada.db"
  },
  "HepsiburadaApi": {
    "BaseUrl": "https://oms-external.hepsiburada.com",
    "Username": "<api-username>",
    "Password": "<api-password>",
    "MerchantId": "<merchant-id>",
    "TimespanHours": 96,
    "PollIntervalSeconds": 10
  }
}
```

Environment variable overrides use standard .NET double-underscore notation, for example `HepsiburadaApi__Username`, `HepsiburadaApi__Password`, and `HepsiburadaApi__MerchantId`.

## Build and Test

```bash
dotnet build
dotnet test
```

## Run

```bash
dotnet run
```

## Docker

```bash
docker build -t hepsiburada-order-service .
docker run --rm \
  -e HepsiburadaApi__Username="<api-username>" \
  -e HepsiburadaApi__Password="<api-password>" \
  -e HepsiburadaApi__MerchantId="<merchant-id>" \
  hepsiburada-order-service
```
