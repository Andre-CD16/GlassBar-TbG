using GlassBar.Shared;
using client.Classes;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace client.Forms
{
    // Fenêtre "Apparence" : couleur de l'application (+ favoris), forme des icônes et logo.
    // Le logo et toutes les icônes de groupe dessinées par le programme suivent ces choix.
    public class frmAppearance : Form
    {
        // Couleurs proposées
        private static readonly string[] Palette = { "#8B7CFF", "#4F8DF7", "#2EC4D6", "#3FB27F", "#F08A3C", "#E05C9A" };
        private static readonly string[] Shapes = { "folder", "square", "circle", "none" };
        private static readonly int[] AutoCloseChoices = { 0, 3, 5, 10 };

        // Choix en cours (enregistrés seulement avec le bouton "Enregistrer")
        private string color;
        private string shape;
        private string logoPath;
        private int autoClose;
        private readonly List<string> favorites;

        private readonly List<ColorSwatch> paletteSwatches = new List<ColorSwatch>();
        private ColorSwatch rainbow;
        private FlowLayoutPanel favoritesPanel;
        private ModernButton btnAddFavorite;
        private readonly List<ChipButton> shapeChips = new List<ChipButton>();
        private readonly List<ChipButton> autoCloseChips = new List<ChipButton>();
        private Label lblAutoClose, lblAutoCloseHint;
        private PictureBox logoPreview;
        private ModernButton btnDefaultLogo;
        private readonly List<PictureBox> previews = new List<PictureBox>();
        private RoundedPanel colorCard, shapeCard, previewCard;
        private Label lblTitle, lblSubtitle, lblFavorites;
        private ModernButton btnImportLogo, btnSave, btnCancel;

        public frmAppearance()
        {
            color = Normalize(Settings.settingInfo.accentColor) ?? Palette[0];
            shape = Settings.settingInfo.iconShape ?? "folder";
            logoPath = Settings.settingInfo.customLogoPath ?? "";
            favorites = new List<string>(Settings.settingInfo.favoriteColors ?? new List<string>());
            autoClose = Settings.settingInfo.autoCloseSeconds;

            Text = Lang.T("appearance.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            Font = Theme.UiFont(9.75F);
            try { Icon = IconLibrary.ToIcon(IconLibrary.CurrentAppLogo(64)); } catch { }

            int pad = Theme.S(28);

            lblTitle = NewLabel(Lang.T("appearance.title"), Theme.UiFontSemibold(16F), Theme.Text, Theme.Bg, new Point(pad - Theme.S(2), pad - Theme.S(6)));
            lblSubtitle = NewLabel(Lang.T("appearance.subtitle"), Theme.UiFont(9.75F), Theme.Sub, Theme.Bg, new Point(pad, pad + Theme.S(28)));
            Controls.Add(lblTitle);
            Controls.Add(lblSubtitle);

            // ---------- Couleur de l'application ----------
            colorCard = NewCard(Rectangle.Empty);
            colorCard.Controls.Add(NewLabel(Lang.T("appearance.color"), Theme.UiFontSemibold(10.5F), Theme.Text, Theme.Card, new Point(Theme.S(18), Theme.S(14))));

            int x = Theme.S(16);
            foreach (string hex in Palette)
            {
                ColorSwatch sw = new ColorSwatch { Swatch = ColorTranslator.FromHtml(hex), Bounds = new Rectangle(x, Theme.S(46), Theme.S(44), Theme.S(44)), ParentColor = Theme.Card, AccessibleName = hex };
                string chosen = hex;
                sw.Click += (s, e) => { color = chosen; RefreshAll(); };
                colorCard.Controls.Add(sw);
                paletteSwatches.Add(sw);
                x += Theme.S(52);
            }
            rainbow = new ColorSwatch { Rainbow = true, Bounds = new Rectangle(x, Theme.S(46), Theme.S(44), Theme.S(44)), ParentColor = Theme.Card, AccessibleName = Lang.T("appearance.custom") };
            rainbow.Click += (s, e) => PickCustomColor();
            colorCard.Controls.Add(rainbow);
            new ToolTip().SetToolTip(rainbow, Lang.T("appearance.custom"));

            btnAddFavorite = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("appearance.addFavorite"), Font = Theme.UiFont(9.5F) };
            btnAddFavorite.Size = new Size(btnAddFavorite.IdealWidth(), Theme.S(32));
            btnAddFavorite.Click += (s, e) =>
            {
                if (!favorites.Contains(color)) favorites.Add(color);
                RefreshAll();
            };
            colorCard.Controls.Add(btnAddFavorite);

            lblFavorites = NewLabel(Lang.T("appearance.favorites"), Theme.UiFont(9F), Theme.Sub, Theme.Card, new Point(Theme.S(18), Theme.S(106)));
            colorCard.Controls.Add(lblFavorites);
            // Les favoris passent à la ligne quand il y en a beaucoup ; la carte s'agrandit avec eux
            favoritesPanel = new FlowLayoutPanel
            {
                Location = new Point(Theme.S(16), Theme.S(128)),
                BackColor = Theme.Card,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            colorCard.Controls.Add(favoritesPanel);
            Controls.Add(colorCard);

            // ---------- Forme des icônes ----------
            shapeCard = NewCard(Rectangle.Empty);
            shapeCard.Controls.Add(NewLabel(Lang.T("appearance.shape"), Theme.UiFontSemibold(10.5F), Theme.Text, Theme.Card, new Point(Theme.S(18), Theme.S(14))));
            foreach (string sh in Shapes)
            {
                ChipButton chip = new ChipButton { Text = Lang.T("appearance.shape." + sh), Font = Theme.UiFont(9.75F), ParentColor = Theme.Card, Tag = sh };
                chip.Size = new Size(chip.IdealWidth(), Theme.S(36));
                string chosen = sh;
                chip.Click += (s, e) => { shape = chosen; RefreshAll(); };
                shapeCard.Controls.Add(chip);
                shapeChips.Add(chip);
            }

            // Fermeture automatique d'un groupe ouvert sans le vouloir
            lblAutoClose = NewLabel(Lang.T("appearance.autoClose"), Theme.UiFontSemibold(10.5F), Theme.Text, Theme.Card, Point.Empty);
            lblAutoCloseHint = NewLabel(Lang.T("appearance.autoCloseHint"), Theme.UiFont(9F), Theme.Sub, Theme.Card, Point.Empty);
            shapeCard.Controls.Add(lblAutoClose);
            shapeCard.Controls.Add(lblAutoCloseHint);
            foreach (int sec in AutoCloseChoices)
            {
                string text = sec == 0 ? Lang.T("appearance.autoClose.off") : Lang.T("appearance.autoClose.seconds", sec);
                ChipButton chip = new ChipButton { Text = text, Font = Theme.UiFont(9.75F), ParentColor = Theme.Card, Tag = sec };
                chip.Size = new Size(chip.IdealWidth(), Theme.S(36));
                int chosen = sec;
                chip.Click += (s, e) => { autoClose = chosen; RefreshAll(); };
                shapeCard.Controls.Add(chip);
                autoCloseChips.Add(chip);
            }
            Controls.Add(shapeCard);

            // ---------- Aperçu + logo ----------
            previewCard = NewCard(Rectangle.Empty);
            previewCard.Controls.Add(NewLabel(Lang.T("appearance.preview"), Theme.UiFontSemibold(10.5F), Theme.Text, Theme.Card, new Point(Theme.S(18), Theme.S(14))));

            logoPreview = new PictureBox { Bounds = new Rectangle(Theme.S(18), Theme.S(48), Theme.S(56), Theme.S(56)), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Card };
            previewCard.Controls.Add(logoPreview);
            previewCard.Controls.Add(NewLabel(AppInfo.Name, Theme.UiFontSemibold(11F), Theme.Text, Theme.Card, new Point(Theme.S(86), Theme.S(54))));
            previewCard.Controls.Add(NewLabel(Lang.T("appearance.logo"), Theme.UiFont(9F), Theme.Sub, Theme.Card, new Point(Theme.S(87), Theme.S(78))));

            btnImportLogo = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("appearance.importLogo"), Font = Theme.UiFont(9.5F) };
            btnImportLogo.Size = new Size(btnImportLogo.IdealWidth(), Theme.S(32));
            btnImportLogo.Click += (s, e) => ImportLogo();
            previewCard.Controls.Add(btnImportLogo);

            btnDefaultLogo = new ModernButton { Style = ModernButton.Kind.Subtle, Text = Lang.T("appearance.defaultLogo"), Font = Theme.UiFont(9.5F) };
            btnDefaultLogo.Size = new Size(btnDefaultLogo.IdealWidth(), Theme.S(32));
            btnDefaultLogo.Click += (s, e) => { logoPath = ""; RefreshAll(); };
            previewCard.Controls.Add(btnDefaultLogo);

            string[] sample = { "games", "launchers", "web", "computer", "music", "video", "photo", "code", "documents", "downloads" };
            foreach (string id in sample)
            {
                PictureBox pb = new PictureBox { Size = new Size(Theme.S(48), Theme.S(48)), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Card, Tag = id };
                previewCard.Controls.Add(pb);
                previews.Add(pb);
            }
            Controls.Add(previewCard);

            // ---------- Boutons ----------
            btnSave = new ModernButton { Style = ModernButton.Kind.Primary, Text = Lang.T("group.save"), Font = Theme.UiFontSemibold(10.5F) };
            btnSave.Size = new Size(btnSave.IdealWidth(), Theme.S(40));
            btnSave.Click += (s, e) => Save();
            btnCancel = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("common.cancel"), Font = Theme.UiFont(10.5F), DialogResult = DialogResult.Cancel };
            btnCancel.Size = new Size(btnCancel.IdealWidth(), Theme.S(40));
            Controls.Add(btnSave);
            Controls.Add(btnCancel);
            CancelButton = btnCancel;

            RefreshAll();
        }

        // Mise en page en paysage : [ Couleur | Forme ] puis [ Aperçu ] sur toute la largeur
        private void LayoutWindow()
        {
            int pad = Theme.S(28);
            int width = Theme.S(1000);
            int inner = width - 2 * pad;
            int gap = Theme.S(16);
            int colorW = Theme.S(560);
            int shapeW = inner - colorW - gap;
            int top = pad + Theme.S(64);

            // Carte couleur
            btnAddFavorite.Location = new Point(colorW - Theme.S(18) - btnAddFavorite.Width, Theme.S(10));
            favoritesPanel.MaximumSize = new Size(colorW - Theme.S(32), 0);
            favoritesPanel.PerformLayout();
            int colorH = favoritesPanel.Bottom + Theme.S(16);

            // Carte forme : les pastilles passent à la ligne si besoin
            int cx = Theme.S(16), cy = Theme.S(50);
            foreach (ChipButton chip in shapeChips)
            {
                if (cx + chip.Width > shapeW - Theme.S(16)) { cx = Theme.S(16); cy += chip.Height + Theme.S(8); }
                chip.Location = new Point(cx, cy);
                cx += chip.Width + Theme.S(8);
            }
            // Section fermeture automatique, sous les formes
            int ay = cy + Theme.S(36) + Theme.S(20);
            lblAutoClose.Location = new Point(Theme.S(18), ay);
            lblAutoCloseHint.MaximumSize = new Size(shapeW - Theme.S(36), 0);
            lblAutoCloseHint.Location = new Point(Theme.S(18), ay + Theme.S(24));
            cx = Theme.S(16); cy = lblAutoCloseHint.Bottom + Theme.S(10);
            foreach (ChipButton chip in autoCloseChips)
            {
                if (cx + chip.Width > shapeW - Theme.S(16)) { cx = Theme.S(16); cy += chip.Height + Theme.S(8); }
                chip.Location = new Point(cx, cy);
                cx += chip.Width + Theme.S(8);
            }
            int shapeH = cy + Theme.S(36) + Theme.S(18);

            int rowH = Math.Max(colorH, shapeH);
            colorCard.Bounds = new Rectangle(pad, top, colorW, rowH);
            shapeCard.Bounds = new Rectangle(pad + colorW + gap, top, shapeW, rowH);

            // Carte aperçu
            int py = top + rowH + gap;
            btnImportLogo.Location = new Point(inner - Theme.S(18) - btnImportLogo.Width, Theme.S(52));
            btnDefaultLogo.Location = new Point(btnImportLogo.Left - Theme.S(8) - btnDefaultLogo.Width, Theme.S(52));
            int x = Theme.S(18);
            foreach (PictureBox pb in previews)
            {
                pb.Location = new Point(x, Theme.S(120));
                x += Theme.S(58);
            }
            previewCard.Bounds = new Rectangle(pad, py, inner, Theme.S(120) + Theme.S(48) + Theme.S(18));

            int by = previewCard.Bottom + Theme.S(20);
            btnSave.Location = new Point(pad + inner - btnSave.Width, by);
            btnCancel.Location = new Point(btnSave.Left - Theme.S(10) - btnCancel.Width, by);
            ClientSize = new Size(width, btnSave.Bottom + pad);

            colorCard.Invalidate();
            shapeCard.Invalidate();
        }

        // Met à jour l'affichage selon les choix en cours
        private void RefreshAll()
        {
            Color current = ColorTranslator.FromHtml(color);
            bool isPalette = false;
            for (int i = 0; i < Palette.Length; i++)
            {
                bool on = string.Equals(Palette[i], color, StringComparison.OrdinalIgnoreCase);
                paletteSwatches[i].Selected = on;
                isPalette |= on;
            }
            rainbow.Selected = !isPalette && !favorites.Contains(color);
            btnAddFavorite.Visible = !isPalette && !favorites.Contains(color);

            // Favoris (clic : choisir ; clic droit : retirer)
            favoritesPanel.Controls.Clear();
            foreach (string fav in favorites)
            {
                ColorSwatch sw = new ColorSwatch
                {
                    Swatch = ColorTranslator.FromHtml(fav),
                    Size = new Size(Theme.S(34), Theme.S(34)),
                    Margin = new Padding(0, 0, Theme.S(6), Theme.S(6)),
                    ParentColor = Theme.Card,
                    Selected = string.Equals(fav, color, StringComparison.OrdinalIgnoreCase),
                    AccessibleName = fav
                };
                string chosen = fav;
                sw.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right) favorites.Remove(chosen);
                    else color = chosen;
                    RefreshAll();
                };
                new ToolTip().SetToolTip(sw, fav + "  —  " + Lang.T("appearance.removeFavorite"));
                favoritesPanel.Controls.Add(sw);
            }
            if (favorites.Count == 0)
            {
                favoritesPanel.Controls.Add(new Label { Text = Lang.T("appearance.noFavorite"), AutoSize = true, ForeColor = Theme.Sub, BackColor = Theme.Card, Font = Theme.UiFont(9F), Margin = new Padding(0, Theme.S(9), 0, 0) });
            }

            foreach (ChipButton chip in shapeChips) chip.Selected = (string)chip.Tag == shape;
            foreach (ChipButton chip in autoCloseChips) chip.Selected = (int)chip.Tag == autoClose;

            // Logo : image importée, sinon logo dessiné dans la couleur choisie
            Image logo = null;
            if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
            {
                try { logo = frmGroup.BitmapFromFile(logoPath); } catch { logo = null; }
            }
            if (logo == null) logo = IconLibrary.RenderAppLogo(current, Theme.S(56));
            logoPreview.Image = logo;
            btnDefaultLogo.Visible = !string.IsNullOrEmpty(logoPath);

            foreach (PictureBox pb in previews)
                pb.Image = IconLibrary.RenderGroupIcon((string)pb.Tag, current, shape, Theme.S(48));

            LayoutWindow();
        }

        private void PickCustomColor()
        {
            using (ColorDialog dialog = new ColorDialog { FullOpen = true, Color = ColorTranslator.FromHtml(color) })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    color = "#" + dialog.Color.R.ToString("X2") + dialog.Color.G.ToString("X2") + dialog.Color.B.ToString("X2");
                    RefreshAll();
                }
            }
        }

        private void ImportLogo()
        {
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Title = Lang.T("appearance.importLogo"),
                Filter = "Images (*.png, *.jpg, *.ico)|*.png;*.jpg;*.jpeg;*.ico",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    // On garde une copie du logo dans le dossier de l'application (le fichier d'origine peut être déplacé)
                    string folder = Path.GetDirectoryName(Settings.settingsPath);
                    string target = Path.Combine(folder, "CustomLogo" + Path.GetExtension(dialog.FileName).ToLower());
                    File.Copy(dialog.FileName, target, true);
                    logoPath = target;
                }
                catch
                {
                    logoPath = dialog.FileName;
                }
                RefreshAll();
            }
        }

        private void Save()
        {
            Settings.settingInfo.accentColor = color;
            Settings.settingInfo.iconShape = shape;
            Settings.settingInfo.favoriteColors = new List<string>(favorites);
            Settings.settingInfo.customLogoPath = logoPath;
            Settings.settingInfo.autoCloseSeconds = autoClose;
            Settings.writeXML();
            DialogResult = DialogResult.OK;
            Close();
        }

        // ---------- Outils ----------

        private static string Normalize(string hex)
        {
            try
            {
                Color c = ColorTranslator.FromHtml(hex);
                return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            }
            catch { return null; }
        }

        private static Label NewLabel(string text, Font font, Color fore, Color back, Point location)
        {
            return new Label { Text = text, Font = font, ForeColor = fore, BackColor = back, AutoSize = true, Location = location, UseMnemonic = false };
        }

        private static RoundedPanel NewCard(Rectangle bounds)
        {
            return new RoundedPanel { Radius = 12, FillColor = Theme.Card, BorderColor = Theme.Border, BackColor = Theme.Bg, Bounds = bounds };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(Handle, !Theme.Light, Theme.Bg, Theme.Text);
        }
    }
}
