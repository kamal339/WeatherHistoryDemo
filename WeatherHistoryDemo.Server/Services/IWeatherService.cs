using WeatherHistoryDemo.Server.Models;

namespace WeatherHistoryDemo.Server.Services;

public interface IWeatherService
{
    Task<IReadOnlyList<WeatherEntryDto>> GetWeatherAsync(CancellationToken cancellationToken);
}
