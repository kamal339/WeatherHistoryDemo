namespace WeatherHistoryDemo.Server.Services;

public interface IDateParser
{
    bool TryParse(string input, out DateOnly date, out string? errorMessage);
}
