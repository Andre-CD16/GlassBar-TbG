using GlassBar.Shared;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using client.Classes;
using client.Forms;
using System.IO;
using System.Text.RegularExpressions;

namespace client.User_controls
{
    // Carte d'un groupe dans la fenêtre principale :
    // icône du groupe, nom, nombre de raccourcis, boutons "Ouvrir le dossier" et "Modifier",
    // puis les icônes des raccourcis.
    public partial class ucCategoryPanel : UserControl
    {
        public Category Category;
        public frmClient Client;

        private RoundedPanel iconBox;
        private Label lblMeta;
        private ModernButton btnOpenFolder;
        private ModernButton btnEdit;
        private bool hover;

        public ucCategoryPanel(frmClient client, Category category)
        {
            InitializeComponent();
            this.AutoScaleMode = AutoScaleMode.None; // Les tailles sont calculées par Theme.S()
            Client = client;
            Category = category;

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.AutoSize = false;
            this.BackColor = Theme.Bg;
            this.Margin = new Padding(0, 0, 0, Theme.S(12));
            this.Cursor = Cursors.Default;

            // Ancien bouton "Edit group" remplacé par les nouveaux boutons
            cmdDelete.Visible = false;

            // Icône du groupe dans un carré arrondi
            iconBox = new RoundedPanel { Radius = 10, FillColor = Theme.AccentSoft, BackColor = Theme.Card };
            iconBox.Size = new Size(Theme.S(44), Theme.S(44));
            iconBox.Location = new Point(Theme.S(20), Theme.S(18));
            picGroupIcon.Parent = iconBox;
            picGroupIcon.BackColor = Theme.AccentSoft;
            picGroupIcon.BackgroundImage = Category.LoadIconImage();
            picGroupIcon.BackgroundImageLayout = ImageLayout.Zoom;
            picGroupIcon.Size = new Size(Theme.S(28), Theme.S(28));
            picGroupIcon.Location = new Point(Theme.S(8), Theme.S(8));
            this.Controls.Add(iconBox);

            // Nom du groupe
            lblTitle.Text = Regex.Replace(category.Name, @"(_)+", " ");
            lblTitle.Font = Theme.UiFontSemibold(12F);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.BackColor = Theme.Card;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(Theme.S(78), Theme.S(18));

            // Nombre de raccourcis + style d'affichage
            lblMeta = new Label
            {
                AutoSize = true,
                Font = Theme.UiFont(9F),
                ForeColor = Theme.Sub,
                BackColor = Theme.Card,
                Text = MetaText(),
                Location = new Point(Theme.S(79), Theme.S(43))
            };
            this.Controls.Add(lblMeta);

            // Boutons
            btnOpenFolder = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("panel.addDesktop"), Font = Theme.UiFont(9.75F) };
            btnOpenFolder.Click += AddToDesktop;
            btnEdit = new ModernButton { Style = ModernButton.Kind.Subtle, Text = Lang.T("panel.editGroup"), Font = Theme.UiFontSemibold(9.75F) };
            btnEdit.Click += cmdDelete_Click;
            foreach (ModernButton b in new[] { btnOpenFolder, btnEdit })
            {
                b.ParentColor = Theme.Card; // les coins arrondis prennent la couleur de la carte
                b.Size = new Size(b.IdealWidth(), Theme.S(34));
                this.Controls.Add(b);
            }

            // Icônes des raccourcis
            pnlShortcuts.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            pnlShortcuts.AutoSize = true;
            pnlShortcuts.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlShortcuts.WrapContents = true;
            pnlShortcuts.BackColor = Theme.Card;
            pnlShortcuts.Location = new Point(Theme.S(78), Theme.S(74));
            pnlShortcuts.Padding = Padding.Empty;
            pnlShortcuts.Margin = Padding.Empty;

            if (!Directory.Exists(Path.Combine(Paths.ConfigPath, category.Name, "Icons")))
            {
                category.cacheIcons();
            }

            foreach (ProgramShortcut psc in Category.ShortcutList)
            {
                CreateShortcut(psc);
            }

            // Le survol de n'importe quelle partie de la carte l'éclaire légèrement
            foreach (Control c in new Control[] { this, iconBox, picGroupIcon, lblTitle, lblMeta, pnlShortcuts })
            {
                c.MouseEnter += (s, e) => SetHover(true);
                c.MouseLeave += (s, e) => SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            }

            this.Width = Theme.S(900);
            LayoutCard();
        }

        // "7 raccourcis · Thème Windows"
        private string MetaText()
        {
            int count = Category.ShortcutList.Count;
            string shortcuts = count == 1 ? Lang.T("panel.shortcut1") : Lang.T("panel.shortcuts", count);

            string style;
            string color = (Category.ColorString ?? "").ToUpperInvariant();
            if (color == "THEME") style = Lang.T("group.colorTheme");
            else if (color == "SYS") style = Lang.T("group.colorSystem");
            else if (color == "#1F1F1F") style = Lang.T("group.colorDark");
            else if (color == "#E6E6E6") style = Lang.T("group.colorLight");
            else style = Lang.T("group.colorCustom");

            return shortcuts + "  ·  " + style;
        }

        private void CreateShortcut(ProgramShortcut programShortcut)
        {
            int size = Theme.S(28);
            this.shortcutPanel = new PictureBox
            {
                BackColor = Theme.Card,
                Size = new Size(size, size),
                Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)),
                BackgroundImageLayout = ImageLayout.Stretch,
                TabStop = false
            };

            // Le fichier existe toujours ? On affiche son icône (en HD)
            if (File.Exists(programShortcut.FilePath) || Directory.Exists(programShortcut.FilePath) || programShortcut.isWindowsApp)
            {
                this.shortcutPanel.BackgroundImage = ImageFunctions.ResizeImage(Category.loadImageCache(programShortcut), size, size);
            }
            else
            {
                this.shortcutPanel.BackgroundImage = global::client.Properties.Resources.Error;
                ToolTip tt = new ToolTip { InitialDelay = 0, ShowAlways = true };
                tt.SetToolTip(this.shortcutPanel, Lang.T("panel.programMissing"));
            }

            this.shortcutPanel.MouseEnter += (s, e) => SetHover(true);
            this.pnlShortcuts.Controls.Add(this.shortcutPanel);
        }

        // Place les éléments selon la largeur de la carte et calcule sa hauteur
        public void LayoutCard()
        {
            int pad = Theme.S(20);
            btnEdit.Location = new Point(Width - pad - btnEdit.Width, Theme.S(23));
            btnOpenFolder.Location = new Point(btnEdit.Left - Theme.S(10) - btnOpenFolder.Width, Theme.S(23));

            int shortcutsWidth = Math.Max(Theme.S(100), Width - pnlShortcuts.Left - pad);
            pnlShortcuts.MaximumSize = new Size(shortcutsWidth, 0);
            pnlShortcuts.MinimumSize = new Size(shortcutsWidth, 0);
            pnlShortcuts.PerformLayout();

            int contentBottom = Category.ShortcutList.Count > 0 ? pnlShortcuts.Bottom : Theme.S(66);
            this.Height = contentBottom + Theme.S(10);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (btnEdit != null) LayoutCard();
        }

        private void SetHover(bool value)
        {
            if (hover == value) return;
            hover = value;
            Invalidate();
        }

        // Dessin de la carte : fond arrondi et bordure (plus visible au survol)
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, Theme.S(12)))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) e.Graphics.FillPath(b, path);
                using (Pen p = new Pen(hover ? Theme.BorderHover : Theme.Border)) e.Graphics.DrawPath(p, path);
            }
        }

        private void ucNewCategory_Load(object sender, EventArgs e)
        {
            LayoutCard();
        }

        // Chemin du raccourci du groupe ; on le recrée s'il a disparu (ancienne version, renommage...)
        private string EnsureGroupShortcut()
        {
            string filePath = Path.Combine(Paths.ShortcutsPath, Regex.Replace(Category.Name, @"_+", " ") + ".lnk");
            if (!File.Exists(filePath))
            {
                Directory.CreateDirectory(Paths.ShortcutsPath);
                Category.RecreateShortcut();
            }
            return filePath;
        }

        // Ouvre le dossier des raccourcis en sélectionnant celui du groupe (clic sur la carte)
        public void OpenFolder(object sender, EventArgs e)
        {
            try
            {
                string filePath = EnsureGroupShortcut();
                System.Diagnostics.Process.Start("explorer.exe", string.Format("/select,\"{0}\"", @filePath));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("panel.desktopError", ex.Message), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Copie le raccourci du groupe sur le bureau : il ne reste qu'à faire clic droit > Épingler à la barre des tâches
        // (Windows ne permet pas à un programme d'épingler lui-même, c'est volontaire)
        private void AddToDesktop(object sender, EventArgs e)
        {
            try
            {
                string source = EnsureGroupShortcut();
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string target = Path.Combine(desktop, Path.GetFileName(source));
                File.Copy(source, target, true);
                MessageBox.Show(Lang.T("panel.desktopDone", Path.GetFileNameWithoutExtension(source)), AppInfo.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("panel.desktopError", ex.Message), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void cmdDelete_Click(object sender, EventArgs e)
        {
            if (!Client.editOpened)
            {
                frmGroup editGroup = new frmGroup(Client, Category);
                editGroup.Show();
                editGroup.BringToFront();
                editGroup.FormClosed += new FormClosedEventHandler(frmGroup_Closed);
                Client.editOpened = true;
            }
        }

        public static Bitmap LoadBitmap(string path) // needed to access img without occupying read/write
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read))
            using (BinaryReader reader = new BinaryReader(stream))
            {
                var memoryStream = new MemoryStream(reader.ReadBytes((int)stream.Length));
                reader.Close();
                stream.Close();
                return new Bitmap(memoryStream);
            }
        }

        // Gestionnaires reliés dans le Designer (le survol est géré plus haut)
        private void lblTitle_MouseEnter(object sender, EventArgs e) { }
        private void lblTitle_MouseLeave(object sender, EventArgs e) { }

        public PictureBox shortcutPanel;

        private void frmGroup_Closed(object sender, FormClosedEventArgs e)
        {
            Client.editOpened = false;
        }
    }
}
