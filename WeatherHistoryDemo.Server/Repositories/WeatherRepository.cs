using System.Globalization;
using System.Text.Json;
using WeatherHistoryDemo.Server.Models;

namespace WeatherHistoryDemo.Server.Repositories;

public sealed class WeatherRepository : IWeatherRepository
{
    private readonly string _directory;
    private readonly ILogger<WeatherRepository> _logger;

    public WeatherRepository(IHostEnvironment environment, ILogger<WeatherRepository> logger)
    {
        _directory = Path.Combine(environment.ContentRootPath, "weather-data");
        _logger = logger;
    }

    public async Task<WeatherEntryDto?> ReadAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var path = GetPath(date);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var entry = await JsonSerializer.DeserializeAsync<WeatherEntryDto>(stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);

            if (entry is not null)
            {
                entry.Source = "cache";
            }

            return entry;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(exception, "Could not read cached weather data for {Date}", date);
            return null;
        }
    }

    public async Task SaveAsync(WeatherEntryDto entry, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParseExact(entry.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        var path = GetPath(date);
        var tempPath = path + ".tmp";

        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, entry, cancellationToken: cancellationToken);
            }

            File.Move(tempPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            _logger.LogWarning(exception, "Could not cache weather data for {Date}", entry.Date);
        }
    }

    private string GetPath(DateOnly date) =>
        Path.Combine(_directory, $"{date:yyyy-MM-dd}.json");
}
