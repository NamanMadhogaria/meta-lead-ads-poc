# Meta Lead Ads + React Native PoC

This local PoC uses a conventional controller-based ASP.NET Core Web API. It receives Meta Lead Ads webhook notifications, stores leads in memory, and broadcasts each new lead over Server-Sent Events (SSE). The React Native screen loads existing leads once and stays subscribed to the SSE stream, so a newly ingested lead appears without device interaction.

## Run the API

```powershell
dotnet run --urls http://localhost:5075
```

Swagger UI is available at [http://localhost:5075/swagger](http://localhost:5075/swagger) after the API starts. The raw OpenAPI document is available at [http://localhost:5075/swagger/v1/swagger.json](http://localhost:5075/swagger/v1/swagger.json).

The default Meta webhook verification token is `local-meta-test-token`. Override it with `Meta__VerifyToken` for a real test setup. Set `Meta__PageAccessToken` to a Page access token when using real Meta callbacks; Meta commonly sends only `leadgen_id`, and the API will then fetch the lead's `field_data` from Graph API.

## Run the mobile example

```powershell
cd mobile
npm install
npx expo start
```

For Android Emulator, `10.0.2.2` points to the host machine. For iOS Simulator use `http://localhost:5075`; for a physical phone use the host computer's LAN IP and allow port 5075 through the firewall.

## Meta configuration

Configure the Meta app webhook callback as `https://<public-tunnel-host>/webhooks/meta`, using the same verify token and subscribing the Page to `leadgen`. Meta cannot call localhost, so use a tunnel such as ngrok or Cloudflare Tunnel.

## Local end-to-end test

With the API and app running, send a representative webhook payload:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5075/webhooks/meta -ContentType 'application/json' -Body (@{
  object = 'page'
  entry = @(@{
    id = 'test-page'
    changes = @(@{
      field = 'leadgen'
      value = @{
        leadgen_id = 'test-lead-001'
        form_id = 'test-form'
        field_data = @(
          @{ name = 'full_name'; values = @('Asha Rao') }
          @{ name = 'email'; values = @('asha@example.com') }
          @{ name = 'phone_number'; values = @('+91 9000000000') }
        )
      }
    })
  })
} | ConvertTo-Json -Depth 10)
```

The new card should appear in the already-open app.

## Assumptions

- In-memory storage is sufficient for a proof of concept; production use needs durable storage and persistent idempotency.
- Meta webhook signature validation and Graph API lead-detail retrieval should be added before production deployment.
- SSE is used because the screen only needs server-to-client notifications.
- The API and app run on the same development network.

## Architecture

`Meta Lead Testing Tool -> MetaWebhookController -> LeadStore -> SSE LeadsController -> React Native FlatList`

The initial `GET /api/leads` prevents missing leads that arrived before the app connected. The SSE subscription then handles new arrivals. Duplicate lead IDs are ignored by the in-memory store.
