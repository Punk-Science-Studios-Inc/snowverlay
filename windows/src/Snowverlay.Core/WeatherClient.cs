using System.Globalization;
using System.Text.Json;

namespace Snowverlay.Core;

public sealed class WeatherClient(HttpClient client)
{
    public const int TimeoutSeconds = 10;
    public const int MaxResponseBytes = 8192;

    public static Uri BuildUri(SnowSettings settings)
    {
        settings.Validate();
        if (!settings.CanCheckWeather)
            throw new InvalidOperationException("Weather checks need both coordinates and a nonzero snow chance.");
        return new Uri("https://api.open-meteo.com/v1/forecast?latitude="
            + settings.Latitude!.Value.ToString("F2", CultureInfo.InvariantCulture)
            + "&longitude=" + settings.Longitude!.Value.ToString("F2", CultureInfo.InvariantCulture)
            + "&current=temperature_2m&temperature_unit=celsius");
    }

    public async Task<double> GetTemperatureAsync(SnowSettings settings, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        using var response = await client.GetAsync(BuildUri(settings), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        if (response.StatusCode != System.Net.HttpStatusCode.OK)
            throw new HttpRequestException("The weather service did not return HTTP 200.");
        if (response.Content.Headers.ContentLength > MaxResponseBytes)
            throw new InvalidDataException("The weather response exceeds 8 KiB.");
        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        var buffer = new byte[MaxResponseBytes + 1];
        var length = 0;
        while (length < buffer.Length)
        {
            var count = await stream.ReadAsync(buffer.AsMemory(length), timeout.Token);
            if (count == 0)
                break;
            length += count;
        }
        if (length > MaxResponseBytes)
            throw new InvalidDataException("The weather response exceeds 8 KiB.");
        using var json = JsonDocument.Parse(buffer.AsMemory(0, length));
        var root = json.RootElement;
        if (root.GetProperty("current_units").GetProperty("temperature_2m").GetString() != "°C")
            throw new InvalidDataException("The weather response must use Celsius.");
        var temperature = root.GetProperty("current").GetProperty("temperature_2m").GetDouble();
        if (!double.IsFinite(temperature))
            throw new InvalidDataException("The weather response has an invalid temperature.");
        return temperature;
    }
}
