namespace WeatherHistoryDemo.Server.Configuration;

public sealed class OpenMeteoOptions
{
    public const string SectionName = "OpenMeteo";

    public string BaseUrl { get; set; } = "https://archive-api.open-meteo.com";
    public double Latitude { get; set; } = 32.78;
    public double Longitude { get; set; } = -96.8;
    public int TimeoutSeconds { get; set; } = 15;
}
