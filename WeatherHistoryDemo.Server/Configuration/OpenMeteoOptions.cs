namespace WeatherHistoryDemo.Server.Configuration;

public sealed class OpenMeteoOptions
{
    public const string SectionName = "OpenMeteo";

    public string BaseUrl { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int TimeoutSeconds { get; set; }
}
