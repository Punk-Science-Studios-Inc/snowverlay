using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using Forms = System.Windows.Forms;

namespace Snowwin;

internal static class Brand
{
    internal static readonly Color Bone = Color.FromArgb(0xF2, 0xEF, 0xE7);
    internal static readonly Color Ink = Color.FromArgb(0x17, 0x15, 0x0F);
    internal static readonly Color Acid = Color.FromArgb(0xD6, 0xFF, 0x3F);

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
        e.TextColor = e.Item.Enabled ? Brand.Ink : Color.FromArgb(0x57, 0x51, 0x48);
        base.OnRenderItemText(e);
    }

    private sealed class BrandColors : Forms.ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Brand.Bone;
        public override Color ImageMarginGradientBegin => Brand.Bone;
        public override Color ImageMarginGradientMiddle => Brand.Bone;
        public override Color ImageMarginGradientEnd => Brand.Bone;
        public override Color MenuBorder => Brand.Ink;
        public override Color MenuItemBorder => Brand.Acid;
        public override Color MenuItemSelected => Brand.Acid;
        public override Color SeparatorDark => Brand.Ink;
        public override Color SeparatorLight => Brand.Bone;
        public override Color CheckBackground => Brand.Acid;
        public override Color CheckSelectedBackground => Brand.Acid;
        public override Color CheckPressedBackground => Brand.Acid;
        public override Color ButtonSelectedBorder => Brand.Ink;
    }
}
