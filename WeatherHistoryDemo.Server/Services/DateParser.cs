using System.Globalization;

namespace WeatherHistoryDemo.Server.Services;

public sealed class DateParser : IDateParser
{
    private static readonly string[] Formats =
    [
        "MM/dd/yyyy",
        "M/d/yyyy",
        "MMMM d, yyyy",
        "MMM d, yyyy",
        "MMM-dd-yyyy",
        "yyyy-MM-dd"
    ];

    public bool TryParse(string input, out DateOnly date, out string? errorMessage)
    {
        var value = input.Trim();
        foreach (var format in Formats)
        {
            if (DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsed))
            {
                date = DateOnly.FromDateTime(parsed);
                errorMessage = null;
                return true;
            }
        }

        date = default;
        errorMessage = $"Invalid date: '{value}'.";
        return false;
    }
}
