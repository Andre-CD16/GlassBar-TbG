using GlassBar.Shared;
using client.Classes;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace client.Forms
{
    // Sélecteur de couleur au style de GlassBar-TbG (remplace la boîte "Couleurs" de Windows).
    // Modèle TSV : Teinte (Hue, 0-360°), Saturation (0-1), Valeur / luminosité (0-1).
    // - le grand carré règle la saturation (horizontal) et la luminosité (vertical) ;
    // - la barre verticale règle la teinte ;
    // - on peut aussi taper un code hexadécimal (#1CFF9E) ou les valeurs Rouge / Vert / Bleu.
    public class frmColorPicker : Form
    {
        public Color SelectedColor { get; private set; }

        private readonly Color original;
        private float hue, sat, val;
        private bool updating; // évite les boucles quand on met les champs à jour par le code

        private SvBox svBox;
        private HueBar hueBar;
        private PreviewBox preview;
        private TextBox txtHex, txtR, txtG, txtB;
        private RoundedPanel hexBox, rBox, gBox, bBox;
        private ModernButton btnOk, btnCancel;
        private readonly List<ColorSwatch> quick = new List<ColorSwatch>();

        private static readonly string[] BasicColors =
        {
            "#FF4D4D", "#FF8A3C", "#F5C842", "#3FB27F", "#2EC4D6", "#4F8DF7", "#8B7CFF", "#E05C9A",
            "#FFFFFF", "#B0B0B0", "#5A5A5A", "#000000"
        };

        // Ouvre le sélecteur ; renvoie true et la couleur choisie si l'utilisateur valide
        public static bool Pick(IWin32Window owner, Color initial, out Color result)
        {
            using (frmColorPicker f = new frmColorPicker(initial))
            {
                bool ok = f.ShowDialog(owner) == DialogResult.OK;
                result = ok ? f.SelectedColor : initial;
                return ok;
            }
        }

        public frmColorPicker(Color initial)
        {
            original = Color.FromArgb(255, initial.R, initial.G, initial.B);
            SelectedColor = original;
            RgbToHsv(original, out hue, out sat, out val);

            Text = Lang.T("color.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            Font = Theme.UiFont(9.75F);
            KeyPreview = true;
            try { Icon = IconLibrary.ToIcon(IconLibrary.CurrentAppLogo(64)); } catch { }

            int pad = Theme.S(24);
            int square = Theme.S(272);
            int barW = Theme.S(22);
            int gap = Theme.S(16);
            int rightX = pad + square + gap + barW + Theme.S(24);
            int rightW = Theme.S(232);

            Label lblTitle = NewLabel(Lang.T("color.title"), Theme.UiFontSemibold(14F), Theme.Text, Theme.Bg, new Point(pad - Theme.S(2), pad - Theme.S(8)));
            Label lblSub = NewLabel(Lang.T("color.subtitle"), Theme.UiFont(9.5F), Theme.Sub, Theme.Bg, new Point(pad, pad + Theme.S(22)));
            Controls.Add(lblTitle);
            Controls.Add(lblSub);

            int top = pad + Theme.S(58);

            // ---------- Carré saturation / luminosité + barre de teinte ----------
            svBox = new SvBox { Bounds = new Rectangle(pad, top, square, square) };
            svBox.ValueChanged += (s, e) => { sat = svBox.Sat; val = svBox.Val; FromHsv(); };
            Controls.Add(svBox);

            hueBar = new HueBar { Bounds = new Rectangle(pad + square + gap, top, barW, square) };
            hueBar.ValueChanged += (s, e) => { hue = hueBar.Hue; svBox.Hue = hue; FromHsv(); };
            Controls.Add(hueBar);

            // ---------- Colonne de droite ----------
            int y = top;
            preview = new PreviewBox { Bounds = new Rectangle(rightX, y, rightW, Theme.S(64)), Before = original, After = original };
            preview.BeforeClicked += (s, e) => SetColor(original);
            Controls.Add(preview);
            y += Theme.S(64) + Theme.S(6);
            Controls.Add(NewLabel(Lang.T("color.before"), Theme.UiFont(8.75F), Theme.Sub, Theme.Bg, new Point(rightX, y)));
            Label lblAfter = NewLabel(Lang.T("color.after"), Theme.UiFont(8.75F), Theme.Sub, Theme.Bg, Point.Empty);
            lblAfter.Location = new Point(rightX + rightW - TextRenderer.MeasureText(lblAfter.Text, lblAfter.Font).Width, y);
            Controls.Add(lblAfter);

            // Code hexadécimal
            y += Theme.S(30);
            Controls.Add(NewLabel(Lang.T("color.hex"), Theme.UiFont(9F), Theme.Sub, Theme.Bg, new Point(rightX, y)));
            y += Theme.S(22);
            hexBox = NewField(new Rectangle(rightX, y, rightW, Theme.S(36)), out txtHex, 7);
            txtHex.CharacterCasing = CharacterCasing.Upper;
            txtHex.Font = new Font("Consolas", 11F);
            txtHex.TextChanged += (s, e) => { if (!updating) TryHex(txtHex.Text, false); };
            txtHex.Leave += (s, e) => UpdateFields();
            Controls.Add(hexBox);

            // Rouge / Vert / Bleu
            y += Theme.S(36) + Theme.S(14);
            int fieldW = (rightW - 2 * Theme.S(10)) / 3;
            string[] names = { Lang.T("color.red"), Lang.T("color.green"), Lang.T("color.blue") };
            for (int i = 0; i < 3; i++)
                Controls.Add(NewLabel(names[i], Theme.UiFont(9F), Theme.Sub, Theme.Bg, new Point(rightX + i * (fieldW + Theme.S(10)), y)));
            y += Theme.S(22);
            rBox = NewField(new Rectangle(rightX, y, fieldW, Theme.S(36)), out txtR, 3);
            gBox = NewField(new Rectangle(rightX + fieldW + Theme.S(10), y, fieldW, Theme.S(36)), out txtG, 3);
            bBox = NewField(new Rectangle(rightX + 2 * (fieldW + Theme.S(10)), y, fieldW, Theme.S(36)), out txtB, 3);
            foreach (TextBox t in new[] { txtR, txtG, txtB })
            {
                t.TextAlign = HorizontalAlignment.Center;
                t.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
                t.TextChanged += (s, e) => { if (!updating) TryRgb(); };
                t.Leave += (s, e) => UpdateFields();
                t.MouseWheel += RgbWheel;
            }
            Controls.Add(rBox);
            Controls.Add(gBox);
            Controls.Add(bBox);

            // ---------- Couleurs rapides : favoris de l'utilisateur, puis couleurs de base ----------
            int qy = top + square + Theme.S(20);
            Controls.Add(NewLabel(Lang.T("color.quick"), Theme.UiFont(9F), Theme.Sub, Theme.Bg, new Point(pad, qy)));
            qy += Theme.S(24);

            List<string> colors = new List<string>();
            try
            {
                foreach (string fav in Settings.settingInfo.favoriteColors)
                    if (!colors.Contains(fav.ToUpperInvariant())) colors.Add(fav.ToUpperInvariant());
            }
            catch { }
            foreach (string c in BasicColors)
                if (!colors.Contains(c)) colors.Add(c);

            int sw = Theme.S(30), step = Theme.S(36);
            int perRow = Math.Max(1, (rightX + rightW - pad + Theme.S(6)) / step);
            int count = Math.Min(colors.Count, perRow * 2);
            for (int i = 0; i < count; i++)
            {
                Color col;
                try { col = ColorTranslator.FromHtml(colors[i]); } catch { continue; }
                ColorSwatch swatch = new ColorSwatch
                {
                    Swatch = col,
                    ParentColor = Theme.Bg,
                    Bounds = new Rectangle(pad + (i % perRow) * step, qy + (i / perRow) * step, sw + Theme.S(4), sw + Theme.S(4)),
                    AccessibleName = colors[i],
                    TabStop = false
                };
                Color chosen = col;
                swatch.Click += (s, e) => SetColor(chosen);
                new ToolTip().SetToolTip(swatch, colors[i]);
                Controls.Add(swatch);
                quick.Add(swatch);
            }
            int quickBottom = qy + ((count + perRow - 1) / perRow) * step;

            // ---------- Boutons ----------
            int width = rightX + rightW + pad;
            btnOk = new ModernButton { Style = ModernButton.Kind.Primary, Text = Lang.T("color.ok"), Font = Theme.UiFontSemibold(10.5F) };
            btnOk.Size = new Size(Math.Max(btnOk.IdealWidth(), Theme.S(110)), Theme.S(40));
            btnOk.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            btnCancel = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("common.cancel"), Font = Theme.UiFont(10.5F), DialogResult = DialogResult.Cancel };
            btnCancel.Size = new Size(btnCancel.IdealWidth(), Theme.S(40));
            int by = Math.Max(quickBottom, y + Theme.S(36)) + Theme.S(20);
            btnOk.Location = new Point(width - pad - btnOk.Width, by);
            btnCancel.Location = new Point(btnOk.Left - Theme.S(10) - btnCancel.Width, by);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;

            ClientSize = new Size(width, btnOk.Bottom + pad);

            hueBar.Hue = hue;
            svBox.Hue = hue;
            svBox.SetSv(sat, val);
            UpdateFields();
        }

        // ---------- Synchronisation ----------

        // Le carré ou la barre a bougé : on recalcule la couleur
        private void FromHsv()
        {
            SelectedColor = HsvToRgb(hue, sat, val);
            UpdateFields();
        }

        // Une couleur choisie ailleurs (favori, champ, "Avant") : on replace le carré et la barre
        private void SetColor(Color c)
        {
            SelectedColor = Color.FromArgb(255, c.R, c.G, c.B);
            float h, s, v;
            RgbToHsv(SelectedColor, out h, out s, out v);
            // Gris : la teinte n'a pas de sens, on garde celle de la barre
            if (s > 0.001f && v > 0.001f) hue = h;
            sat = s; val = v;
            hueBar.Hue = hue;
            svBox.Hue = hue;
            svBox.SetSv(sat, val);
            UpdateFields();
        }

        private void UpdateFields(TextBox skip = null)
        {
            updating = true;
            Color c = SelectedColor;
            if (skip != txtHex) txtHex.Text = "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            if (skip != txtR) txtR.Text = c.R.ToString();
            if (skip != txtG) txtG.Text = c.G.ToString();
            if (skip != txtB) txtB.Text = c.B.ToString();
            preview.After = c;
            foreach (ColorSwatch s in quick) s.Selected = s.Swatch.ToArgb() == c.ToArgb();
            updating = false;
        }

        private void TryHex(string text, bool force)
        {
            string t = text.Trim().TrimStart('#');
            if (t.Length == 3) t = "" + t[0] + t[0] + t[1] + t[1] + t[2] + t[2]; // #F80 = #FF8800
            int rgb;
            if (t.Length == 6 && int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
            {
                Color c = Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
                ApplyTyped(c, txtHex);
            }
        }

        private void TryRgb()
        {
            int r, g, b;
            if (int.TryParse(txtR.Text, out r) && int.TryParse(txtG.Text, out g) && int.TryParse(txtB.Text, out b)
                && r <= 255 && g <= 255 && b <= 255)
            {
                TextBox active = txtR.Focused ? txtR : txtG.Focused ? txtG : txtB.Focused ? txtB : null;
                ApplyTyped(Color.FromArgb(r, g, b), active);
            }
        }

        // Applique une couleur tapée au clavier sans réécrire le champ en cours de saisie
        private void ApplyTyped(Color c, TextBox source)
        {
            SelectedColor = c;
            float h, s, v;
            RgbToHsv(c, out h, out s, out v);
            if (s > 0.001f && v > 0.001f) hue = h;
            sat = s; val = v;
            hueBar.Hue = hue;
            svBox.Hue = hue;
            svBox.SetSv(sat, val);
            UpdateFields(source);
        }

        // Molette sur un champ R, G ou B : +1 / -1
        private void RgbWheel(object sender, MouseEventArgs e)
        {
            TextBox t = (TextBox)sender;
            int v;
            if (!int.TryParse(t.Text, out v)) v = 0;
            v = Math.Max(0, Math.Min(255, v + (e.Delta > 0 ? 1 : -1)));
            t.Text = v.ToString();
        }

        // ---------- Conversions TSV <-> RVB ----------

        public static Color HsvToRgb(float h, float s, float v)
        {
            h = ((h % 360f) + 360f) % 360f;
            float c = v * s;
            float x = c * (1 - Math.Abs((h / 60f) % 2 - 1));
            float m = v - c;
            float r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromArgb(Clamp((r + m) * 255), Clamp((g + m) * 255), Clamp((b + m) * 255));
        }

        public static void RgbToHsv(Color c, out float h, out float s, out float v)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b));
            float min = Math.Min(r, Math.Min(g, b));
            float d = max - min;
            h = 0;
            if (d > 0)
            {
                if (max == r) h = 60 * (((g - b) / d) % 6);
                else if (max == g) h = 60 * ((b - r) / d + 2);
                else h = 60 * ((r - g) / d + 4);
            }
            if (h < 0) h += 360;
            s = max == 0 ? 0 : d / max;
            v = max;
        }

        private static int Clamp(float x) { return Math.Max(0, Math.Min(255, (int)Math.Round(x))); }

        // ---------- Outils d'interface ----------

        private static Label NewLabel(string text, Font font, Color fore, Color back, Point location)
        {
            return new Label { Text = text, Font = font, ForeColor = fore, BackColor = back, AutoSize = true, Location = location, UseMnemonic = false };
        }

        // Champ de saisie arrondi : un TextBox sans bordure posé dans un panneau arrondi
        private RoundedPanel NewField(Rectangle bounds, out TextBox box, int maxLength)
        {
            RoundedPanel panel = new RoundedPanel { Radius = 8, FillColor = Theme.Btn, BorderColor = Theme.Border, BackColor = Theme.Bg, Bounds = bounds };
            TextBox t = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Btn,
                ForeColor = Theme.Text,
                Font = Theme.UiFont(10.5F),
                MaxLength = maxLength
            };
            panel.Controls.Add(t);
            panel.Layout += (s, e) =>
            {
                int h = t.PreferredHeight;
                t.Bounds = new Rectangle(Theme.S(10), (panel.Height - h) / 2, panel.Width - Theme.S(20), h);
            };
            t.Enter += (s, e) => { panel.BorderColor = Theme.Accent; panel.Invalidate(); t.SelectAll(); };
            t.Leave += (s, e) => { panel.BorderColor = Theme.Border; panel.Invalidate(); };
            panel.Click += (s, e) => t.Focus();
            box = t;
            return panel;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(Handle, !Theme.Light, Theme.Bg, Theme.Text);
        }

        // =====================================================================
        // Carré saturation (horizontal) / luminosité (vertical) pour une teinte
        // =====================================================================
        private class SvBox : Control
        {
            public event EventHandler ValueChanged;
            public float Sat { get; private set; }
            public float Val { get; private set; }
            private float hue = -1;
            private Bitmap gradient;
            private bool dragging;

            public float Hue
            {
                get { return hue; }
                set
                {
                    if (Math.Abs(value - hue) < 0.01f && gradient != null) return;
                    hue = value;
                    RebuildGradient();
                    Invalidate();
                }
            }

            public SvBox()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                Cursor = Cursors.Cross;
            }

            public void SetSv(float s, float v) { Sat = s; Val = v; Invalidate(); }

            // Dessine le dégradé pixel par pixel dans une image (LockBits = accès direct à la mémoire de l'image, beaucoup plus rapide que SetPixel)
            private void RebuildGradient()
            {
                if (Width <= 0 || Height <= 0) return;
                if (gradient != null) gradient.Dispose();
                int w = Width, h = Height;
                gradient = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                BitmapData data = gradient.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                int[] row = new int[w];
                for (int y = 0; y < h; y++)
                {
                    float v = 1f - (float)y / (h - 1);
                    for (int x = 0; x < w; x++)
                        row[x] = HsvToRgb(hue, (float)x / (w - 1), v).ToArgb();
                    Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, w);
                }
                gradient.UnlockBits(data);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                if (hue >= 0) RebuildGradient();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = Theme.RoundedRect(r, Theme.S(12)))
                {
                    if (gradient != null)
                    {
                        g.SetClip(path);
                        g.DrawImageUnscaled(gradient, 0, 0);
                        g.ResetClip();
                    }
                    using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, path);
                }

                // Poignée : rond blanc avec contour sombre, rempli de la couleur actuelle
                int cx = (int)Math.Round(Sat * (Width - 1));
                int cy = (int)Math.Round((1 - Val) * (Height - 1));
                int rad = Theme.S(9);
                Rectangle knob = new Rectangle(cx - rad, cy - rad, rad * 2, rad * 2);
                using (SolidBrush b = new SolidBrush(HsvToRgb(hue, Sat, Val))) g.FillEllipse(b, knob);
                using (Pen outer = new Pen(Color.FromArgb(120, 0, 0, 0), Theme.S(4))) g.DrawEllipse(outer, knob);
                using (Pen inner = new Pen(Color.White, Theme.S(2))) g.DrawEllipse(inner, knob);
            }

            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { dragging = true; Capture = true; Pick(e.Location); } base.OnMouseDown(e); }
            protected override void OnMouseMove(MouseEventArgs e) { if (dragging) Pick(e.Location); base.OnMouseMove(e); }
            protected override void OnMouseUp(MouseEventArgs e) { dragging = false; Capture = false; base.OnMouseUp(e); }

            private void Pick(Point p)
            {
                Sat = Math.Max(0, Math.Min(1, (float)p.X / (Width - 1)));
                Val = Math.Max(0, Math.Min(1, 1 - (float)p.Y / (Height - 1)));
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && gradient != null) gradient.Dispose();
                base.Dispose(disposing);
            }
        }

        // =====================================================================
        // Barre verticale des teintes (arc-en-ciel)
        // =====================================================================
        private class HueBar : Control
        {
            public event EventHandler ValueChanged;
            private float hue;
            private bool dragging;
            public float Hue { get { return hue; } set { hue = value; Invalidate(); } }

            public HueBar()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                Cursor = Cursors.Hand;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int inset = Theme.S(3);
                Rectangle r = new Rectangle(inset, 0, Width - 1 - 2 * inset, Height - 1);
                using (GraphicsPath path = Theme.RoundedRect(r, r.Width / 2))
                using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Color.Red, Color.Red, LinearGradientMode.Vertical))
                {
                    ColorBlend blend = new ColorBlend(7);
                    for (int i = 0; i < 7; i++)
                    {
                        blend.Colors[i] = HsvToRgb(i * 60f, 1, 1);
                        blend.Positions[i] = i / 6f;
                    }
                    brush.InterpolationColors = blend;
                    g.FillPath(brush, path);
                    using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, path);
                }

                // Poignée : pastille qui dépasse un peu de la barre
                int y = (int)Math.Round(hue / 360f * (Height - 1));
                int kh = Theme.S(10);
                Rectangle knob = new Rectangle(0, Math.Max(0, Math.Min(Height - 1 - kh, y - kh / 2)), Width - 1, kh);
                using (GraphicsPath kp = Theme.RoundedRect(knob, kh / 2))
                {
                    using (SolidBrush b = new SolidBrush(HsvToRgb(hue, 1, 1))) g.FillPath(b, kp);
                    using (Pen outer = new Pen(Color.FromArgb(120, 0, 0, 0), Theme.S(3))) g.DrawPath(outer, kp);
                    using (Pen inner = new Pen(Color.White, Theme.S(2))) g.DrawPath(inner, kp);
                }
            }

            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { dragging = true; Capture = true; Pick(e.Y); } base.OnMouseDown(e); }
            protected override void OnMouseMove(MouseEventArgs e) { if (dragging) Pick(e.Y); base.OnMouseMove(e); }
            protected override void OnMouseUp(MouseEventArgs e) { dragging = false; Capture = false; base.OnMouseUp(e); }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                hue = (hue + (e.Delta > 0 ? -2 : 2) + 360) % 360;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                base.OnMouseWheel(e);
            }

            private void Pick(int y)
            {
                hue = Math.Max(0, Math.Min(359.9f, (float)y / (Height - 1) * 360f));
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        // =====================================================================
        // Aperçu : ancienne couleur à gauche (cliquable pour revenir), nouvelle à droite
        // =====================================================================
        private class PreviewBox : Control
        {
            public event EventHandler BeforeClicked;
            private Color before, after;
            public Color Before { get { return before; } set { before = value; Invalidate(); } }
            public Color After { get { return after; } set { after = value; Invalidate(); } }

            public PreviewBox()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = Theme.RoundedRect(r, Theme.S(12)))
                {
                    g.SetClip(path);
                    int half = Width / 3; // l'ancienne couleur prend un tiers, la nouvelle deux tiers
                    using (SolidBrush b = new SolidBrush(before)) g.FillRectangle(b, 0, 0, half, Height);
                    using (SolidBrush b = new SolidBrush(after)) g.FillRectangle(b, half, 0, Width - half, Height);
                    g.ResetClip();
                    using (Pen p = new Pen(Theme.Border)) g.DrawPath(p, path);
                }
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                Cursor = e.X < Width / 3 ? Cursors.Hand : Cursors.Default;
                base.OnMouseMove(e);
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                if (e.X < Width / 3 && BeforeClicked != null) BeforeClicked(this, EventArgs.Empty);
                base.OnMouseClick(e);
            }
        }
    }
}
