# BookMySpot

A small booking app: pick a spot, book it, and print a PDF ticket.

- **`web/`**: Angular 19 UI
- **`api/`**: .NET 10 minimal API (EF Core + SQLite)
- **Ticket printing**: the API renders the ticket with headless Chrome via [PuppeteerSharp](https://www.puppeteersharp.com/)

## Run with Docker (recommended)

Requirements: Docker Desktop.

```bash
docker compose up --build
```

Open http://localhost:8080.

Compose starts three containers:

| Service | What it does |
|---|---|
| `web` | nginx serves the Angular app and forwards `/api` to the API |
| `api` | the .NET API; data is kept in the `bookmyspot-data` volume |
| `chrome` | headless Chromium ([browserless](https://github.com/browserless/browserless)) used to print tickets |

To stop the app, run `docker compose down`. Add `-v` to also delete the database.

## Run locally (without Docker)

Requirements: .NET 10 SDK, Node 22 and Google Chrome.

```bash
# terminal 1: API on http://localhost:5080
cd api
dotnet run

# terminal 2: UI on http://localhost:4200
cd web
npm install
npm start
```

The Angular dev server forwards `/api` calls to `http://localhost:5080` (see `web/proxy.conf.json`).

## Chrome configuration

The API looks for Chrome in this order:

1. `Chrome__WsEndpoint`: connect to a remote Chrome, e.g. `ws://chrome:3000`
2. `Chrome__ExecutablePath`: launch Chrome from this path
3. Common install locations on Windows, macOS and Linux

If no Chrome is found, the ticket endpoint returns **503 Ticket printer unavailable**.
To see which Chrome the API is using, open `GET /health/chrome`.

## API endpoints

| Endpoint | Description |
|---|---|
| `GET /health` | API status and host name |
| `GET /health/chrome` | Which Chrome the API uses |
| `GET /api/spots` | List spots |
| `GET /api/bookings` | List bookings |
| `POST /api/bookings` | Create a booking |
| `GET /api/bookings/{id}/ticket` | Download the PDF ticket |
