// Cores do menu escuro.
using System.Drawing;
using System.Windows.Forms;

namespace Tokimetro
{
    class CoresMenu : ProfessionalColorTable
    {
        static readonly Color F = Color.FromArgb(0x2B, 0x2B, 0x2B), S = Color.FromArgb(0x3D, 0x3D, 0x3D);
        public override Color ToolStripDropDownBackground { get { return F; } }
        public override Color ImageMarginGradientBegin { get { return F; } }
        public override Color ImageMarginGradientMiddle { get { return F; } }
        public override Color ImageMarginGradientEnd { get { return F; } }
        public override Color MenuItemSelected { get { return S; } }
        public override Color MenuItemSelectedGradientBegin { get { return S; } }
        public override Color MenuItemSelectedGradientEnd { get { return S; } }
        public override Color MenuItemBorder { get { return S; } }
        public override Color MenuBorder { get { return S; } }
        public override Color SeparatorDark { get { return S; } }
        public override Color SeparatorLight { get { return F; } }
        public override Color CheckBackground { get { return Color.FromArgb(0x25, 0x7D, 0xE0); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(0x25, 0x7D, 0xE0); } }
        public override Color ButtonSelectedBorder { get { return S; } }
    }
}
