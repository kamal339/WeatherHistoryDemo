# Code Walkthrough: Weather History Demo

This guide explains how the Weather History Demo turns date strings from an input file into a cached historical weather table in Angular.

## 1. Project structure

The application has two main parts:

- An ASP.NET Core API in [WeatherHistoryDemo.Server](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server)
- An Angular client in [weatherhistorydemo.client](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5Cweatherhistorydemo.client)

The main request flow is:

```text
Angular ngOnInit()
  -> GET /api/weather
  -> WeatherController
  -> WeatherService
  -> dates.txt parsing
  -> WeatherRepository cache lookup
  -> Open-Meteo API request only for cache misses
  -> normalized WeatherEntryDto response
  -> Angular table and details panel
```

## 2. Parsing and validating dates

The date input is [dates.txt](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5Cdates.txt). It contains examples of supported formats, including an intentionally invalid date:

```text
02/27/2021
June 2, 2022
Jul-13-2020
April 31, 2022
```

[DateParser](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5CServices%5CDateParser.cs&line=4) owns the parsing rules. It trims the input and tries a fixed list of formats using `DateTime.TryParseExact` and `InvariantCulture`:

- `MM/dd/yyyy`
- `M/d/yyyy`
- `MMMM d, yyyy`
- `MMM d, yyyy`
- `MMM-dd-yyyy`
- `yyyy-MM-dd`

If parsing succeeds, the result is converted to a `DateOnly`. If parsing fails, the service returns an entry shaped as:

```json
{
  "date": "",
  "status": "invalid_date",
  "errorMessage": "Invalid date: 'April 31, 2022'.",
  "source": "input"
}
```

The service also deduplicates valid dates with a `Dictionary<DateOnly, string>` and processes unique dates in ascending order. Blank lines are ignored.

This design makes parsing deterministic: it uses a known format allowlist instead of accepting culturally ambiguous automatic date conversions.

## 3. API integration design

The browser calls `GET /api/weather` through [App.loadWeather](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5Cweatherhistorydemo.client%5Csrc%5Capp%5Capp.ts&line=24). The ASP.NET [WeatherController](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5CControllers%5CWeatherController.cs&line=5) delegates the operation to `IWeatherService` and returns the normalized entries as JSON.

[WeatherService](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5CServices%5CWeatherService.cs&line=8) contains the integration workflow:

1. Read `dates.txt` from the server content root.
2. Parse and validate each nonblank line.
3. Check the local JSON cache for each valid date.
4. On a cache miss, call the Open-Meteo archive endpoint.
5. Normalize the external response to `WeatherEntryDto`.
6. Cache only successful weather entries.

The Open-Meteo request is built around the Dallas coordinates in [appsettings.json](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5Cappsettings.json):

- Latitude: `32.78`
- Longitude: `-96.8`
- Daily fields: minimum temperature, maximum temperature, and precipitation
- Timezone: `auto`

The URL pattern is:

```text
https://archive-api.open-meteo.com/v1/archive
  ?latitude=32.78
  &longitude=-96.8
  &start_date=YYYY-MM-DD
  &end_date=YYYY-MM-DD
  &daily=temperature_2m_min,temperature_2m_max,precipitation_sum
  &timezone=auto
```

The [OpenMeteoOptions](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5CConfiguration%5COpenMeteoOptions.cs&line=3) settings are registered as validated options. Startup validation rejects a malformed base URL, out-of-range coordinates, or a timeout that is not positive.

A named `IHttpClientFactory` client called `OpenMeteo` applies the configured timeout and a consistent user agent. Interface-based dependencies make the date parser, cache, HTTP client, and weather service responsibilities independently replaceable.

## 4. Error handling and storage

### API response shape

[WeatherEntryDto](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5CModels%5CWeatherEntryDto.cs&line=3) gives the UI a stable contract:

- `date`
- `minTemperature`
- `maxTemperature`
- `precipitation`
- `status`
- `errorMessage`
- `source`

Status values include:

- `ok`: weather values were returned
- `invalid_date`: input parsing failed
- `api_error`: Open-Meteo returned a non-success HTTP response
- `timeout`: the HTTP request timed out
- `error`: missing or malformed data occurred

### External API failures

The service distinguishes several failure categories:

- HTTP status errors are mapped to `timeout` for `408` or `api_error` for other failures.
- Request cancellation timeout is reported as a timeout entry only when it was not requested by the caller.
- Network `HttpRequestException` failures become “Could not reach Open-Meteo.”
- Invalid JSON becomes “Open-Meteo returned an invalid response.”
- Missing daily dates or missing weather values become explicit API error entries.
- Caller-requested cancellation is propagated rather than converted into a weather result.

Warnings are logged for HTTP failures, timeouts, network failures, and invalid external JSON.

### File storage and cache behavior

[WeatherRepository](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CWeatherHistoryDemo.Server%5CRepositories%5CWeatherRepository.cs&line=6) stores successful responses in:

```text
WeatherHistoryDemo.Server/weather-data/YYYY-MM-DD.json
```

A cache hit is marked with `source: "cache"`. The repository:

- Returns `null` when a file does not exist.
- Marks valid cached entries as cache-sourced.
- Treats unreadable or malformed JSON as a cache miss and logs a warning.
- Writes a successful API response to a temporary `.tmp` file first.
- Atomically moves the temporary file over the final JSON file.
- Logs cache-write failures without discarding the successful API result.

API failures are never saved. This is important because caching a temporary timeout or network failure would suppress future retries.

## 5. Building the Angular UI

The Angular component in [app.ts](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5Cweatherhistorydemo.client%5Csrc%5Capp%5Capp.ts&line=12) uses signals for local UI state:

- `weather`: normalized table rows
- `loading`: request in progress
- `errorMessage`: browser-visible API failure
- `ascending`: current sort direction
- `selected`: the row currently shown in the details panel

The component loads data during `ngOnInit()` and exposes one retry-capable method, `loadWeather()`.

The table template in [app.html](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5Cweatherhistorydemo.client%5Csrc%5Capp%5Capp.html) provides:

- Loading text while the request is active.
- A visible error block for an Angular HTTP failure.
- Date, minimum temperature, maximum temperature, precipitation, and status columns.
- `-` or “Not available” placeholders for missing values.
- A clickable row that selects a details entry.
- Sort toggle behavior for ascending or descending date order.

The visual layout and states are styled in [app.css](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5Cweatherhistorydemo.client%5Csrc%5Capp%5Capp.css). The table is white on a light page background, while loading and error messages receive separate visual treatment. An error is represented by a red left border and pale red background.

### Loading and error flow

Before subscribing to the HTTP request, `loadWeather()` sets:

```text
loading = true
errorMessage = null
```

On success:

```text
weather = returned entries
loading = false
```

On HTTP failure:

```text
errorMessage = "Could not load weather data. Please verify that the backend API is running."
loading = false
```

This means the UI never shows both the loading message and table at the same time, and the table is hidden whenever an HTTP-level error is present. Entry-level API failures remain in the table because the backend still returns HTTP success with status values such as `timeout`, `api_error`, or `invalid_date`.

## 6. Testing the implementation

The Angular tests in [app.spec.ts](vscopilot://symbol?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5Cweatherhistorydemo.client%5Csrc%5Capp%5Capp.spec.ts&line=4) cover:

- Component creation.
- Retrieval of weather entries through `/api/weather`.
- Date sorting and details selection.
- A browser-visible error for a failed HTTP request.

Together, these tests verify the main HTTP contract, state transitions, sorting behavior, and row selection.

## 7. How AI tools were used and corrected

GitHub Copilot was used to inspect the existing Visual Studio solution and generate or review the backend and Angular changes. It was also used to identify integration gaps across the component, controller, service, repository, and startup configuration.

Useful prompt themes were:

- Design a .NET backend that parses dates, calls Open-Meteo, caches JSON, and exposes `/api/weather`.
- Inspect the Angular scaffold and replace it with loading, error, sorting, table, and details states.
- Review cache behavior, timeout handling, invalid-date output, and startup configuration.

AI was useful for producing initial structure and repetitive integration code, but the implementation was not accepted without review.

### Corrections made

- The date parser was constrained to an explicit format allowlist rather than relying on broad, culture-dependent parsing.
- The API response was normalized into a stable DTO so the Angular UI does not depend directly on Open-Meteo JSON.
- Startup configuration now uses validated options for the external URL, coordinates, and timeout.
- Cache handling was corrected so successful entries are cached, but API failures are not cached; this allows transient outages to be retried on later requests.
- Cache reads and writes include guarded error handling and logging rather than treating every file operation as valid by assumption.
- Caller cancellation is propagated separately from HTTP client timeout behavior.
- Sort state uses an explicit `ascending` signal so the button label and sort direction cannot drift apart.
- Angular HTTP-level failures are separated from entry-level weather statuses: one displays a page error, while the other remains visible in the table.

The final [AI usage notes](vscopilot://file?path=C%3A%5CUsers%5Ckamal339%5Csource%5Crepos%5CWeatherHistoryDemo%5CAI_NOTES.md) also document the prompt themes and the cache correction.

## 8. End-to-end summary

The implementation separates concerns by responsibility:

- `DateParser` handles input syntax.
- `WeatherController` exposes the HTTP endpoint.
- `WeatherService` coordinates parsing, caching, and the external API.
- `WeatherRepository` owns file storage.
- Angular owns presentation and browser state.

The cache stores only confirmed successful weather data, while invalid input and external failures remain explicit result entries or UI errors. This makes the system deterministic, retryable, and straightforward to inspect from the browser or server logs.
