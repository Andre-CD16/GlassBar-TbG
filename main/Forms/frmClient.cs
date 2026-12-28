using GlassBar.Shared;
using ChinhDo.Transactions;
using client.Classes;
using client.User_controls;
using IWshRuntimeLibrary;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Transactions;
using System.Windows.Forms;
using Windows.Data.Json;
using System.Runtime.InteropServices;
using Kaitai;
using System.Security.Cryptography.X509Certificates;

namespace client.Forms
{
    public partial class frmClient : Form
    {
        private static readonly HttpClient client = new HttpClient();
        private List<Category> categoryList = new List<Category>();
        public bool editOpened = false;

        public frmClient(List<string> arguments)
        {
            System.Runtime.ProfileOptimization.StartProfile("frmClient.Profile");
            InitializeComponent();
            eDpi = Display(DpiType.Effective);
            ApplyLanguage();
            BuildModernLayout();
            Reload();

            currentVersion.Text = "v" + System.Reflection.Assembly.GetEntryAssembly().GetName().Version.ToString();

            // Vérification des mises à jour sur notre dépôt GitHub (en arrière-plan, sans bloquer la fenêtre)
            Shown += async (s, e) => await CheckForUpdateAsync();

            if (arguments.Count > 2 && arguments[1] == "editingGroupMode" && Directory.Exists(Path.Combine(Paths.ConfigPath, arguments[2])))
            {

                try
                {
                    frmGroup editGroup = new frmGroup(this, categoryList.Where(cat => cat.Name == arguments[2]).First());
                    editGroup.TopMost = true;
                    editGroup.Show();
                }
                catch { }
            }

            if (Settings.settingInfo.portableMode)
            {
                portabilityButton.Tag = "y";
                portabilityButton.Image = Properties.Resources.toggleOn;

                string[] files =
    Directory.GetFiles(Paths.ShortcutsPath, "*.lnk");

                foreach (string lnkPath in files)
                {
                    WindowsLnkFile lk = WindowsLnkFile.FromFile(lnkPath);
                    if (lk.RelPath == null || string.IsNullOrEmpty(lk.RelPath.Str) || lk.RelPath.Str != "..\\" + AppInfo.BackgroundName + ".exe")
                    {
                        changeAllShortcuts();
                        break;
                    }

                }
            }
            else
            {
                portabilityButton.Tag = "n";
                portabilityButton.Image = Properties.Resources.toggleOff;
            }
            
            if (Paths.justWritten)
            {
                changeAllShortcuts();
            }

            // Groupes importés depuis Taskbar Groups : on recrée leurs raccourcis et on explique comment les réépingler
            if (Migration.GroupsImported)
            {
                foreach (Category importedCategory in categoryList)
                {
                    try { importedCategory.RecreateShortcut(); } catch { }
                }

                MessageBox.Show(
                    Lang.T("migration.done", AppInfo.Name),
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);

                try { Process.Start("explorer.exe", "\"" + Paths.ShortcutsPath + "\""); } catch { }
            }
            //pnlExistingGroups.AutoScroll = true;
            //pnlExistingGroups.AutoSize = true;
            //flowLayoutPanel1.AutoScroll = true;
            Reset();
        }

        public static uint eDpi { get; set; } // Effective DPI

        public uint Display(DpiType type)
        {
            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            {
                screen.GetDpi(DpiType.Effective, out uint x, out _);
                eDpi = x;
                return (x);
            }
            return (eDpi);
        }
        public void Reload()
        {
            // Vide puis recharge la liste des groupes
            pnlGroups.SuspendLayout();
            foreach (Control old in pnlGroups.Controls.Cast<Control>().ToList()) if (old != lblEmpty) old.Dispose();
            pnlGroups.Controls.Clear();
            categoryList.Clear();

            List<String> subDirectories = new List<String>();

            using(IEnumerator<String> enumeratorDrectories = Directory.EnumerateDirectories(Paths.ConfigPath).GetEnumerator())
            {
                while (true)
                {
                    try
                    {
                        if (!enumeratorDrectories.MoveNext())
                            break;
                        subDirectories.Add(enumeratorDrectories.Current);
                        // processing
                    }
                    catch (Exception e)
                    {
                    }
                }
            }


            //string[] subDirectories = Directory.GetDirectories(Paths.ConfigPath);
            foreach (string dir in subDirectories)
            {
                try
                {
                    LoadCategory(Path.Combine(Paths.ConfigPath, dir));
                }
                catch (IOException ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
            // Aucun groupe : petit message d'accueil
            if (categoryList.Count == 0) pnlGroups.Controls.Add(lblEmpty);
            pnlGroups.ResumeLayout(true);

            /*
            if (pnlExistingGroups.HasChildren) // helper if no group is created
            {
                lblHelpTitle.Text = "Click on a group to add a taskbar shortcut";
                pnlHelp.Visible = true;
            }
            else // helper if groups are created
            {
                lblHelpTitle.Text = "Press on \"Add Taskbar group\" to get started";
                pnlHelp.Visible = false;
            }
            */
            //pnlBottomMain.Location = new Point(pnlBottomMain.Location.X, tableLayoutPanel1.Bottom + (int)(20 * eDpi / 96)); // spacing between existing groups and add new group btn

            Reset();
        }

        public void LoadCategory(string dir)
        {
            Category category = new Category(dir);
            categoryList.Add(category);

            ucCategoryPanel newCategory = new ucCategoryPanel(this, category);
            newCategory.Width = CardWidth();
            pnlGroups.Controls.Add(newCategory);
        }

        // Largeur d'une carte : toute la largeur disponible, moins la place de la barre de défilement
        private int CardWidth()
        {
            return Math.Max(Theme.S(400), pnlGroups.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - Theme.S(4));
        }

        public void Reset()
        {
            if(eDpi == 0)
            {
                eDpi = Display(DpiType.Effective);
            }
            if (pnlGroups == null) return;

            // Les cartes suivent la largeur de la fenêtre
            int width = CardWidth();
            pnlGroups.SuspendLayout();
            foreach (Control c in pnlGroups.Controls)
            {
                if (c is ucCategoryPanel) c.Width = width;
            }
            lblEmpty.MaximumSize = new Size(width, 0);
            pnlGroups.ResumeLayout(true);
        }

        private void cmdAddGroup_Click(object sender, EventArgs e)
        {
            frmGroup newGroup = new frmGroup(this);
            newGroup.Show();
            newGroup.BringToFront();
        }

        private void pnlAddGroup_MouseLeave(object sender, EventArgs e)
        {
            pnlAddGroup.BackColor = Color.FromArgb(3, 3, 3);
        }

        private void pnlAddGroup_MouseEnter(object sender, EventArgs e)
        {
            pnlAddGroup.BackColor = Color.FromArgb(31, 31, 31);
        }

        public void EnterControl(object sender, EventArgs e, Control control)
        {
            control.BackColor = Color.FromArgb(31, 31, 31);
        }
        public void LeaveControl(object sender, EventArgs e, Control control)
        {
            control.BackColor = Color.FromArgb(3, 3, 3);
        }

        // Demande à GitHub le numéro de la dernière release (ex. "v1.1.0"), ou null si impossible
        private static async Task<string> getVersionData()
        {
            try
            {
                // GitHub exige TLS 1.2 ; on l'active au cas où Windows ne le propose pas par défaut
                System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
                using (HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) })
                {
                    client.DefaultRequestHeaders.Add("User-Agent", AppInfo.Name); // GitHub refuse les requêtes sans User-Agent
                    var res = await client.GetAsync(AppInfo.LatestReleaseApi);
                    if (!res.IsSuccessStatusCode) return null; // 404 = aucune release publiée pour l'instant
                    string responseBody = await res.Content.ReadAsStringAsync();
                    JsonObject release = JsonObject.Parse(responseBody);
                    return release["tag_name"].GetString();
                }
            }
            catch { return null; } // pas d'Internet, GitHub indisponible… on ne dérange pas l'utilisateur
        }

        // Transforme "v1.2.3" en Version 1.2.3
        private static Version ParseTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            string clean = tag.Trim().TrimStart('v', 'V');
            int dash = clean.IndexOf('-');
            if (dash >= 0) clean = clean.Substring(0, dash);
            Version v;
            return Version.TryParse(clean, out v) ? v : null;
        }

        private async Task CheckForUpdateAsync()
        {
            string tag = await getVersionData();
            Version latest = ParseTag(tag);
            if (latest == null || lblVersion == null || IsDisposed) return;

            Version cur = Assembly.GetEntryAssembly().GetName().Version;
            Version current = new Version(cur.Major, cur.Minor, Math.Max(0, cur.Build));
            Version remote = new Version(latest.Major, latest.Minor, Math.Max(0, latest.Build));
            if (remote <= current) return;

            // Une version plus récente existe : le texte "Version x" devient un lien vers la page des releases
            LinkLabel update = new LinkLabel
            {
                Text = Lang.T("client.updateAvailable", tag),
                Font = Theme.UiFontSemibold(9F),
                LinkColor = Theme.AccentText,
                ActiveLinkColor = Theme.AccentText,
                VisitedLinkColor = Theme.AccentText,
                BackColor = Theme.Side,
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Location = lblVersion.Location
            };
            update.LinkClicked += (s, e) => Process.Start(AppInfo.ReleasesUrl);
            lblVersion.Parent.Controls.Add(update);
            lblVersion.Visible = false;
        }

        private void githubLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            System.Diagnostics.Process.Start(AppInfo.IssuesUrl);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if ((string)portabilityButton.Tag != "n")
            {

                DialogResult res = MessageBox.Show(Lang.T("client.portableOffConfirm"), Lang.T("client.confirmTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
                if (res == DialogResult.OK)
                {
                    portibleModeToggle(0);
                }
            }
            else
            {
                DialogResult res = MessageBox.Show(Lang.T("client.portableOnConfirm"), Lang.T("client.confirmTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

                if (res == DialogResult.OK)
                {
                    portibleModeToggle(1);
                }
            }
        }

        // ---------- Traduction de la fenêtre ----------

        private void ApplyLanguage()
        {
            this.Text = AppInfo.Name;
            label1.Text = AppInfo.Name;
            label2.Text = Lang.T("client.subtitle");
            lblAddGroup.Text = Lang.T("client.addGroup");
            lblHelpTitle.Text = Lang.T("client.helpStart");
            label3.Text = Lang.T("client.pinTitle");
            label5.Text = Lang.T("client.pinStep1");
            lblHelp1.Text = Lang.T("client.pinStep2");
            lblHelp2.Text = Lang.T("client.pinStep3");
            lblHelp3.Text = Lang.T("client.pinStep4");
            label11.Text = Lang.T("client.portableTitle");
            label7.Text = Lang.T("client.portableMode");
            label8.Text = Lang.T("client.portableNote");
            label4.Text = Lang.T("client.issues");
            githubLink.Text = Lang.T("client.reportGithub");
            label6.Text = Lang.T("client.currentVersion");
            githubLabel.Text = Lang.T("client.latestVersion");
        }

        // ---------------------------------------------------------------------------------
        // Nouvelle interface (relooking) : colonne de gauche + liste des groupes en cartes.
        // Les anciens contrôles du Designer sont masqués ; certains sont réutilisés
        // (interrupteur du mode portable, lien GitHub) pour garder leur fonctionnement.
        // ---------------------------------------------------------------------------------

        private ComboBox cmbLanguage;
        private bool languageSelectorReady = false;
        private Panel pnlSidebar;
        private Panel pnlMain;
        private Label lblVersion; // remplacé par un lien si une mise à jour existe
        private Panel pnlHeader;
        private FlowLayoutPanel pnlGroups;
        private Label lblEmpty;
        private ModernButton btnNewGroup;

        private void BuildModernLayout()
        {
            this.SuspendLayout();

            // Anciens blocs masqués
            pnlLeftColumn.Visible = false;
            panel1.Visible = false;
            pnlExistingShortcuts.Visible = false;
            pnlAddGroup.Visible = false;

            this.BackColor = Theme.Bg;
            this.Text = AppInfo.Name;

            // ---------- Colonne de gauche ----------
            pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = Theme.S(272),
                BackColor = Theme.Side,
                Padding = new Padding(Theme.S(20), Theme.S(24), Theme.S(20), Theme.S(20))
            };
            pnlSidebar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Theme.Border))
                    e.Graphics.DrawLine(p, pnlSidebar.Width - 1, 0, pnlSidebar.Width - 1, pnlSidebar.Height);
            };
            int inner = Theme.S(232);
            int left = Theme.S(20);

            // Logo + nom de l'application
            RoundedPanel logoBox = new RoundedPanel { Radius = 10, FillColor = Theme.Side, BackColor = Theme.Side };
            logoBox.Bounds = new Rectangle(left, Theme.S(24), Theme.S(40), Theme.S(40));
            PictureBox logo = new PictureBox
            {
                BackColor = Theme.Side,
                SizeMode = PictureBoxSizeMode.Zoom,
                Bounds = new Rectangle(0, 0, Theme.S(40), Theme.S(40))
            };
            try { logo.Image = IconLibrary.CurrentAppLogo(Theme.S(48)); } catch { }
            try { this.Icon = IconLibrary.ToIcon(IconLibrary.CurrentAppLogo(64)); } catch { }
            logoBox.Controls.Add(logo);
            pnlSidebar.Controls.Add(logoBox);

            Label lblAppName = NewLabel(AppInfo.Name, Theme.UiFontSemibold(12F), Theme.Text, Theme.Side);
            lblAppName.Location = new Point(left + Theme.S(52), Theme.S(23));
            pnlSidebar.Controls.Add(lblAppName);
            Label lblTagline = NewLabel(Lang.T("client.tagline"), Theme.UiFont(9F), Theme.Sub, Theme.Side);
            lblTagline.Location = new Point(left + Theme.S(52), Theme.S(46));
            pnlSidebar.Controls.Add(lblTagline);

            // Encadré d'aide : épingler un groupe en 3 étapes
            RoundedPanel helpCard = new RoundedPanel { Radius = 12, FillColor = Theme.Card, BorderColor = Theme.Border, BackColor = Theme.Side };
            helpCard.Location = new Point(left, Theme.S(88));
            helpCard.Width = inner;
            Label lblPinTitle = NewLabel(Lang.T("client.pinTitle"), Theme.UiFontSemibold(9.75F), Theme.Text, Theme.Card);
            lblPinTitle.Location = new Point(Theme.S(16), Theme.S(14));
            helpCard.Controls.Add(lblPinTitle);

            int y = Theme.S(44);
            string[] steps = { Lang.T("client.pinStep1"), Lang.T("client.pinStep2"), Lang.T("client.pinStep3") };
            for (int i = 0; i < steps.Length; i++)
            {
                StepBadge badge = new StepBadge
                {
                    Text = (i + 1).ToString(),
                    Font = Theme.UiFontSemibold(8F),
                    BackColor = Theme.Card,
                    Bounds = new Rectangle(Theme.S(16), y, Theme.S(20), Theme.S(20))
                };
                Label step = NewLabel(steps[i], Theme.UiFont(9.75F), Theme.Sub, Theme.Card);
                step.MaximumSize = new Size(inner - Theme.S(44) - Theme.S(14), 0);
                step.Location = new Point(Theme.S(44), y);
                helpCard.Controls.Add(badge);
                helpCard.Controls.Add(step);
                y = Math.Max(step.Bottom, badge.Bottom) + Theme.S(10);
            }
            helpCard.Height = y + Theme.S(6);
            pnlSidebar.Controls.Add(helpCard);

            // Bas de la colonne : langue, mode portable, version
            Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(222), BackColor = Theme.Side };

            // Bouton "Apparence" : couleur, forme des icônes et logo
            ModernButton btnAppearance = new ModernButton
            {
                Style = ModernButton.Kind.Outline,
                Text = Lang.T("appearance.title"),
                Font = Theme.UiFont(9.75F),
                Bounds = new Rectangle(0, 0, inner, Theme.S(36))
            };
            btnAppearance.Click += (s, e) => OpenAppearance();
            bottom.Controls.Add(btnAppearance);

            Label lblLangTitle = NewLabel(Lang.T("client.language").TrimEnd(' ', ':', '\u00A0'), Theme.UiFont(9F), Theme.Sub, Theme.Side);
            lblLangTitle.Location = new Point(0, Theme.S(50));
            bottom.Controls.Add(lblLangTitle);

            cmbLanguage = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Card,
                ForeColor = Theme.Text,
                Font = Theme.UiFont(9.75F),
                Location = new Point(0, Theme.S(72)),
                Width = inner,
                AccessibleName = Lang.T("client.language")
            };
            foreach (Lang.LanguageInfo language in Lang.Available())
            {
                cmbLanguage.Items.Add(language);
                if (language.Code == Lang.Code) cmbLanguage.SelectedItem = language;
            }
            cmbLanguage.SelectedIndexChanged += cmbLanguage_SelectedIndexChanged;
            bottom.Controls.Add(cmbLanguage);

            Label lblPortable = NewLabel(Lang.T("client.portableMode"), Theme.UiFont(9.75F), Theme.Text, Theme.Side);
            lblPortable.Location = new Point(0, Theme.S(122));
            bottom.Controls.Add(lblPortable);
            Label lblPortableDesc = NewLabel(Lang.T("client.portableDesc"), Theme.UiFont(9F), Theme.Sub, Theme.Side);
            lblPortableDesc.Location = new Point(0, Theme.S(144));
            bottom.Controls.Add(lblPortableDesc);

            // Interrupteur du mode portable : on réutilise le bouton existant, redessiné
            portabilityButton.Parent = bottom;
            portabilityButton.Text = "";
            portabilityButton.FlatStyle = FlatStyle.Flat;
            portabilityButton.FlatAppearance.BorderSize = 0;
            portabilityButton.BackColor = Theme.Side;
            portabilityButton.Size = new Size(Theme.S(44), Theme.S(24));
            portabilityButton.Location = new Point(inner - Theme.S(44), Theme.S(130));
            portabilityButton.Cursor = Cursors.Hand;
            portabilityButton.AccessibleName = Lang.T("client.portableMode");
            portabilityButton.Paint += PaintPortableToggle;

            Panel separator = new Panel { BackColor = Theme.Border, Bounds = new Rectangle(0, Theme.S(178), inner, 1) };
            bottom.Controls.Add(separator);

            Version v = System.Reflection.Assembly.GetEntryAssembly().GetName().Version;
            lblVersion = NewLabel(Lang.T("client.version", v.Major + "." + v.Minor + "." + v.Build), Theme.UiFont(9F), Theme.Sub, Theme.Side);
            lblVersion.Location = new Point(0, Theme.S(194));
            bottom.Controls.Add(lblVersion);

            githubLink.Parent = bottom;
            githubLink.Text = Lang.T("client.reportBug");
            githubLink.Font = Theme.UiFont(9F);
            githubLink.LinkColor = Theme.AccentText;
            githubLink.ActiveLinkColor = Theme.AccentText;
            githubLink.VisitedLinkColor = Theme.AccentText;
            githubLink.BackColor = Theme.Side;
            githubLink.AutoSize = true;
            githubLink.Location = new Point(inner - TextRenderer.MeasureText(githubLink.Text, githubLink.Font).Width, Theme.S(194));

            pnlSidebar.Controls.Add(bottom);

            // ---------- Zone principale ----------
            pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Bg,
                Padding = new Padding(Theme.S(40), Theme.S(32), Theme.S(40), Theme.S(16))
            };

            pnlHeader = new Panel { Dock = DockStyle.Top, Height = Theme.S(96), BackColor = Theme.Bg };
            Label lblMyGroups = NewLabel(Lang.T("client.myGroups"), Theme.UiFontSemibold(20F), Theme.Text, Theme.Bg);
            lblMyGroups.Location = new Point(-Theme.S(3), 0);
            pnlHeader.Controls.Add(lblMyGroups);
            Label lblSubtitle = NewLabel(Lang.T("client.subtitle"), Theme.UiFont(10.5F), Theme.Sub, Theme.Bg);
            lblSubtitle.Location = new Point(0, Theme.S(44));
            pnlHeader.Controls.Add(lblSubtitle);

            btnNewGroup = new ModernButton
            {
                Style = ModernButton.Kind.Primary,
                ShowPlus = true,
                Text = Lang.T("client.newGroup"),
                Font = Theme.UiFontSemibold(10.5F),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnNewGroup.Size = new Size(btnNewGroup.IdealWidth(), Theme.S(40));
            btnNewGroup.Click += cmdAddGroup_Click;
            pnlHeader.Controls.Add(btnNewGroup);
            pnlHeader.Resize += (s, e) => btnNewGroup.Location = new Point(pnlHeader.Width - btnNewGroup.Width, Theme.S(10));

            pnlGroups = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Theme.Bg,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };

            pnlGroups.HandleCreated += (s, e) => Theme.ApplyScrollbars(pnlGroups); // barre de défilement assortie au thème

            lblEmpty = NewLabel(Lang.T("client.empty"), Theme.UiFont(10.5F), Theme.Sub, Theme.Bg);
            lblEmpty.Margin = new Padding(0, Theme.S(8), 0, 0);

            pnlMain.Controls.Add(pnlGroups);
            pnlMain.Controls.Add(pnlHeader);
            pnlGroups.BringToFront(); // Le panneau "Fill" doit être placé en dernier

            this.Controls.Add(pnlSidebar);
            this.Controls.Add(pnlMain);
            pnlMain.BringToFront();

            // Taille de la fenêtre
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            this.MinimumSize = new Size(Math.Min(Theme.S(900), area.Width), Math.Min(Theme.S(600), area.Height));
            this.ClientSize = new Size(Math.Min(Theme.S(1280), area.Width - 40), Math.Min(Theme.S(820), area.Height - 60));

            languageSelectorReady = true;
            this.ResumeLayout(true);
        }

        // Fenêtre "Apparence" : après enregistrement, on redessine les icônes de groupe puis on redémarre l'éditeur
        private void OpenAppearance()
        {
            using (frmAppearance dialog = new frmAppearance())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
            }

            Theme.Load();
            try { Category.closeBackgroundApp(); } catch { }
            foreach (Category category in categoryList)
            {
                if (string.IsNullOrEmpty(category.IconGlyph)) continue;
                try
                {
                    category.UpdateGroupIcon(IconLibrary.RenderGroupIcon(category.IconGlyph, Theme.AccentRaw, Settings.settingInfo.iconShape, 256));
                }
                catch { }
            }
            ShellLink.RefreshIconCache(); // v1.0.2 : la barre des tâches relit les icônes tout de suite
            Application.Restart();
        }

        private static Label NewLabel(string text, Font font, Color fore, Color back)
        {
            return new Label { Text = text, Font = font, ForeColor = fore, BackColor = back, AutoSize = true, UseMnemonic = false };
        }

        // Dessin de l'interrupteur du mode portable (couvre l'ancienne image)
        private void PaintPortableToggle(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            bool on = (string)portabilityButton.Tag == "y";
            g.Clear(Theme.Side);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int w = portabilityButton.Width, h = portabilityButton.Height;
            Rectangle pill = new Rectangle(1, 1, w - 3, h - 3);
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedRect(pill, pill.Height / 2))
            {
                if (on) using (SolidBrush b = new SolidBrush(Theme.ToggleOn)) g.FillPath(b, path);
                else using (Pen p = new Pen(Theme.ToggleBorder, 1.5f)) g.DrawPath(p, path);
            }

            int knob = h - Theme.S(10);
            int x = on ? w - Theme.S(5) - knob - 1 : Theme.S(5);
            using (SolidBrush b = new SolidBrush(on ? Color.White : Theme.ToggleKnob))
                g.FillEllipse(b, x, (h - knob) / 2 - 1, knob, knob);
        }

        // Barre de titre assortie au thème
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(this.Handle, !Theme.Light, Theme.Side, Theme.Text);
        }

        // Changement de langue : on mémorise le choix puis on redémarre l'éditeur
        private void cmbLanguage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!languageSelectorReady) return;
            Lang.LanguageInfo choice = cmbLanguage.SelectedItem as Lang.LanguageInfo;
            if (choice == null || choice.Code == Lang.Code) return;

            Settings.settingInfo.language = choice.Code;
            Settings.writeXML();

            // Le programme d'arrière-plan redémarrera dans la nouvelle langue au prochain clic sur un groupe
            try { Category.closeBackgroundApp(); } catch { }

            Application.Restart();
        }

        public static void changeAllShortcuts()
        {
            string[] files = System.IO.Directory.GetFiles(Paths.ShortcutsPath, "*.lnk");
            WshShell wshShell = new WshShell();
            foreach (string filePath in files)
            {
                IWshRuntimeLibrary.IWshShortcut newShortcut = (IWshRuntimeLibrary.IWshShortcut)wshShell.CreateShortcut(filePath);
                newShortcut.TargetPath = Paths.BackgroundApplication;
                newShortcut.IconLocation = Category.ShortcutIconPath(Path.Combine(Paths.ConfigPath, newShortcut.Arguments.Trim())); // v1.0.2
                newShortcut.WorkingDirectory = Path.Combine(Paths.ConfigPath, newShortcut.Arguments.Trim());
                newShortcut.Save();
            }
        }

        // Moves files from AppData to current folder and vice versa
        // This is based off of the array below
        // Index 0 = Current Path
        // Index 1 = Default Path

        // Mode 0 = Current path -> Default Path (Turning off)
        // Mode 1 = Default path -> Current Path (Turning on)
        private void portibleModeToggle(int mode)
        {
            String[,] folderArray = new string[,] { { Path.Combine(Paths.exeFolder, "config"), Paths.defaultConfigPath }, { Path.Combine(Paths.exeFolder, "Shortcuts"), Paths.defaultShortcutsPath }};
            String[,] fileArray = new string[,] { { Path.Combine(Paths.exeFolder, AppInfo.BackgroundName + ".exe"), Paths.defaultBackgroundPath }, { Path.Combine(Paths.exeFolder, "Settings.xml"), Settings.defaultSettingsPath } };

            int int1;
            int int2;
            if (mode == 0)
            {
                int1 = 0;
                int2 = 1;
            } else
            {
                int1 = 1;
                int2 = 0;
            }

            try
            {
                // Kill off the background process
                Category.closeBackgroundApp();

                IFileManager fm = new TxFileManager();
                using (TransactionScope scope1 = new TransactionScope())
                {

                    Settings.settingInfo.portableMode = true;
                    Settings.writeXML();

                    for (int i = 0; i < folderArray.Length/2; i++)
                    {
                        if (fm.DirectoryExists(folderArray[i, int1]))
                        {
                            // Need to use another method to move from one partition to another
                            Microsoft.VisualBasic.FileIO.FileSystem.MoveDirectory(folderArray[i, int1], folderArray[i, int2]);

                            // Folders may still reside after being moved
                            if (fm.DirectoryExists(folderArray[i, int1]) && !Directory.EnumerateFileSystemEntries(folderArray[i, int1]).Any())
                            {
                                fm.DeleteDirectory(folderArray[i, int1]);
                            }
                        }
                        else
                        {
                            fm.CreateDirectory(folderArray[i, int2]);
                        }
                    }

                    for (int i = 0; i < fileArray.Length/2; i++)
                    {
                        if (fm.FileExists(fileArray[i, int1]))
                        {
                            // Delete if a file is already there (edge cases where the background or another group is created)
                            if(fm.FileExists(fileArray[i, int2]))
                            {
                                fm.Delete(fileArray[i, int2]);
                            }
                            fm.Move(fileArray[i, int1], fileArray[i, int2]);
                        }
                    }

                    if (mode == 0)
                    {
                        Paths.ConfigPath = Paths.defaultConfigPath;
                        Paths.ShortcutsPath = Paths.defaultShortcutsPath;
                        Paths.BackgroundApplication = Paths.defaultBackgroundPath;
                        Settings.settingsPath = Settings.defaultSettingsPath;

                        portabilityButton.Tag = "n";
                        portabilityButton.Image = Properties.Resources.toggleOff;

                    } else
                    {
                        Paths.ConfigPath = folderArray[0, 0];
                        Paths.ShortcutsPath = folderArray[1, 0];

                        Paths.BackgroundApplication = fileArray[0, 0];
                        Settings.settingsPath = fileArray[1, 0];

                        portabilityButton.Tag = "y";
                        portabilityButton.Image = Properties.Resources.toggleOn;

                    }

                    changeAllShortcuts();

                    
                    scope1.Complete();

                    MessageBox.Show(Lang.T("client.moveDone"));
                }
            }
            catch(IOException e) {
                MessageBox.Show(Lang.T("client.noAccess", e.Message));
            }
        }

        private void frmClient_SizeChanged(object sender, EventArgs e)
        {
            Reset();
        }
    }

    
}
