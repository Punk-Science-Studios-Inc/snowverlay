using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Snowverlay.Core;

namespace Snowverlay;

internal sealed class SnowSurface : FrameworkElement
{
    private static readonly Brush FlakeBrush = FrozenBrush("Flake");
    private static readonly Brush PileBrush = FrozenBrush("Pile");
    private static readonly Pen Edge = FrozenPen();
    private readonly int density;
    private readonly Stopwatch clock = new();
    private TimeSpan previous;
    private SnowSimulation? simulation;

    internal SnowSurface(int density)
    {
        this.density = density;
        IsHitTestVisible = false;
        Loaded += (_, _) =>
        {
            previous = TimeSpan.Zero;
            clock.Restart();
            CompositionTarget.Rendering += OnFrame;
        };
        Unloaded += (_, _) =>
        {
            CompositionTarget.Rendering -= OnFrame;
            clock.Stop();
        };
        SizeChanged += (_, _) => simulation = ActualWidth > 0 && ActualHeight > 0
            ? new SnowSimulation(ActualWidth, ActualHeight, density) : null;
    }

    internal int FrameCount { get; private set; }

    private void OnFrame(object? sender, EventArgs args)
    {
        var now = clock.Elapsed;
        if ((now - previous).TotalSeconds < 1.0 / 60)
            return;
        simulation?.Advance((now - previous).TotalSeconds);
        previous = now;
        FrameCount++;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (simulation is null)
            return;
        foreach (var flake in simulation.Flakes)
            if (flake.Falling)
                context.DrawEllipse(FlakeBrush, Edge,
                    new Point(flake.X + flake.Size / 2, flake.Y + flake.Size / 2), flake.Size / 2, flake.Size / 2);
        var pile = simulation.Pile;
        for (var start = 0; start < pile.Length;)
        {
            var depth = pile[start];
            var end = start + 1;
            while (end < pile.Length && pile[end] == depth)
                end++;
            if (depth > 0)
                context.DrawRectangle(PileBrush, null, new Rect(start, ActualHeight - depth, end - start, depth));
            start = end;
        }
    }

    private static Brush FrozenBrush(string key) => (Brush)((Brush)Application.Current.Resources[key]).GetAsFrozen();

    private static Pen FrozenPen()
    {
        var pen = new Pen(FrozenBrush("FlakeEdge"), 0.6);
        pen.Freeze();
        return pen;
    }
}
