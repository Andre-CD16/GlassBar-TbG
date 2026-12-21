using GlassBar.Shared;
using client.Classes;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace client.Forms
{
    // Fenêtre de choix de l'icône d'un groupe : les 18 symboles (dans la couleur et la forme de l'application)
    // ou l'import d'une image personnelle.
    public class frmIconPicker : Form
    {
        // Résultat : un symbole choisi, ou une demande d'import d'image
        public string SelectedGlyph { get; private set; }
        public bool ImportRequested { get; private set; }

        public frmIconPicker()
        {
            Text = Lang.T("picker.title");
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
            int columns = 6;
            int tileW = Theme.S(104), tileH = Theme.S(108);

            Label title = new Label
            {
                Text = Lang.T("picker.title"),
                Font = Theme.UiFontSemibold(14F),
                ForeColor = Theme.Text,
                BackColor = Theme.Bg,
                AutoSize = true,
                Location = new Point(pad - Theme.S(2), pad - Theme.S(4))
            };
            Label hint = new Label
            {
                Text = Lang.T("picker.hint"),
                Font = Theme.UiFont(9.75F),
                ForeColor = Theme.Sub,
                BackColor = Theme.Bg,
                AutoSize = true,
                Location = new Point(pad, pad + Theme.S(30))
            };
            Controls.Add(title);
            Controls.Add(hint);

            FlowLayoutPanel grid = new FlowLayoutPanel
            {
                Location = new Point(pad - Theme.S(4), pad + Theme.S(62)),
                Width = columns * (tileW + Theme.S(4)) + Theme.S(4),
                BackColor = Theme.Bg,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MaximumSize = new Size(columns * (tileW + Theme.S(4)) + Theme.S(4), 0)
            };

            string shape = Settings.settingInfo.iconShape;
            foreach (IconLibrary.Glyph glyph in IconLibrary.Glyphs)
            {
                IconTile tile = new IconTile
                {
                    Size = new Size(tileW, tileH),
                    Margin = new Padding(Theme.S(2)),
                    Caption = glyph.Name,
                    Font = Theme.UiFont(9F),
                    Picture = IconLibrary.RenderGroupIcon(glyph.Id, Theme.AccentRaw, shape, Theme.S(64)),
                    AccessibleName = glyph.Name
                };
                string id = glyph.Id;
                tile.Click += (s, e) => { SelectedGlyph = id; DialogResult = DialogResult.OK; Close(); };
                grid.Controls.Add(tile);
            }

            IconTile import = new IconTile
            {
                Size = new Size(tileW, tileH),
                Margin = new Padding(Theme.S(2)),
                Caption = Lang.T("picker.import"),
                Font = Theme.UiFont(9F),
                Dashed = true,
                Picture = IconLibrary.RenderUiGlyph(IconLibrary.UiUpload, Theme.Sub, Theme.S(28)),
                AccessibleName = Lang.T("picker.import")
            };
            import.Click += (s, e) => { ImportRequested = true; DialogResult = DialogResult.OK; Close(); };
            grid.Controls.Add(import);
            Controls.Add(grid);

            ModernButton cancel = new ModernButton
            {
                Style = ModernButton.Kind.Outline,
                Text = Lang.T("common.cancel"),
                Font = Theme.UiFont(10F),
                DialogResult = DialogResult.Cancel
            };
            cancel.Size = new Size(cancel.IdealWidth(), Theme.S(38));
            Controls.Add(cancel);
            CancelButton = cancel;

            // Taille de la fenêtre selon la grille
            grid.PerformLayout();
            int width = grid.Right + pad - Theme.S(4);
            cancel.Location = new Point(width - pad - cancel.Width, grid.Bottom + Theme.S(16));
            ClientSize = new Size(width, cancel.Bottom + pad);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(Handle, !Theme.Light, Theme.Bg, Theme.Text);
        }
    }
}
