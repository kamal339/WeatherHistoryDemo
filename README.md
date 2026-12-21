# Weather History Demo

A .NET 10 and Angular application that reads dates, fetches historical Dallas weather from Open-Meteo, caches successful results locally, and displays the results in a small Angular UI.

## Requirements

- .NET 10 SDK
- Node.js and npm
- Internet access for Open-Meteo requests

## Run the application

From Visual Studio, open `WeatherHistoryDemo.slnx` and start the solution. The ASP.NET Core project launches the Angular SPA through the SPA proxy.

To run from a terminal:

```powershell
cd WeatherHistoryDemo.Server
dotnet run
```

In a second terminal:

```powershell
cd weatherhistorydemo.client
npm start
```

Open the SPA URL printed by Angular (normally `https://localhost:64798`).

The backend endpoint is:

```text
GET /api/weather
```

## Configuration

Open-Meteo settings are in `WeatherHistoryDemo.Server/appsettings.json`:

- `BaseUrl`: archive API base URL
- `Latitude`: 32.78
- `Longitude`: -96.8
- `TimeoutSeconds`: HTTP timeout
- `CorsOrigins`: permitted frontend origins for separate-origin development

The application validates required Open-Meteo settings at startup. The configured Angular HTTPS origin is allowed through CORS; when using the Visual Studio SPA proxy, requests remain same-origin.

## Input and caching

`WeatherHistoryDemo.Server/dates.txt` contains the exercise dates. Supported formats include `MM/dd/yyyy`, `MMMM d, yyyy`, `MMM d, yyyy`, `MMM-dd-yyyy`, and `yyyy-MM-dd`. Invalid lines are returned with `status: "invalid_date"`.

Successful entries are cached under `WeatherHistoryDemo.Server/weather-data/{yyyy-MM-dd}.json`. A cached file prevents another external request for that date. Failed API responses are not cached so a later request can retry.

## Assumptions

- Temperatures are returned in Celsius and precipitation in millimeters by Open-Meteo.
- `status` is `ok`, `invalid_date`, `api_error`, `timeout`, or `error`.
- Invalid dates have no normalized date value and include an error message.
