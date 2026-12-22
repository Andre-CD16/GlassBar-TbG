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

        // Rouge des actions destructives et des messages d'erreur
        public static Color Danger { get { return Light ? Hex("#C42B1C") : Hex("#FF8A80"); } }
        // Rouge plein pour un bouton de suppression (texte blanc lisible dans les deux thèmes)
        public static Color DangerFill { get { return Light ? Hex("#C42B1C") : Hex("#D9443A"); } }

        // Couleur choisie par l'utilisateur, telle quelle (icônes, logo)
        public static Color AccentRaw;
        // Couleur du texte posé sur un bouton de couleur d'accent (blanc ou noir selon la clarté)
        public static Color OnAccent;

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
            ApplyAccent();
        }

        // Dérive toutes les couleurs d'accent de la couleur choisie dans "Apparence"
        private static void ApplyAccent()
        {
            Color raw;
            try { raw = Hex(Settings.settingInfo.accentColor); }
            catch { raw = Hex("#8B7CFF"); }
            AccentRaw = raw;

            if (Light)
            {
                Accent = Mix(raw, Color.Black, 0.18f);
                AccentHover = Mix(raw, Color.Black, 0.28f);
                AccentText = Mix(raw, Color.Black, 0.30f);
                AccentSoft = Mix(raw, Color.White, 0.86f);
            }
            else
            {
                Accent = Mix(raw, Color.Black, 0.12f);
                AccentHover = raw;
                AccentText = Mix(raw, Color.White, 0.30f);
                AccentSoft = Mix(raw, Card, 0.80f);
            }
            ToggleOn = Accent;
            OnAccent = Luminance(Accent) > 0.45 ? Hex("#141414") : Color.White;
        }

        // Mélange deux couleurs (amount = part de la seconde, de 0 à 1)
        public static Color Mix(Color a, Color b, float amount)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }

        // Luminance relative (0 = noir, 1 = blanc), formule du W3C
        public static double Luminance(Color c)
        {
            Func<double, double> ch = v => { v /= 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * ch(c.R) + 0.7152 * ch(c.G) + 0.0722 * ch(c.B);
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

        // Barres de défilement assorties au thème (sombres en thème sombre)
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);

        public static void ApplyScrollbars(Control control)
        {
            try { SetWindowTheme(control.Handle, Light ? "Explorer" : "DarkMode_Explorer", null); } catch { }
        }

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
        public enum Kind { Primary, Outline, Subtle, Danger, DangerSolid }

        public Kind Style { get; set; } = Kind.Subtle;
        public bool ShowPlus { get; set; } = false;
        // Couleur réelle derrière le bouton (pour peindre ses coins arrondis), si elle diffère de celle du parent
        public Color ParentColor { get; set; } = Color.Empty;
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
            g.Clear(GetParentColor());

            Color fill, border, text;
            switch (Style)
            {
                case Kind.Primary:
                    fill = hover ? Theme.AccentHover : Theme.Accent; border = fill; text = Theme.OnAccent; break;
                case Kind.Outline:
                    fill = hover ? Theme.Btn : GetParentColor(); border = Theme.ToggleBorder; text = Theme.Text; break;
                case Kind.DangerSolid:
                    fill = hover ? Theme.Mix(Theme.DangerFill, Color.Black, 0.12f) : Theme.DangerFill; border = fill; text = Color.White; break;
                case Kind.Danger:
                    fill = hover ? Theme.Btn : GetParentColor(); border = fill; text = Theme.Danger; break;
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
                using (Pen p = new Pen(Style == Kind.Primary ? Theme.OnAccent : Theme.AccentText, 1.5f))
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
            if (!ParentColor.IsEmpty) return ParentColor;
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

    // Pastille de choix (comme un bouton radio) : remplie de la couleur d'accent quand elle est choisie
    public class ChipButton : Button
    {
        private bool selected;
        private bool hover;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }
        public Color ParentColor { get; set; } = Color.Empty;

        public ChipButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        public int IdealWidth() { return TextRenderer.MeasureText(Text, Font).Width + Theme.S(30); }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color back = ParentColor.IsEmpty ? (Parent != null ? Parent.BackColor : Theme.Card) : ParentColor;
            g.Clear(back);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, Height / 2))
            {
                if (selected)
                    using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, path);
                else
                {
                    if (hover) using (SolidBrush b = new SolidBrush(Theme.Btn)) g.FillPath(b, path);
                    using (Pen p = new Pen(Theme.ToggleBorder)) g.DrawPath(p, path);
                }
            }
            if (Focused && ShowFocusCues)
            {
                using (GraphicsPath path = Theme.RoundedRect(new Rectangle(2, 2, Width - 5, Height - 5), (Height - 4) / 2))
                using (Pen p = new Pen(selected ? Theme.OnAccent : Theme.AccentText, 1.5f))
                    g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), selected ? Theme.OnAccent : Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // Sélecteur numérique  [ - ]  valeur  [ + ]
    public class Stepper : Panel
    {
        public ModernButton Minus { get; private set; }
        public ModernButton Plus { get; private set; }
        private Label lblValue;

        public Stepper(Color parentColor)
        {
            BackColor = parentColor;
            Size = new Size(Theme.S(120), Theme.S(34));
            Minus = new ModernButton { Style = ModernButton.Kind.Subtle, Text = "\u2212", Font = Theme.UiFont(11F), Bounds = new Rectangle(0, 0, Theme.S(34), Theme.S(34)) };
            Plus = new ModernButton { Style = ModernButton.Kind.Subtle, Text = "+", Font = Theme.UiFont(11F), Bounds = new Rectangle(Theme.S(86), 0, Theme.S(34), Theme.S(34)) };
            Minus.AccessibleName = "-";
            Plus.AccessibleName = "+";
            lblValue = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Theme.UiFont(10.5F),
                ForeColor = Theme.Text,
                BackColor = parentColor,
                Bounds = new Rectangle(Theme.S(34), 0, Theme.S(52), Theme.S(34))
            };
            Controls.Add(Minus);
            Controls.Add(lblValue);
            Controls.Add(Plus);
        }

        public string Value { get { return lblValue.Text; } set { lblValue.Text = value; } }
    }

    // Rond de couleur cliquable (choix de la couleur de l'application)
    public class ColorSwatch : Button
    {
        public Color Swatch { get; set; }
        public bool Rainbow { get; set; }
        private bool selected;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }
        public Color ParentColor { get; set; } = Color.Empty;

        public ColorSwatch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(ParentColor.IsEmpty ? (Parent != null ? Parent.BackColor : Theme.Card) : ParentColor);

            int ring = Math.Max(2, Theme.S(3));
            int gap = Theme.S(4);
            Rectangle outer = new Rectangle(ring / 2, ring / 2, Width - ring - 1, Height - ring - 1);
            if (selected || (Focused && ShowFocusCues))
                using (Pen p = new Pen(Theme.Text, ring)) g.DrawEllipse(p, outer);

            Rectangle inner = new Rectangle(ring + gap - 1, ring + gap - 1, Width - 2 * (ring + gap) + 1, Height - 2 * (ring + gap) + 1);
            if (Rainbow)
            {
                // Roue chromatique : quartiers de couleur autour du centre
                Color[] colors = { Color.FromArgb(255, 77, 77), Color.FromArgb(255, 176, 32), Color.FromArgb(232, 232, 58),
                                   Color.FromArgb(63, 178, 127), Color.FromArgb(46, 196, 214), Color.FromArgb(79, 141, 247),
                                   Color.FromArgb(139, 124, 255), Color.FromArgb(224, 92, 154) };
                float sweep = 360f / colors.Length;
                for (int i = 0; i < colors.Length; i++)
                    using (SolidBrush b = new SolidBrush(colors[i])) g.FillPie(b, inner, -90 + i * sweep, sweep + 1);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Swatch)) g.FillEllipse(b, inner);
            }
        }
    }

    // Tuile d'icône (image + nom), utilisée pour choisir une icône de groupe
    public class IconTile : Button
    {
        public Image Picture { get; set; }
        public string Caption { get; set; } = "";
        public bool Dashed { get; set; }
        private bool hover;

        public IconTile()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Color back = Parent != null ? Parent.BackColor : Theme.Card;
            RoundedPanel rp = Parent as RoundedPanel;
            if (rp != null) back = rp.FillColor;
            g.Clear(back);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (hover || (Focused && ShowFocusCues))
                using (GraphicsPath path = Theme.RoundedRect(r, Theme.S(10)))
                using (SolidBrush b = new SolidBrush(Theme.Btn))
                    g.FillPath(b, path);

            int icon = Theme.S(64);
            Rectangle iconRect = new Rectangle((Width - icon) / 2, Theme.S(10), icon, icon);
            if (Dashed)
            {
                using (GraphicsPath path = Theme.RoundedRect(iconRect, Theme.S(14)))
                using (Pen p = new Pen(Theme.ToggleBorder, Math.Max(1.5f, Theme.S(2))) { DashStyle = DashStyle.Dash })
                    g.DrawPath(p, path);
            }
            if (Picture != null)
            {
                Rectangle pic = Dashed ? Rectangle.Inflate(iconRect, -Theme.S(18), -Theme.S(18)) : iconRect;
                g.DrawImage(Picture, pic);
            }
            TextRenderer.DrawText(g, Caption, Font, new Rectangle(0, iconRect.Bottom + Theme.S(6), Width, Theme.S(22)), Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
