using System.Drawing;
using System.Windows.Forms;

namespace Indiana
{
    // Colors taken from ScummVM's default scummremastered theme.
    static class Theme
    {
        public static readonly Color Dialog = Color.FromArgb(251, 241, 206);
        public static readonly Color Panel = Color.FromArgb(231, 223, 189);
        public static readonly Color Text = Color.FromArgb(42, 38, 35);
        public static readonly Color Accent = Color.FromArgb(204, 102, 0);
        public static readonly Color Button = Color.FromArgb(130, 29, 6);
        public static readonly Color ButtonHover = Color.FromArgb(180, 39, 9);
        public static readonly Color Line = Color.FromArgb(105, 101, 86);
        public static readonly Color Field = Color.FromArgb(255, 252, 240);

        public static void Apply(Control root)
        {
            root.BackColor = Dialog;
            root.ForeColor = Text;
            Walk(root);
        }

        static void Walk(Control c)
        {
            if (c is Button) StyleButton((Button)c);
            else if (c is TextBox || c is ComboBox || c is ListBox || c is NumericUpDown)
            {
                c.BackColor = Field;
                c.ForeColor = Text;
            }
            else if (c is TabPage || c is Panel || c is TableLayoutPanel || c is FlowLayoutPanel || c is TabControl)
            {
                c.BackColor = Dialog;
                c.ForeColor = Text;
            }
            else if (c is TrackBar)
            {
                c.BackColor = Dialog;
                c.ForeColor = Text;
            }
            else if (c is CheckBox || c is Label)
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = Text;
            }
            foreach (Control child in c.Controls) Walk(child);
        }

        static void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Accent;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = ButtonHover;
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(190, 39, 9);
            b.BackColor = Button;
            b.ForeColor = Color.FromArgb(251, 241, 206);
            b.UseVisualStyleBackColor = false;
        }
    }
}
