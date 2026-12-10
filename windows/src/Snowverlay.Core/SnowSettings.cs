namespace Snowverlay.Core;

public sealed record SnowSettings
{
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public int Probability { get; init; } = 50;
    public bool SnowAnyway { get; init; }
    public int FrequencyMinutes { get; init; } = 60;

    public bool CanCheckWeather => !SnowAnyway && Probability > 0
        && Latitude.HasValue && Longitude.HasValue;

    public void Validate()
    {
        if (Probability is < 0 or > 100)
            throw new ArgumentException("Snow chance must be between 0 and 100 percent.");
        if (FrequencyMinutes is < 1 or > 1440)
            throw new ArgumentException("Frequency must be between 1 and 1,440 minutes.");
        if (Latitude is double lat && (!double.IsFinite(lat) || Math.Abs(lat) > 90))
            throw new ArgumentException("Latitude must be between -90 and 90.");
        if (Longitude is double lon && (!double.IsFinite(lon) || Math.Abs(lon) > 180))
            throw new ArgumentException("Longitude must be between -180 and 180.");
    }
}

public sealed record SnowEvent(int DurationSeconds, int Density);

public static class SnowRules
{
    public static bool IsCold(double temperature) => double.IsFinite(temperature) && temperature < 5;

    public static SnowEvent? Roll(int probability, Random random)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(probability);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(probability, 100);
        if (random.NextDouble() * 100 >= probability)
            return null;
        return new SnowEvent(random.Next(2, 11) * 60, random.Next(1, 4));
    }
}
