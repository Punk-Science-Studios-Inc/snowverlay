using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace Snowverlay;

internal sealed class OverlayWindow : Window
{
    internal SnowSurface Surface { get; }
    internal Forms.Screen Screen { get; }
    internal nint Handle => new WindowInteropHelper(this).Handle;

    internal OverlayWindow(Forms.Screen screen, int density)
    {
        Screen = screen;
        Title = "Snowverlay snowfall";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Surface = new SnowSurface(density);
        Content = Surface;
        SourceInitialized += (_, _) =>
        {
            NativeWindows.SetWindowLong(Handle, NativeWindows.ExtendedStyle,
                NativeWindows.GetWindowLong(Handle, NativeWindows.ExtendedStyle) | NativeWindows.RequiredStyles);
            HwndSource.FromHwnd(Handle)?.AddHook(WindowMessage);
            Position();
        };
        Loaded += (_, _) => Position();
    }

    private void Position()
    {
        var bounds = Screen.Bounds;
        // Native coordinates are physical pixels. WPF sizes its contents using this monitor's DPI.
        if (!NativeWindows.SetWindowPos(Handle, new nint(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0010))
            throw new System.ComponentModel.Win32Exception();
    }

    private nint WindowMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == 0x0084) // WM_NCHITTEST
        {
            handled = true;
            return -1; // HTTRANSPARENT
        }
        if (message == 0x0021) // WM_MOUSEACTIVATE
        {
            handled = true;
            return 3; // MA_NOACTIVATE
        }
        return 0;
    }
}
