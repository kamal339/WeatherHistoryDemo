using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WeatherHistoryDemo.Server.Configuration;
using WeatherHistoryDemo.Server.Models;
using WeatherHistoryDemo.Server.Repositories;

namespace WeatherHistoryDemo.Server.Services;

public sealed class WeatherService : IWeatherService
{
    private readonly IDateParser _dateParser;
    private readonly IWeatherRepository _repository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly OpenMeteoOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<WeatherService> _logger;

    public WeatherService(
        IDateParser dateParser,
        IWeatherRepository repository,
        IHttpClientFactory httpClientFactory,
        IOptions<OpenMeteoOptions> options,
        IHostEnvironment environment,
        ILogger<WeatherService> logger)
    {
        _dateParser = dateParser;
        _repository = repository;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task<IReadOnlyList<WeatherEntryDto>> GetWeatherAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(_environment.ContentRootPath, "dates.txt");
        if (!File.Exists(path))
        {
            return
            [
                new WeatherEntryDto
                {
                    Status = "error",
                    ErrorMessage = "dates.txt was not found.",
                    Source = "input"
                }
            ];
        }

        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        var validDates = new Dictionary<DateOnly, string>();
        var results = new List<WeatherEntryDto>();

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (!_dateParser.TryParse(line, out var date, out var errorMessage))
            {
                results.Add(new WeatherEntryDto
                {
                    Date = string.Empty,
                    Status = "invalid_date",
                    ErrorMessage = errorMessage,
                    Source = "input"
                });
                continue;
            }

            validDates.TryAdd(date, line);
        }

        foreach (var date in validDates.Keys.OrderBy(value => value))
        {
            var cached = await _repository.ReadAsync(date, cancellationToken);
            if (cached is not null)
            {
                results.Add(cached);
                continue;
            }

            results.Add(await FetchAsync(date, cancellationToken));
        }

        return results;
    }

    private async Task<WeatherEntryDto> FetchAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var url = BuildUrl(dateText);

        try
        {
            var client = _httpClientFactory.CreateClient("OpenMeteo");
            using var response = await client.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var status = response.StatusCode == HttpStatusCode.RequestTimeout
                    ? "timeout"
                    : "api_error";
                _logger.LogWarning("Open-Meteo returned HTTP {StatusCode} ({Reason}) for {Date}",
                    (int)response.StatusCode, response.ReasonPhrase, dateText);
                return new WeatherEntryDto
                {
                    Date = dateText,
                    Status = status,
                    ErrorMessage = $"Open-Meteo returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).",
                    Source = "api"
                };
            }

            var payload = await response.Content.ReadFromJsonAsync<OpenMeteoResponse>(
                cancellationToken: cancellationToken);

            var index = payload?.Daily?.Time is null
                ? -1
                : Array.FindIndex(payload.Daily.Time, value => value == dateText);

            if (payload?.Daily is null || index < 0)
            {
                return GetErrorEntry(dateText, "Open-Meteo returned no daily data for this date.");
            }

            var entryWithData = new WeatherEntryDto
            {
                Date = dateText,
                MinTemperature = GetValue(payload.Daily.Temperature2mMin, index),
                MaxTemperature = GetValue(payload.Daily.Temperature2mMax, index),
                Precipitation = GetValue(payload.Daily.PrecipitationSum, index),
                Status = "ok",
                Source = "api"
            };

            if (entryWithData.MinTemperature is null &&
                entryWithData.MaxTemperature is null &&
                entryWithData.Precipitation is null)
            {
                return GetErrorEntry(dateText, "Open-Meteo returned missing weather values for this date.");
            }

            await _repository.SaveAsync(entryWithData, cancellationToken);
            return entryWithData;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Open-Meteo request timed out for {Date}", dateText);
            return GetErrorEntry(dateText, "The weather request timed out.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Open-Meteo network request failed for {Date}", dateText);
            return GetErrorEntry(dateText, "Could not reach Open-Meteo.");
        }
        catch (Exception exception) when (exception is JsonException)
        {
            _logger.LogWarning(exception, "Open-Meteo returned invalid JSON for {Date}", dateText);
            return GetErrorEntry(dateText, "Open-Meteo returned an invalid response.");
        }
    }

    private static WeatherEntryDto GetErrorEntry(string date, string message)
    {
        return new WeatherEntryDto
        {
            Date = date,
            Status = "error",
            ErrorMessage = message,
            Source = "api"
        };
    }

    private string BuildUrl(string date)
    {
        var latitude = _options.Latitude.ToString(CultureInfo.InvariantCulture);
        var longitude = _options.Longitude.ToString(CultureInfo.InvariantCulture);
        return $"{_options.BaseUrl.TrimEnd('/')}/v1/archive" +
               $"?latitude={Uri.EscapeDataString(latitude)}" +
               $"&longitude={Uri.EscapeDataString(longitude)}" +
               $"&start_date={date}" +
               $"&end_date={date}" +
               "&daily=temperature_2m_min,temperature_2m_max,precipitation_sum" +
               "&timezone=auto";
    }

    private static double? GetValue(double?[]? values, int index) =>
        values is not null && index >= 0 && index < values.Length ? values[index] : null;
}
