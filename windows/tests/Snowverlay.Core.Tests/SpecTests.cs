using System.Net;
using System.Text;
using System.Text.Json;
using Snowverlay.Core;
using Xunit;

namespace Snowverlay.Core.Tests;

// Runs the shared cases in spec/snowverlay.json. Omarchy runs the same cases in tests/spec.test.mjs.
public sealed class SpecTests
{
    private static readonly JsonElement Spec = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "spec", "snowverlay.json"))).RootElement;

    private static JsonElement Rules => Spec.GetProperty("rules");

    private static IEnumerable<JsonElement> Cases(string name) => Spec.GetProperty("cases").GetProperty(name).EnumerateArray();

    private static string Expand(string text) => System.Text.RegularExpressions.Regex.Replace(
        text, "PAD(\\d+)", match => new string(' ', int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void ConstantsMatchSpec()
    {
        var simulation = Rules.GetProperty("simulation");
        var snowfall = Rules.GetProperty("snowfall");
        var preview = Rules.GetProperty("preview");
        Assert.Equal(SnowRules.ColdBelowCelsius, Rules.GetProperty("coldBelowCelsius").GetDouble());
        Assert.Equal(SnowSettings.DefaultProbability, Rules.GetProperty("defaultProbability").GetInt32());
        Assert.Equal(SnowSettings.DefaultFrequencyMinutes, Rules.GetProperty("defaultFrequencyMinutes").GetInt32());
        Assert.Equal(SnowSettings.MaximumFrequencyMinutes, Rules.GetProperty("maximumFrequencyMinutes").GetInt32());
        Assert.Equal(SettingsStore.MaxLength, Rules.GetProperty("settingsMaxLength").GetInt32());
        Assert.Equal(WeatherClient.TimeoutSeconds, Rules.GetProperty("weatherTimeoutSeconds").GetInt32());
        Assert.Equal(WeatherClient.MaxResponseBytes, Rules.GetProperty("weatherMaxBytes").GetInt32());
        Assert.Equal(SnowRules.Preview, new SnowEvent(preview.GetProperty("durationSeconds").GetInt32(), preview.GetProperty("density").GetInt32()));
        Assert.Equal(SnowRules.MinimumSnowfallMinutes, snowfall.GetProperty("minimumMinutes").GetInt32());
        Assert.Equal(SnowRules.MaximumSnowfallMinutes, snowfall.GetProperty("maximumMinutes").GetInt32());
        Assert.Equal(SnowRules.Densities, snowfall.GetProperty("densities").GetInt32());
        Assert.Equal(SnowSimulation.MaxFlakes, simulation.GetProperty("maxFlakes").GetInt32());
        Assert.Equal(SnowSimulation.FlakeWidthDivisor, simulation.GetProperty("flakeWidthDivisor").GetInt32());
        Assert.Equal(SnowSimulation.SpawnSeconds, simulation.GetProperty("spawnSeconds").GetDouble());
        Assert.Equal(SnowSimulation.MaxFrameSeconds, simulation.GetProperty("maxFrameSeconds").GetDouble());
        Assert.Equal(SnowSimulation.PileMaxPixels, simulation.GetProperty("pileMaxPixels").GetInt32());
        Assert.Equal(SnowSimulation.MeltSeconds, simulation.GetProperty("meltSeconds").GetDouble());
        Assert.Equal(SnowSimulation.DrainMaxSeconds, simulation.GetProperty("drainMaxSeconds").GetDouble());
        Assert.Equal(SnowSimulation.FadeSeconds, simulation.GetProperty("fadeSeconds").GetDouble());
    }

    [Fact]
    public void IsColdCases()
    {
        foreach (var item in Cases("isCold"))
        {
            var celsius = item.GetProperty("celsius");
            var value = celsius.ValueKind == JsonValueKind.String
                ? double.Parse(celsius.GetString()!, System.Globalization.CultureInfo.InvariantCulture) : celsius.GetDouble();
            Assert.True(item.GetProperty("expect").GetBoolean() == SnowRules.IsCold(value), $"isCold({celsius})");
        }
    }

    [Fact]
    public void SnowfallCases()
    {
        foreach (var item in Cases("snowfall"))
        {
            var values = new Queue<double>(item.GetProperty("random").EnumerateArray().Select(value => value.GetDouble()));
            var actual = SnowRules.Roll(item.GetProperty("probability").GetInt32(), values.Dequeue);
            var expect = item.GetProperty("expect");
            Assert.Equal(expect.ValueKind == JsonValueKind.Null ? null
                : new SnowEvent(expect.GetProperty("durationSeconds").GetInt32(), expect.GetProperty("density").GetInt32()), actual);
        }
    }

    [Fact]
    public void SettingsCases()
    {
        foreach (var item in Cases("settings"))
        {
            var text = Expand(item.GetProperty("text").GetString()!);
            var expect = item.GetProperty("expect");
            SnowSettings? actual;
            try { actual = SettingsStore.Parse(text); }
            catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { actual = null; }
            Assert.True((expect.ValueKind == JsonValueKind.Null ? null : ToSettings(expect)) == actual, $"settings({item.GetProperty("text")})");
        }
    }

    [Fact]
    public void WeatherUrlCases()
    {
        foreach (var item in Cases("weatherUrl"))
        {
            var settings = ToSettings(item.GetProperty("settings"));
            var actual = settings.CanCheckWeather ? WeatherClient.BuildUri(settings).AbsoluteUri : "";
            Assert.Equal(item.GetProperty("expect").GetString(), actual);
        }
    }

    [Fact]
    public async Task TemperatureCases()
    {
        foreach (var item in Cases("temperature"))
        {
            using var http = new HttpClient(new StubHandler((HttpStatusCode)item.GetProperty("status").GetInt32(),
                Expand(item.GetProperty("body").GetString()!)));
            double? actual;
            try
            {
                actual = await new WeatherClient(http).GetTemperatureAsync(
                    new SnowSettings { Latitude = 44, Longitude = -63 }, CancellationToken.None);
            }
            catch (Exception error) when (error is HttpRequestException or InvalidDataException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException)
            { actual = null; }
            var expect = item.GetProperty("expect");
            Assert.Equal(expect.ValueKind == JsonValueKind.Null ? null : expect.GetDouble(), actual);
        }
    }

    private static SnowSettings ToSettings(JsonElement value) => new()
    {
        Latitude = value.GetProperty("latitude").ValueKind == JsonValueKind.Null ? null : value.GetProperty("latitude").GetDouble(),
        Longitude = value.GetProperty("longitude").ValueKind == JsonValueKind.Null ? null : value.GetProperty("longitude").GetDouble(),
        Probability = value.GetProperty("probability").GetInt32(),
        SnowAnyway = value.GetProperty("snowAnyway").GetBoolean(),
        FrequencyMinutes = value.GetProperty("frequencyMinutes").GetInt32()
    };

    private sealed class StubHandler(HttpStatusCode status, string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(content, Encoding.UTF8, "application/json") });
    }
}
