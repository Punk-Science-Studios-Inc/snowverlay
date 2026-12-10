using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Snowverlay.Core;

namespace Snowverlay;

public partial class SettingsWindow : Window
{
    private readonly Action<SnowSettings> save;

    internal SettingsWindow(SnowSettings settings, Action<SnowSettings> save)
    {
        this.save = save;
        InitializeComponent();
        Latitude.Text = settings.Latitude?.ToString(CultureInfo.InvariantCulture) ?? "";
        Longitude.Text = settings.Longitude?.ToString(CultureInfo.InvariantCulture) ?? "";
        Chance.Text = settings.Probability.ToString(CultureInfo.InvariantCulture);
        Frequency.Text = settings.FrequencyMinutes.ToString(CultureInfo.InvariantCulture);
        Anyway.IsChecked = settings.SnowAnyway;
        UpdateMode();
        var random = new Random(7);
        for (var i = 0; i < 70; i++)
        {
            var size = 2 + random.NextDouble() * 3.5;
            var opacity = 0.2 + random.NextDouble() * 0.6;
            var (x, y) = (random.NextDouble() * 532, random.NextDouble() * 150);
            if (x < 340 && y is > 12 and < 150)
                continue;
            var flake = new Ellipse { Width = size, Height = size, Fill = (Brush)FindResource("Paper"), Opacity = opacity };
            Canvas.SetLeft(flake, x);
            Canvas.SetTop(flake, y);
            Snow.Children.Add(flake);
        }
    }

    private void ModeChanged(object sender, RoutedEventArgs e)
    {
        if (Coordinates is not null)
            UpdateMode();
    }

    private void UpdateMode()
    {
        Coordinates.IsEnabled = Anyway.IsChecked != true;
        ModeHelp.Text = Anyway.IsChecked == true
            ? "Roll for snowfall at each interval, wherever you are."
            : "Below 5 °C, roll for snowfall at each check. Leave either coordinate blank to pause weather checks. Use decimal degrees, for example 44.65 and -63.57.";
    }

    private void WebsiteClicked(object sender, RequestNavigateEventArgs e)
    {
        Brand.OpenWebsite();
        e.Handled = true;
    }

    private void CancelClicked(object sender, RoutedEventArgs e) => Close();

    private void SaveClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(Chance.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var chance))
                throw new ArgumentException("Enter a whole number for snow chance.");
            if (!int.TryParse(Frequency.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var frequency))
                throw new ArgumentException("Enter a whole number for frequency.");
            var settings = new SnowSettings
            {
                Latitude = ReadCoordinate(Latitude.Text, "latitude"),
                Longitude = ReadCoordinate(Longitude.Text, "longitude"),
                Probability = chance,
                FrequencyMinutes = frequency,
                SnowAnyway = Anyway.IsChecked == true
            };
            settings.Validate();
            save(settings);
            Close();
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Error.Text = error is ArgumentException ? error.Message : "Could not save Snowverlay settings.";
            Error.Visibility = Visibility.Visible;
        }
    }

    private static double? ReadCoordinate(string text, string name)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            throw new ArgumentException($"Enter {name} in decimal degrees using a decimal point.");
        return value;
    }
}
