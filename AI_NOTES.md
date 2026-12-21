# AI Usage Notes

## Tools

- GitHub Copilot was used to inspect the existing Visual Studio solution and generate/review the backend and Angular changes.

## Useful prompts

1. "Design a clean .NET backend for parsing dates, calling Open-Meteo, caching JSON, and exposing `/api/weather`."
2. "Inspect the existing Angular scaffold and replace it with loading, error, table, sorting, and detail states."
3. "Review the implementation for cache behavior, timeout handling, and invalid-date output."

## Incorrect or non-ideal AI suggestion

One draft version cached API error responses as normal weather files. That would prevent retries after a temporary network or API failure. I corrected this by caching only successful entries and returning transient failures directly to the caller.

## Code written or chosen deliberately

The date parsing rules and normalized DTO shape were defined explicitly rather than delegated to a generic parser, because the exercise requires deterministic support for a small set of formats and an `April 31, 2022` invalid-date case. Cache behavior was also kept intentionally simple: file existence returns the cached entry, while missing or corrupted cache files trigger a fresh request.

I manually reviewed startup configuration, CORS, and sort-state naming rather than relying solely on generated code. Explicit options validation prevents a missing or malformed external API base URL, coordinates, or timeout from reaching runtime; a named sort state keeps the UI action and label unambiguous.
