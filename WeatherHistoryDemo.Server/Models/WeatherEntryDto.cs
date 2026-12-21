namespace WeatherHistoryDemo.Server.Models;

public sealed class WeatherEntryDto
{
    public string Date { get; set; } = string.Empty;
    public double? MinTemperature { get; set; }
    public double? MaxTemperature { get; set; }
    public double? Precipitation { get; set; }
    public string Status { get; set; } = "ok";
    public string? ErrorMessage { get; set; }
    public string? Source { get; set; }
}
