using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace client.Classes
{
    // ---------------------------------------------------------------------------------
    // Boîte à outils graphique de GlassBar-TbG : thème clair / sombre, cartes arrondies,
    // boutons modernes et barre de titre assortie au thème.
    // ---------------------------------------------------------------------------------

    // Couleurs de l'interface, choisies selon le thème de Windows (clair ou sombre)
    public static class Theme
    {
        public static bool Light { get; private set; }

        public static Color Bg, Side, Card, Btn, BtnHover, Border, BorderHover, Text, Sub;
        public static Color Accent, AccentHover, AccentText, AccentSoft, ToggleBorder, ToggleKnob, ToggleOn;

        static Theme() { Load(); }

        // (Re)charge les couleurs d'après le réglage de Windows
        public static void Load()
        {
            Light = ImageFunctions.IsWindowsLightTheme();
            if (Light)
            {
                Bg = Hex("#F3F3F3"); Side = Hex("#EBEBEB"); Card = Hex("#FFFFFF");
                Btn = Hex("#F6F6F6"); BtnHover = Hex("#EDEDED");
                Border = Hex("#DEDEDE"); BorderHover = Hex("#C8C8C8");
                Text = Hex("#1B1B1B"); Sub = Hex("#5C5C5C");
                Accent = Hex("#5B48F0"); AccentHover = Hex("#4A37E0"); AccentText = Hex("#4B39D9");
                AccentSoft = Hex("#EDEAFD");
                ToggleBorder = Hex("#8A8A8A"); ToggleKnob = Hex("#5C5C5C"); ToggleOn = Hex("#5B48F0");
            }
            else
            {
                Bg = Hex("#202020"); Side = Hex("#1A1A1A"); Card = Hex("#2B2B2B");
                Btn = Hex("#353535"); BtnHover = Hex("#3F3F3F");
                Border = Hex("#363636"); BorderHover = Hex("#4A4A4A");
                Text = Hex("#F3F3F3"); Sub = Hex("#B0B0B0");
                Accent = Hex("#6D5BFF"); AccentHover = Hex("#7D6DFF"); AccentText = Hex("#A99CFF");
                AccentSoft = Hex("#2F2C48");
                ToggleBorder = Hex("#6A6A6A"); ToggleKnob = Hex("#C8C8C8"); ToggleOn = Hex("#6D5BFF");
            }
        }

        // Convertit une taille en pixels "96 DPI" vers la taille réelle de l'écran (écrans haute résolution)
        public static int S(int pixels)
        {
            uint dpi = client.Forms.frmClient.eDpi == 0 ? 96 : client.Forms.frmClient.eDpi;
            return (int)Math.Round(pixels * dpi / 96f);
        }

        public static Font UiFont(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }

        public static Font UiFontSemibold(float size)
        {
            // "Segoe UI Semibold" existe sur toutes les versions récentes de Windows
            Font f = new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Point);
            return f.Name == "Segoe UI Semibold" ? f : UiFont(size, FontStyle.Bold);
        }

        private static Color Hex(string hex) { return ColorTranslator.FromHtml(hex); }

        // Rectangle aux coins arrondis
        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // ---------- Barre de titre assortie au thème (Windows 10 20H1+ / Windows 11) ----------

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        // dark = true : barre sombre. captionColor : couleur exacte de la barre (Windows 11)
        public static void ApplyTitleBar(IntPtr hwnd, bool dark, Color captionColor, Color textColor)
        {
            try
            {
                int useDark = dark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));

                // Format attendu par Windows : 0x00BBGGRR
                int caption = captionColor.R | (captionColor.G << 8) | (captionColor.B << 16);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
                int text = textColor.R | (textColor.G << 8) | (textColor.B << 16);
                DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref text, sizeof(int));
            }
            catch
            {
                // Ancienne version de Windows : barre de titre par défaut
            }
        }
    }

    // Panneau aux coins arrondis, avec fond et bordure (les "cartes")
    public class RoundedPanel : Panel
    {
        public int Radius { get; set; } = 12;
        public Color FillColor { get; set; } = Color.White;
        public Color BorderColor { get; set; } = Color.Transparent;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, Theme.S(Radius)))
            {
                using (SolidBrush brush = new SolidBrush(FillColor)) e.Graphics.FillPath(brush, path);
                if (BorderColor.A > 0)
                    using (Pen pen = new Pen(BorderColor)) e.Graphics.DrawPath(pen, path);
            }
            base.OnPaint(e);
        }
    }

    // Bouton moderne : principal (couleur d'accent), contour ou discret
    public class ModernButton : Button
    {
        public enum Kind { Primary, Outline, Subtle }

        public Kind Style { get; set; } = Kind.Subtle;
        public bool ShowPlus { get; set; } = false;
        private bool hover;

        public ModernButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        // Largeur idéale du bouton selon son texte
        public int IdealWidth()
        {
            int textWidth = TextRenderer.MeasureText(Text, Font).Width;
            return textWidth + Theme.S(ShowPlus ? 52 : 32);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? GetParentColor() : Theme.Bg);

            Color fill, border, text;
            switch (Style)
            {
                case Kind.Primary:
                    fill = hover ? Theme.AccentHover : Theme.Accent; border = fill; text = Color.White; break;
                case Kind.Outline:
                    fill = hover ? Theme.Btn : GetParentColor(); border = Theme.ToggleBorder; text = Theme.Text; break;
                default:
                    fill = hover ? Theme.BtnHover : Theme.Btn; border = Theme.Border; text = Theme.Text; break;
            }

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, Theme.S(8)))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border)) g.DrawPath(p, path);
            }

            // Contour visible quand le bouton a le focus clavier (accessibilité)
            if (Focused && ShowFocusCues)
            {
                Rectangle f = new Rectangle(2, 2, Width - 5, Height - 5);
                using (GraphicsPath path = Theme.RoundedRect(f, Theme.S(6)))
                using (Pen p = new Pen(Style == Kind.Primary ? Color.White : Theme.AccentText, 1.5f))
                    g.DrawPath(p, path);
            }

            int textLeft = 0;
            if (ShowPlus)
            {
                // Petit "+" dessiné avant le texte
                int size = Theme.S(12);
                int textWidth = TextRenderer.MeasureText(Text, Font).Width;
                int total = size + Theme.S(8) + textWidth;
                int x = (Width - total) / 2;
                int y = (Height - size) / 2;
                using (Pen p = new Pen(text, Math.Max(2f, Theme.S(2))))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, x + size / 2, y, x + size / 2, y + size);
                    g.DrawLine(p, x, y + size / 2, x + size, y + size / 2);
                }
                textLeft = x + size + Theme.S(8);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Width - textLeft, Height), text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private Color GetParentColor()
        {
            RoundedPanel rp = Parent as RoundedPanel;
            if (rp != null) return rp.FillColor;
            return Parent != null ? Parent.BackColor : Theme.Bg;
        }
    }

    // Pastille ronde numérotée (étapes d'aide)
    public class StepBadge : Control
    {
        public StepBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Theme.AccentSoft))
                e.Graphics.FillEllipse(b, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height), Theme.AccentText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
