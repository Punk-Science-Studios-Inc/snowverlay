namespace Snowverlay.Core;

// Values and behaviour must match spec/snowverlay.json and omarchy/Snow.js.
public sealed record SnowSettings
{
    public const int DefaultProbability = 50;
    public const int DefaultFrequencyMinutes = 60;
    public const int MaximumFrequencyMinutes = 1440;

    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public int Probability { get; init; } = DefaultProbability;
    public bool SnowAnyway { get; init; }
    public int FrequencyMinutes { get; init; } = DefaultFrequencyMinutes;

    public bool CanCheckWeather => !SnowAnyway && Probability > 0
        && Latitude.HasValue && Longitude.HasValue;

    public void Validate()
    {
        if (Probability is < 0 or > 100)
            throw new ArgumentException("Snow chance must be between 0 and 100 percent.");
        if (FrequencyMinutes is < 1 or > MaximumFrequencyMinutes)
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
    public const double ColdBelowCelsius = 5;
    public const int MinimumSnowfallMinutes = 2;
    public const int MaximumSnowfallMinutes = 10;
    public const int Densities = 3;
    public static readonly SnowEvent Preview = new(30, 2);

    public static bool IsCold(double temperature) => double.IsFinite(temperature) && temperature < ColdBelowCelsius;

    // Consumes random values in the same order as Snow.js so shared spec cases apply to both.
    public static SnowEvent? Roll(int probability, Func<double> random)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(probability);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(probability, 100);
        if (random() * 100 >= probability)
            return null;
        var minutes = MinimumSnowfallMinutes + (int)Math.Floor(random() * (MaximumSnowfallMinutes - MinimumSnowfallMinutes + 1));
        return new SnowEvent(minutes * 60, 1 + (int)Math.Floor(random() * Densities));
    }
}
