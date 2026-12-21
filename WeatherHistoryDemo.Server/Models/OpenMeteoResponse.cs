using System.Text.Json.Serialization;

namespace WeatherHistoryDemo.Server.Models;

public sealed class OpenMeteoResponse
{
    [JsonPropertyName("daily")]
    public OpenMeteoDaily? Daily { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

public sealed class OpenMeteoDaily
{
    [JsonPropertyName("time")]
    public string[]? Time { get; set; }

    [JsonPropertyName("temperature_2m_min")]
    public double?[]? Temperature2mMin { get; set; }

    [JsonPropertyName("temperature_2m_max")]
    public double?[]? Temperature2mMax { get; set; }

    [JsonPropertyName("precipitation_sum")]
    public double?[]? PrecipitationSum { get; set; }
}
