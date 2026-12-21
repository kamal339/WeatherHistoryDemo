using WeatherHistoryDemo.Server.Models;

namespace WeatherHistoryDemo.Server.Repositories;

public interface IWeatherRepository
{
    Task<WeatherEntryDto?> ReadAsync(DateOnly date, CancellationToken cancellationToken);
    Task SaveAsync(WeatherEntryDto entry, CancellationToken cancellationToken);
}
