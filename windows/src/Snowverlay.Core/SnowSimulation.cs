namespace Snowverlay.Core;

// Mirrors omarchy/Snowfall.qml; constants must match spec/snowverlay.json. Coordinates use logical pixels.
public sealed class SnowSimulation
{
    public const int MaxFlakes = 360;
    public const int FlakeWidthDivisor = 14;
    public const double SpawnSeconds = 9;
    public const double MaxFrameSeconds = 0.05;
    public const int PileMaxPixels = 5;
    public const double MeltSeconds = 30;
    public const double DrainMaxSeconds = 15;
    public const double FadeSeconds = 3;

    public sealed class Flake
    {
        public bool Falling { get; internal set; }
        public double X { get; internal set; }
        public double Y { get; internal set; }
        public double Size { get; internal set; }
        internal double Speed;
        internal double PhaseOffset;
        internal double Drift;
    }

    private readonly Random random;
    private double spawnCredit;
    private double meltElapsed;
    private double phase;
    private double endElapsed;
    private double fadeElapsed;

    public SnowSimulation(double width, double height, int density, Random? random = null)
    {
        if (!double.IsFinite(width) || width <= 0 || width > 100000)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (!double.IsFinite(height) || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));
        if (density is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(density));
        Width = width;
        Height = height;
        this.random = random ?? Random.Shared;
        Pile = new byte[(int)Math.Ceiling(width)];
        Flakes = Enumerable.Range(0, Math.Min(MaxFlakes, (int)Math.Ceiling(width * density / FlakeWidthDivisor)))
            .Select(_ => new Flake()).ToArray();
    }

    public double Width { get; }
    public double Height { get; }
    public byte[] Pile { get; }
    public Flake[] Flakes { get; }
    public bool Ending { get; private set; }
    public double Opacity => Math.Clamp(1 - fadeElapsed / FadeSeconds, 0, 1);
    public bool Finished => Ending && fadeElapsed >= FadeSeconds;

    // Stops new flakes. Falling flakes land, then the snow fades out (see Finished).
    public void End() => Ending = true;

    public void Advance(double elapsedSeconds)
    {
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        var seconds = Math.Min(elapsedSeconds, MaxFrameSeconds);
        phase += seconds;
        meltElapsed += seconds;
        if (meltElapsed >= MeltSeconds)
        {
            meltElapsed -= MeltSeconds;
            for (var column = 0; column < Pile.Length; column++)
                if (Pile[column] > 0)
                    Pile[column]--;
        }
        var births = 0;
        if (!Ending)
        {
            spawnCredit += Flakes.Length * seconds / SpawnSeconds;
            births = (int)spawnCredit;
            spawnCredit -= births;
        }
        foreach (var flake in Flakes)
        {
            if (flake.Falling)
            {
                flake.Y += flake.Speed * seconds;
                flake.X += Math.Sin(phase * 1.4 + flake.PhaseOffset) * flake.Drift * seconds;
                if (flake.X < -flake.Size)
                    flake.X += Width + flake.Size;
                else if (flake.X > Width)
                    flake.X -= Width + flake.Size;
                var column = (int)Math.Floor(flake.X + flake.Size / 2);
                var depth = column >= 0 && column < Pile.Length ? Pile[column] : 0;
                if (flake.Y + flake.Size >= Height - depth)
                {
                    if (column >= 0 && column < Pile.Length && Pile[column] < PileMaxPixels)
                        Pile[column]++;
                    flake.Falling = false;
                }
            }
            if (!flake.Falling && births > 0)
            {
                flake.Size = 1.8 + random.NextDouble() * 3.8;
                flake.X = random.NextDouble() * Width;
                flake.Y = -flake.Size;
                flake.Speed = (0.075 + random.NextDouble() * 0.105) * Height;
                flake.PhaseOffset = random.NextDouble() * Math.PI * 2;
                flake.Drift = 8 + random.NextDouble() * 30;
                flake.Falling = true;
                births--;
            }
        }
        if (Ending)
        {
            endElapsed += seconds;
            if (fadeElapsed > 0 || endElapsed >= DrainMaxSeconds || !Flakes.Any(flake => flake.Falling))
                fadeElapsed = Math.Min(FadeSeconds, fadeElapsed + seconds);
        }
    }
}
