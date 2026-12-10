using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Snowverlay;

internal static class Brand
{
    internal static readonly Color Paper = FromResource("Paper");
    internal static readonly Color PaperHover = FromResource("PaperHover");
    internal static readonly Color Ink = FromResource("Ink");
    internal static readonly Color Rule = FromResource("Rule");
    internal static readonly Color Muted = FromResource("Muted");

    private static Color FromResource(string key)
    {
        var color = ((System.Windows.Media.SolidColorBrush)Application.Current.Resources[key]).Color;
        return Color.FromArgb(color.A, color.R, color.G, color.B);
    }

    internal static void OpenWebsite()
    {
        try { Process.Start(new ProcessStartInfo("https://punkscience.ca") { UseShellExecute = true })?.Dispose(); }
        catch (Win32Exception) { }
    }
}

internal sealed class BrandMenuRenderer() : Forms.ToolStripProfessionalRenderer(new BrandColors())
{
    protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Brand.Ink : Brand.Muted;
        base.OnRenderItemText(e);
    }

    private sealed class BrandColors : Forms.ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Brand.Paper;
        public override Color ImageMarginGradientBegin => Brand.Paper;
        public override Color ImageMarginGradientMiddle => Brand.Paper;
        public override Color ImageMarginGradientEnd => Brand.Paper;
        public override Color MenuBorder => Brand.Ink;
        public override Color MenuItemBorder => Brand.PaperHover;
        public override Color MenuItemSelected => Brand.PaperHover;
        public override Color SeparatorDark => Brand.Rule;
        public override Color SeparatorLight => Brand.Paper;
        public override Color CheckBackground => Brand.PaperHover;
        public override Color CheckSelectedBackground => Brand.PaperHover;
        public override Color CheckPressedBackground => Brand.PaperHover;
        public override Color ButtonSelectedBorder => Brand.Ink;
    }
}
