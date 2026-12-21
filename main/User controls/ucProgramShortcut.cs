using GlassBar.Shared;
using System;
using System.Drawing;
using System.Windows.Forms;
using client.Classes;
using client.Forms;
using System.IO;
using System.Windows.Input;
using System.Linq;

namespace client.User_controls
{
    public partial class ucProgramShortcut : UserControl
    {
        public ProgramShortcut Shortcut { get; set; }
        public frmGroup MotherForm { get; set; }

        public bool IsSelected = false;
        public int Position { get; set; }

        public Bitmap logo;

        private float characterWidth = 8f;

        public ucProgramShortcut()
        {
            InitializeComponent();
            cmdDelete.Text = Lang.T("group.delete");
            txtShortcutName.Text = Lang.T("shortcut.namePlaceholder");
            picShortcut.AllowDrop = true;
            ApplyTheme();
        }

        // ---------- Nouveau style (couleurs du thème, icônes dessinées) ----------

        private static Image arrowUp, arrowUpOff, arrowDown, arrowDownOff;

        private void ApplyTheme()
        {
            int s = Theme.S(16);
            if (arrowUp == null)
            {
                arrowUp = IconLibrary.RenderUiGlyph(IconLibrary.UiChevronUp, Theme.Sub, s, 2.2f);
                arrowUpOff = IconLibrary.RenderUiGlyph(IconLibrary.UiChevronUp, Theme.Border, s, 2.2f);
                arrowDown = IconLibrary.RenderUiGlyph(IconLibrary.UiChevronDown, Theme.Sub, s, 2.2f);
                arrowDownOff = IconLibrary.RenderUiGlyph(IconLibrary.UiChevronDown, Theme.Border, s, 2.2f);
            }
            foreach (Button b in new[] { cmdNumUp, cmdNumDown })
            {
                b.Size = new Size(Theme.S(18), Theme.S(18));
                b.BackgroundImageLayout = ImageLayout.Center;
                b.FlatAppearance.MouseOverBackColor = Theme.BtnHover;
                b.FlatAppearance.MouseDownBackColor = Theme.BtnHover;
            }
            cmdNumUp.AccessibleName = "Monter";
            cmdNumDown.AccessibleName = "Descendre";

            txtShortcutName.ForeColor = Theme.Text;
            txtShortcutName.Font = Theme.UiFont(10.5F);

            // Crayon et corbeille dessinés (visibles en thème clair comme en sombre)
            pictureBox1.Image = IconLibrary.RenderUiGlyph(IconLibrary.UiPencil, Theme.Sub, Theme.S(18), 1.8f);
            pictureBox1.SizeMode = PictureBoxSizeMode.CenterImage;
            pictureBox1.Size = new Size(Theme.S(30), Theme.S(30));

            cmdDelete.Text = "";
            cmdDelete.AccessibleName = Lang.T("group.delete");
            cmdDelete.FlatAppearance.BorderSize = 0;
            cmdDelete.BackgroundImage = IconLibrary.RenderUiGlyph(IconLibrary.UiTrash, Theme.Sub, Theme.S(18), 1.8f);
            cmdDelete.BackgroundImageLayout = ImageLayout.Center;
            cmdDelete.Size = new Size(Theme.S(32), Theme.S(32));
            cmdDelete.FlatAppearance.MouseOverBackColor = Theme.BtnHover;
            new ToolTip().SetToolTip(cmdDelete, Lang.T("group.delete"));

            SetRowColor(Theme.Card);
        }

        private void SetRowColor(Color color)
        {
            this.BackColor = color;
            txtShortcutName.BackColor = color;
            cmdNumUp.BackColor = color;
            cmdNumDown.BackColor = color;
            cmdDelete.BackColor = color;
            pictureBox1.BackColor = color;
        }

        // Place les éléments de la ligne selon sa largeur
        private void LayoutRow()
        {
            int h = this.Height;
            cmdNumUp.Location = new Point(Theme.S(8), h / 2 - Theme.S(18));
            cmdNumDown.Location = new Point(Theme.S(8), h / 2);
            picShortcut.Location = new Point(Theme.S(36), (h - picShortcut.Height) / 2);
            cmdDelete.Location = new Point(this.Width - Theme.S(8) - cmdDelete.Width, (h - cmdDelete.Height) / 2);
            pictureBox1.Location = new Point(cmdDelete.Left - Theme.S(4) - pictureBox1.Width, (h - pictureBox1.Height) / 2);
            txtShortcutName.Location = new Point(picShortcut.Right + Theme.S(14), (h - txtShortcutName.Height) / 2);
            txtShortcutName.Width = Math.Max(Theme.S(60), pictureBox1.Left - Theme.S(10) - txtShortcutName.Left);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutRow();
        }

        private void ucProgramShortcut_Load(object sender, EventArgs e)
        {
            // Ensure the shortcut name cannot be empty
            if (Shortcut.name == "")
            {
                Shortcut.name = frmGroup.getShortcutName(Shortcut.name, Shortcut.isWindowsApp, Shortcut.FilePath);
            }
            txtShortcutName.Text = Shortcut.name;
            /*
            // Grab the file name without the extension to be used later as the naming scheme for the icon .jpg image
            if (Shortcut.isWindowsApp)
            {
                txtShortcutName.Text = handleWindowsApp.findWindowsAppsName(Shortcut.FilePath);
            } else if (Shortcut.name == "")
            {
                if (File.Exists(Shortcut.FilePath) && Path.GetExtension(Shortcut.FilePath).ToLower() == ".lnk")
                {
                    txtShortcutName.Text = frmGroup.handleExtName(Shortcut.FilePath);
                }
                else
                {
                    txtShortcutName.Text = Path.GetFileNameWithoutExtension(Shortcut.FilePath);
                }
            } else
            {
                txtShortcutName.Text = Shortcut.name;
            }
            */
            LayoutRow();


            String cacheIconPath = MotherForm.Category.generateCachePath(Shortcut);
            Image bkgImg = (Image)(new Bitmap(1, 1));
            

            // Si le cache contient une ancienne icône en basse définition (32 px ou moins),
            // on l'ignore pour réextraire l'icône en HD. Le prochain Save mettra le cache à jour.
            bool cacheValide = false;
            if (File.Exists(cacheIconPath))
            {
                bkgImg = frmGroup.BitmapFromFile(cacheIconPath);
                cacheValide = bkgImg.Width > 32 && !HighResIcon.IsCornerIcon(bkgImg);
            }

            if (!cacheValide)
            {
                if (Shortcut.isWindowsApp)
                {
                    bkgImg = handleWindowsApp.getWindowsAppIcon(Shortcut.FilePath, true);
                }
                else if (File.Exists(Shortcut.FilePath)) // Checks if the shortcut actually exists; if not then display an error image
                {
                    String imageExtension = Path.GetExtension(Shortcut.FilePath).ToLower();

                    // Start checking if the extension is an lnk (shortcut) file
                    // Depending on the extension, the icon can be directly extracted or it has to be gotten through other methods as to not get the shortcut arrow
                    if (imageExtension == ".lnk")
                    {
                        bkgImg = frmGroup.handleLnkExt(Shortcut.FilePath);
                    }
                    else
                    {
                        bkgImg = HighResIcon.Get(Shortcut.FilePath);
                    }

                }
                else if (Directory.Exists(Shortcut.FilePath))
                {
                    try
                    {
                        bkgImg = HighResIcon.Get(Shortcut.FilePath);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message);
                    }
                }
                else
                {
                    bkgImg = global::client.Properties.Resources.Error;
                }
            }
            picShortcut.BackgroundImage = bkgImg;

            this.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            txtShortcutName.GotFocus += txtShortcutName_GotFocus;

            txtShortcutName.Text = Truncate(Shortcut.name, (int)Math.Floor(txtShortcutName.Width / characterWidth));
        }

        public void ucProgramShortcut_ReadjustArrows(int pos)
        {
            Position = pos;
            // Reset to default
            // Rerun checks
            if (Position == 0)
            {
                cmdNumUp.Enabled = false;
                cmdNumUp.BackgroundImage = arrowUpOff;
            } else
            {
                cmdNumUp.Enabled = true;
                cmdNumUp.BackgroundImage = arrowUp;
            }

            if (Position == MotherForm.Category.ShortcutList.Count - 1)
            {
                cmdNumDown.Enabled = false;
                cmdNumDown.BackgroundImage = arrowDownOff;

            } else
            {
                cmdNumDown.Enabled = true;
                cmdNumDown.BackgroundImage = arrowDown;
            }
        }

        private void ucProgramShortcut_MouseEnter(object sender, EventArgs e)
        {
            ucSelected();
        }

        private void ucProgramShortcut_MouseLeave(object sender, EventArgs e)
        {
            if (MotherForm.selectedShortcut != this)
            {
                ucDeselected();
            }
        }

        private void cmdNumUp_Click(object sender, EventArgs e)
        {
            MotherForm.Swap(MotherForm.Category.ShortcutList, Position, Position - 1);

        }

        private void cmdNumDown_Click(object sender, EventArgs e)
        {
            MotherForm.Swap(MotherForm.Category.ShortcutList, Position, Position + 1);
        }

        private void cmdDelete_Click(object sender, EventArgs e)
        {
            MotherForm.DeleteShortcut(Shortcut);
        }

        // Handle what is selected/deselected when a shortcut is clicked on
        // If current item is already selected, then deselect everything
        private void ucProgramShortcut_Click(object sender, EventArgs e)
        {
            if (MotherForm.selectedShortcut == this)
            {
                MotherForm.resetSelection();
                //IsSelected = false;
            }
            else
            {
                if (MotherForm.selectedShortcut != null)
                {
                    MotherForm.resetSelection();
                    //IsSelected = false;
                }

                MotherForm.enableSelection(this);
                //IsSelected = true;
            }
        }

        public void ucDeselected()
        {
            txtShortcutName.DeselectAll();
            txtShortcutName.Enabled = false;
            txtShortcutName.Enabled = true;
            txtShortcutName.TabStop = false; // Deselecting textbox text

            SetRowColor(Theme.Card);
        }

        public void ucSelected()
        {

            SetRowColor(Theme.Btn);

        }

        private void lbTextbox_TextChanged(object sender, EventArgs e)
        {
            if (txtShortcutName.Focused)
            {
                Shortcut.name = txtShortcutName.Text;
            }
        }

        private void ucProgramShortcut_KeyDown(object sender, System.Windows.Forms.KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                picShortcut.Focus();


                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void txtShortcutName_Click(object sender, EventArgs e)
        {
            
            if (!IsSelected)
                ucProgramShortcut_Click(sender, e);
        }

        private void ucProgramShortcut_SizeChanged(object sender, EventArgs e)
        {
            try
            {
                LayoutRow();

                if (!txtShortcutName.Focused)
                {
                    txtShortcutName.Text = Truncate(Shortcut.name, (int)Math.Floor(txtShortcutName.Width / characterWidth));
                }
            } catch (Exception)
            {

            }
            
        }

        public static string Truncate(string value, int maxChars)
        {
            return value.Length <= maxChars ? value : value.Substring(0, maxChars) + "...";
        }

        private void txtShortcutName_GotFocus(object sender, EventArgs e)
        {
            if (txtShortcutName.Text != Shortcut.name)
            {
                txtShortcutName.Text = Shortcut.name;
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            if (!IsSelected)
                ucProgramShortcut_Click(sender, e);
            if (!txtShortcutName.Focused)
            {
                txtShortcutName.Focus();
                txtShortcutName.Select(txtShortcutName.TextLength, txtShortcutName.TextLength);
            }
        }

        private void picShortcut_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog  // ask user to select img as group icon
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Title = "Select Group Icon",
                CheckFileExists = true,
                CheckPathExists = true,
                DefaultExt = "img",
                Filter = "Image files and exec (*.jpg, *.jpeg, *.jpe, *.jfif, *.png, *.exe, *.ico) | *.jpg; *.jpeg; *.jpe; *.jfif; *.png; *.ico; *.exe",
                FilterIndex = 2,
                RestoreDirectory = true,
                ReadOnlyChecked = true,
                DereferenceLinks = false,
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {

                String imageExtension = Path.GetExtension(openFileDialog.FileName).ToLower();

                picShortcut.BackgroundImage =  MotherForm.handleIcon(openFileDialog.FileName, imageExtension);
            }
        }

        private void picShortcut_DragEnter(object sender, DragEventArgs e)
        {
            MotherForm.checkExtensions(e, MotherForm.newExt);
        }

        private void picShortcut_DragDrop(object sender, DragEventArgs e)
        {
            var files = (String[])e.Data.GetData(DataFormats.FileDrop);

            String imageExtension = Path.GetExtension(files[0]).ToLower();

            if (files.Length == 1 && MotherForm.newExt.Contains(imageExtension) && System.IO.File.Exists(files[0]))
            {
                // Checks if the files being added/dropped are an .exe or .lnk in which tye icons need to be extracted/processed
                picShortcut.BackgroundImage = MotherForm.handleIcon(files[0], imageExtension);
            }
        }

        // Bind this so that any changes to the logos automatically bind to changing the logo variable
        private void picShortcut_BackgroundImageChanged(object sender, EventArgs e)
        {
            logo = new Bitmap(picShortcut.BackgroundImage);
        }
    }
}
