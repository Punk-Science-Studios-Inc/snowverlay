using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using Forms = System.Windows.Forms;

namespace Snowverlay;

internal static class Brand
{
    internal static readonly Color Paper = Color.FromArgb(0xEE, 0xF4, 0xF8);
    internal static readonly Color PaperHover = Color.FromArgb(0xDC, 0xE9, 0xF2);
    internal static readonly Color Ink = Color.FromArgb(0x0B, 0x1A, 0x2A);
    internal static readonly Color Rule = Color.FromArgb(0xC5, 0xD6, 0xE3);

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
        e.TextColor = e.Item.Enabled ? Brand.Ink : Color.FromArgb(0x4F, 0x64, 0x75);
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
