using System.Net;
using System.Text;
using Snowverlay.Core;
using Xunit;

namespace Snowverlay.Core.Tests;

public sealed class SnowTests
{
    [Fact]
    public void DisabledChanceNeverStartsSnow()
    {
        var random = new Random(42);
        for (var i = 0; i < 1000; i++)
            Assert.Null(SnowRules.Roll(0, random.NextDouble));
    }

    [Fact]
    public void GuaranteedSnowUsesAllDurationsAndDensities()
    {
        var random = new Random(42);
        var events = Enumerable.Range(0, 10000).Select(_ => SnowRules.Roll(100, random.NextDouble)!).ToArray();
        Assert.All(events, snow =>
        {
            Assert.InRange(snow.DurationSeconds, 120, 600);
            Assert.Equal(0, snow.DurationSeconds % 60);
            Assert.InRange(snow.Density, 1, 3);
        });
        Assert.Equal(9, events.Select(snow => snow.DurationSeconds).Distinct().Count());
        Assert.Equal(3, events.Select(snow => snow.Density).Distinct().Count());
    }

    [Fact]
    public void SettingsRoundTripAndInvalidSavePreservesExistingFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "snowverlay-tests-" + Guid.NewGuid());
        try
        {
            var store = new SettingsStore(Path.Combine(directory, "settings.json"));
            var settings = new SnowSettings { Latitude = 44.65, Longitude = -63.57, FrequencyMinutes = 12 };
            store.Save(settings);
            Assert.Equal(settings, store.Load());
            Assert.Throws<ArgumentException>(() => store.Save(settings with { Probability = 101 }));
            Assert.Equal(settings, store.Load());
            File.WriteAllText(store.Path, new string(' ', 4097));
            Assert.Throws<InvalidDataException>(() => store.Load());
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    [Fact]
    public void EmptyCoordinatesAndLocalModeDisableWeather()
    {
        Assert.False(new SnowSettings().CanCheckWeather);
        var configured = new SnowSettings { Latitude = 44.65123, Longitude = -63.57123 };
        Assert.True(configured.CanCheckWeather);
        Assert.False((configured with { SnowAnyway = true }).CanCheckWeather);
        Assert.False((configured with { Probability = 0 }).CanCheckWeather);
        Assert.Contains("latitude=44.65&longitude=-63.57", WeatherClient.BuildUri(configured).AbsoluteUri);
        Assert.Throws<ArgumentException>(() => (configured with { Latitude = double.NaN }).Validate());
        Assert.Throws<ArgumentException>(() => (configured with { Longitude = 181 }).Validate());
        Assert.Throws<ArgumentException>(() => (configured with { FrequencyMinutes = 0 }).Validate());
        Assert.Throws<ArgumentException>(() => (configured with { FrequencyMinutes = 1441 }).Validate());
    }

    [Fact]
    public void SnowAccumulatesWithinLimitAndUsesBoundedParticlePool()
    {
        var simulation = new SnowSimulation(320, 180, 3, new Random(42));
        Assert.Equal(69, simulation.Flakes.Length);
        for (var i = 0; i < 60 * 180; i++)
            simulation.Advance(1.0 / 60);
        Assert.Contains(simulation.Pile, depth => depth > 0);
        Assert.All(simulation.Pile, depth => Assert.InRange(depth, (byte)0, (byte)5));
        Assert.All(simulation.Flakes.Where(flake => flake.Falling), flake =>
        {
            Assert.True(double.IsFinite(flake.X) && double.IsFinite(flake.Y));
            Assert.InRange(flake.Size, 1.8, 5.6);
        });
        Assert.Equal(360, new SnowSimulation(7680, 2160, 3).Flakes.Length);
    }

    [Fact]
    public void EndingLetsFallingFlakesLandThenFadesOut()
    {
        var simulation = new SnowSimulation(1920, 1080, 3, new Random(42));
        for (var i = 0; i < 60 * 5; i++)
            simulation.Advance(1.0 / 60);
        var falling = simulation.Flakes.Count(flake => flake.Falling);
        Assert.True(falling > 0);
        simulation.End();
        var seconds = 0.0;
        while (!simulation.Finished)
        {
            simulation.Advance(1.0 / 60);
            seconds += 1.0 / 60;
            var now = simulation.Flakes.Count(flake => flake.Falling);
            Assert.True(now <= falling, "no new flakes start after End");
            falling = now;
            if (falling > 0)
                Assert.Equal(1, simulation.Opacity);
            Assert.True(seconds < SnowSimulation.DrainMaxSeconds + SnowSimulation.FadeSeconds + 0.1);
        }
        Assert.Equal(0, falling);
        Assert.Equal(0, simulation.Opacity);
        Assert.Contains(simulation.Pile, depth => depth > 0);
    }

    [Fact]
    public void SnowMeltsAndLongFramesAreClamped()
    {
        var simulation = new SnowSimulation(1, 1080, 1, new Random(42));
        simulation.Pile[0] = 5;
        simulation.Advance(600);
        Assert.Equal(5, simulation.Pile[0]);
        for (var i = 0; i < 600; i++)
            simulation.Advance(0.05);
        Assert.Equal(4, simulation.Pile[0]);
    }

    [Fact]
    public async Task WeatherReadsCelsius()
    {
        using var http = new HttpClient(new StubHandler(HttpStatusCode.OK,
            "{\"current\":{\"temperature_2m\":2.5},\"current_units\":{\"temperature_2m\":\"°C\"}}"));
        Assert.Equal(2.5, await new WeatherClient(http).GetTemperatureAsync(
            new SnowSettings { Latitude = 44, Longitude = -63 }, CancellationToken.None));
    }

    [Theory]
    [InlineData("{\"current\":{\"temperature_2m\":32},\"current_units\":{\"temperature_2m\":\"°F\"}}")]
    [InlineData("oversized")]
    public async Task WeatherRejectsWrongUnitsAndOversizedResponses(string content)
    {
        using var http = new HttpClient(new StubHandler(HttpStatusCode.OK,
            content == "oversized" ? new string(' ', 8193) : content));
        await Assert.ThrowsAsync<InvalidDataException>(() => new WeatherClient(http).GetTemperatureAsync(
            new SnowSettings { Latitude = 44, Longitude = -63 }, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.Redirect)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task WeatherRejectsRedirectsAndErrors(HttpStatusCode status)
    {
        using var http = new HttpClient(new StubHandler(status, "{}"));
        await Assert.ThrowsAsync<HttpRequestException>(() => new WeatherClient(http).GetTemperatureAsync(
            new SnowSettings { Latitude = 44, Longitude = -63 }, CancellationToken.None));
    }

    private sealed class StubHandler(HttpStatusCode status, string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(content, Encoding.UTF8, "application/json") });
    }
}
