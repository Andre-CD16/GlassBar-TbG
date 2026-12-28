using GlassBar.Shared;
using client.Classes;
using client.User_controls;
using IWshRuntimeLibrary;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Transactions;
using System.Windows.Forms;
using System.Reflection;
using Microsoft.WindowsAPICodePack.Shell;
using Microsoft.WindowsAPICodePack.Dialogs;
using ChinhDo.Transactions;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using client.Properties;

namespace client.Forms
{

    public partial class frmGroup : Form
    {
        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr ppszPath);

        public Category Category;
        public frmClient Client;
        public bool IsNew;
        private String[] imageExt = new String[] { ".png", ".jpg", ".jpe", ".jfif", ".jpeg", };
        private String[] extensionExt = new String[] { ".exe", ".lnk", ".url" };
        private String[] specialImageExt = new String[] { ".ico", ".exe", ".lnk" };
        public String[] newExt;

        public ucProgramShortcut selectedShortcut;

        public static Shell32.Shell shell = new Shell32.Shell();

        private Regex fileRegex = new Regex(@"^(?:[\w]\:|\\)(?:\\[A-Za-z_\-\s0-9\.]+)+(?:\.[a-zA-Z].*$)");
        private Regex directoryRegex = new Regex(@"^[a-zA-Z]:\\(?:(?:(?![<>:""\/\\|?*]).)+(?:(?<![ .])\\)?)*$");

        //--------------------------------------
        // CTOR AND LOAD
        //--------------------------------------

        // CTOR for creating a new group
        public frmGroup(frmClient client)
        {
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            // Setting from profile
            System.Runtime.ProfileOptimization.StartProfile("frmGroup.Profile");

            InitializeComponent();
            AjouterOptionThemeWindows();

            // Setting default category properties  
            Category = new Category { ShortcutList = new List<ProgramShortcut>() };
            Client = client;
            IsNew = true;

            // Valeurs affichées = valeurs réelles par défaut du groupe
            lblIconSize.Text = Category.IconSize.ToString();
            lblIconSeparation.Text = Category.Separation.ToString();
            lblOpacity.Text = Category.Opacity.ToString();

            // Setting default control values
            cmdDelete.Visible = false;
            cmdSave.Left += 70;
            cmdExit.Left += 70;
            radioDark.Checked = true;
        }

        // CTOR for editing an existing group
        public frmGroup(frmClient client, Category category)
        {
            // Setting form profile
            System.Runtime.ProfileOptimization.StartProfile("frmGroup.Profile");

            InitializeComponent();
            AjouterOptionThemeWindows();

            // Setting properties
            Category = category;
            Client = client;
            IsNew = false;

            // Setting control values from loaded group
            this.Text = Lang.T("group.titleEdit");
            txtGroupName.Text = Regex.Replace(Category.Name, @"(_)+", " ");
            pnlAllowOpenAll.Checked = category.allowOpenAll;
            cmdAddGroupIcon.BackgroundImage = Category.LoadIconImage();
            lblNum.Text = Category.Width.ToString();
            lblOpacity.Text = Category.Opacity.ToString();
            lblIconSize.Text = Category.IconSize.ToString();
            lblIconSeparation.Text = Category.Separation.ToString();

            if (Category.ColorString == null)  // Handles if groups is created from earlier releas w/o ColorString property
                Category.ColorString = ColorTranslator.ToHtml(Color.FromArgb(31, 31, 31));

            if (Category.ColorString == "sys")
            {
                radioSystem.Checked = true;
            }
            else if (Category.ColorString == "theme")
            {
                radioTheme.Checked = true;
            } else
            {
                Color categoryColor = ImageFunctions.FromString(Category.ColorString);
                if (categoryColor == Color.FromArgb(31, 31, 31))
                    radioDark.Checked = true;
                else if (categoryColor == Color.FromArgb(230, 230, 230))
                    radioLight.Checked = true;
                else
                {
                    radioCustom.Checked = true;
                    //pnlCustomColor.Visible = true;
                    pnlCustomColor.BackColor = categoryColor;

                    if (category.HoverColor != null)
                    {
                        pnlCustomColor1.BackColor = ImageFunctions.FromString(category.HoverColor);
                    }
                    else
                    {
                        pnlCustomColor1.BackColor = category.calculateHoverColor();
                    }

                }
            }

            colorConfigPage.Update();
            colorConfigPage.Refresh();

            // Loading existing shortcutpanels
            int position = 0;
            foreach (ProgramShortcut psc in category.ShortcutList)
            {
                LoadShortcut(psc, position);
                position++;
            }

            

            pnlShortcuts_ControlAdded(this, new ControlEventArgs(this));

        }

        // Handle scaling etc(?) (WORK IN PROGRESS)
        private void frmGroup_Load(object sender, EventArgs e)
        {
            // Scaling form (WORK IN PROGRESS)
            this.MaximumSize = new Size(Screen.PrimaryScreen.WorkingArea.Width, Screen.PrimaryScreen.WorkingArea.Height);

            typeof(Control).GetProperty("ResizeRedraw", BindingFlags.NonPublic | BindingFlags.Instance)
               .SetValue(pnlDeleteConfo, true, null);

            newExt = imageExt.Concat(specialImageExt).ToArray();

            btnDelete2.Visible = !IsNew;
            UpdateEditorValues();
            LayoutEditor();
        }

        //--------------------------------------
        // SHORTCUT PANEL HANLDERS
        //--------------------------------------

        // Load up shortcut panel
        public void LoadShortcut(ProgramShortcut psc, int position)
        {
            pnlShortcuts.AutoScroll = false;
            ucProgramShortcut ucPsc = new ucProgramShortcut()
            {
                MotherForm = this,
                Shortcut = psc,
                Position = position,
                Width = pnlAddShortcut.Width - (3 * (int)(frmClient.eDpi / 96))
        };
            pnlShortcuts.Controls.Add(ucPsc);
            ucPsc.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            ucPsc.Show();
            ucPsc.SendToBack();

            
            
            LayoutEditor(); // la nouvelle mise en page calcule la hauteur de la liste
            

            //ucPsc.Location = new Point(25 * (int)(frmClient.eDpi / 96), (pnlShortcuts.Controls.Count * 50 * (int)(frmClient.eDpi / 96)) - 50 * (int)(frmClient.eDpi / 96));
            

        }

        // Adding shortcut by button
        private void pnlAddShortcut_Click(object sender, EventArgs e)
        {
            resetSelection();

            lblErrorShortcut.Visible = false; // resetting error msg

            if (Category.ShortcutList.Count >= 50)
            {
                lblErrorShortcut.Text = Lang.T("group.errMaxShortcuts");
                lblErrorShortcut.BringToFront();
                lblErrorShortcut.Visible = true;
            }


            OpenFileDialog openFileDialog = new OpenFileDialog // ask user to select exe file
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                Title = "Create New Shortcut",
                CheckFileExists = true,
                CheckPathExists = true,
                Multiselect = true,
                DefaultExt = "exe",
                Filter = "Executable or Shortcut|*.exe;*.lnk;*.url;*.bat|All files (*.*)|*.*",
                RestoreDirectory = true,
                ReadOnlyChecked = true,
                DereferenceLinks = false
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                foreach (String file in openFileDialog.FileNames)
                {
                    addShortcut(file);
                }
                resetSelection();
            }

            if (pnlShortcuts.Controls.Count != 0)
            {
                pnlShortcuts.ScrollControlIntoView(pnlShortcuts.Controls[0]);
            }
        }

        // Handle dropped programs into the add program/shortcut field
        private void pnlDragDropExt(object sender, DragEventArgs e)
        {
            var files = (String[])e.Data.GetData(DataFormats.FileDrop);

            if (files == null)
            {
                ShellObjectCollection ShellObj = ShellObjectCollection.FromDataObject((System.Runtime.InteropServices.ComTypes.IDataObject)e.Data);

                foreach (ShellNonFileSystemItem item in ShellObj)
                {
                    addShortcut(item.ParsingName, true);
                }
            }
            else
            {
                // Loops through each file to make sure they exist and to add them directly to the shortcut list
                foreach (var file in files)
                {
                    if (extensionExt.Contains(Path.GetExtension(file)) && System.IO.File.Exists(file) || Directory.Exists(file))
                    {
                        addShortcut(file);
                    }
                }
            }

            if (pnlShortcuts.Controls.Count != 0)
            {
                pnlShortcuts.ScrollControlIntoView(pnlShortcuts.Controls[0]);
            }

            resetSelection();
        }

        // Handle adding the shortcut to list
        private void addShortcut(String file, bool isExtension = false)
        {
            String workingDirec = getProperDirectory(file);
            String appName = "";
            String appFilePath = expandEnvironment(file);

            appName = getShortcutName(appName, isExtension, appFilePath);


            ProgramShortcut psc = new ProgramShortcut() { FilePath = appFilePath, isWindowsApp = isExtension, WorkingDirectory = workingDirec, name = appName }; //Create new shortcut obj
            Category.ShortcutList.Add(psc); // Add to panel shortcut list
            LoadShortcut(psc, Category.ShortcutList.Count-1);
        }

        // Handle setting/getting shortcut name
        public static String getShortcutName(String appName, bool isExtension, String appFilePath)
        {
            // Grab the file name without the extension to be used later as the naming scheme for the icon .jpg image
            if (isExtension)
            {
                return handleWindowsApp.findWindowsAppsName(appFilePath);
            }
            else
            {
                if (System.IO.File.Exists(appFilePath) && Path.GetExtension(appFilePath).ToLower() == ".lnk")
                {
                    return handleExtName(appFilePath);
                }
                else
                {
                    return Path.GetFileNameWithoutExtension(appFilePath);
                }
            }
        }

        // Delete shortcut
        public void DeleteShortcut(ProgramShortcut psc)
        {
            resetSelection();

            Category.ShortcutList.Remove(psc);
            resetSelection();
            bool after = false;
            int controlIndex=0;
            //int i = 0;

            foreach (ucProgramShortcut ucPsc in pnlShortcuts.Controls)
            {
                if (after)
                {
                    //ucPsc.Top -= 50 * (int)(frmClient.eDpi / 96);
                    ucPsc.Position -= 1;
                }
                if (ucPsc.Shortcut == psc)
                {
                    //i = pnlShortcuts.Controls.IndexOf(ucPsc);

                    controlIndex = pnlShortcuts.Controls.IndexOf(ucPsc);

                    

                    if (controlIndex + 1 != pnlShortcuts.Controls.Count)
                    {
                        try
                        {
                            pnlShortcuts.ScrollControlIntoView(pnlShortcuts.Controls[controlIndex+1]);
                        }
                        catch
                        {
                            if (pnlShortcuts.Controls.Count != 0)
                            {
                                pnlShortcuts.ScrollControlIntoView(pnlShortcuts.Controls[controlIndex - 1]);
                            }
                        }
                    }

                    after = true;
                }
            }

            pnlShortcuts.Controls.Remove(pnlShortcuts.Controls[controlIndex]);

            /*
            if (pnlShortcuts.Controls.Count < 5)
            {
                pnlShortcuts.Height -= 50 * (int)(frmClient.eDpi / 96);
                pnlAddShortcut.Top -= 50 * (int)(frmClient.eDpi / 96);
            }
            */
            pnlShortcuts_ControlAdded(this, new ControlEventArgs(this));
        }

        // Change positions of shortcut panels
        public void Swap<T>(IList<T> list, int indexA, int indexB)
        {
            // Get move amount via eDPI calculation
            int moveAmount = 50 * (int)(frmClient.eDpi / 96);
            (list[indexA], list[indexB]) = (list[indexB], list[indexA]); // Swap items
            resetSelection(); // Reset item selection
            
            if (indexA>indexB) 
            {
                //pnlShortcuts.Controls[indexA].Top -= moveAmount;
                //pnlShortcuts.Controls[indexB].Top += moveAmount;

                pnlShortcuts.Controls.SetChildIndex(pnlShortcuts.Controls[indexB], indexA);
            } else
            {
                //pnlShortcuts.Controls[indexA].Top += moveAmount;
                //pnlShortcuts.Controls[indexB].Top -= moveAmount;
                pnlShortcuts.Controls.SetChildIndex(pnlShortcuts.Controls[indexA], indexB);
            }

            pnlShortcuts_ControlAdded(this, new ControlEventArgs(this));
        }



        //--------------------------------------
        // IMAGE HANDLERS
        //--------------------------------------

        // Adding icon by button
        // Clic sur l'icône du groupe : choix d'un symbole de la bibliothèque, ou import d'une image
        private void cmdAddGroupIcon_Click(object sender, EventArgs e)
        {
            resetSelection();
            lblErrorIcon.Visible = false;

            using (frmIconPicker picker = new frmIconPicker())
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                if (picker.ImportRequested)
                {
                    ImportGroupIcon();
                    return;
                }
                Category.IconGlyph = picker.SelectedGlyph;
                cmdAddGroupIcon.BackgroundImage = IconLibrary.RenderGroupIcon(picker.SelectedGlyph, Theme.AccentRaw, client.Classes.Settings.settingInfo.iconShape, 256);
            }
        }

        // Import d'une image personnelle comme icône de groupe
        private void ImportGroupIcon()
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

                
                cmdAddGroupIcon.BackgroundImage = handleIcon(openFileDialog.FileName, imageExtension);
                Category.IconGlyph = null; // image personnelle : elle ne suit pas la couleur de l'application
            }
        }

        // Handle drag and dropped images
        private void pnlDragDropImg(object sender, DragEventArgs e)
        {
            resetSelection();

            var files = (String[])e.Data.GetData(DataFormats.FileDrop);

            String imageExtension = Path.GetExtension(files[0]).ToLower();

            if (files.Length == 1 && newExt.Contains(imageExtension) && System.IO.File.Exists(files[0]))
            {
                // Checks if the files being added/dropped are an .exe or .lnk in which tye icons need to be extracted/processed
                cmdAddGroupIcon.BackgroundImage = handleIcon(files[0], imageExtension);
                Category.IconGlyph = null;
            }
        }

        public Bitmap handleIcon(String file, String imageExtension)
        {
            // Checks if the files being added/dropped are an .exe or .lnk in which tye icons need to be extracted/processed
            if (specialImageExt.Contains(imageExtension))
            {
                if (imageExtension == ".lnk")
                {
                    return handleLnkExt(file);
                }
                else
                {
                    return HighResIcon.Get(file);
                }
            }
            else
            {
                return BitmapFromFile(file);
            }
     
        }


        // Handle returning images of icon files (.lnk)
        public static Bitmap handleLnkExt(String file)
        {

            /*
            Shell shell = new Shell();
            string path = Path.GetDirectoryName(file);   // Get individual path/directory strings
            string file_name = Path.GetFileName(file);
            Shell32.Folder folder = shell.NameSpace(path); // Pass into Shell32 to get link for the shortcut
            FolderItem folderItem = folder.ParseName(file_name);


            ShellLinkObject link = (ShellLinkObject)folderItem.GetLink;
            */
            var ShellData = Kaitai.WindowsLnkFile.FromFile(file);
            
            
            var targetPath = "";
            var iconLC = "";

            // Pass #1 using Kaitai reading
            //LnkFile linkFile = Lnk.Lnk.LoadFile(file);


            if (ShellData.RelPath != null)
            {
                var test = Path.GetDirectoryName(file);
                targetPath = Path.GetFullPath(Path.GetDirectoryName(file) + "\\" + ShellData.RelPath.Str);
            }
            if(ShellData.IconLocation != null && ShellData.IconLocation.Str != null)
            {
                targetPath = ShellData.IconLocation.Str;
            }

            /*

            // Pass #2 using Lnk library
            if(string.IsNullOrEmpty(targetPath))
            {
                LnkFile linkFile = Lnk.Lnk.LoadFile(file);
                linkFile.TargetIDs.ForEach(s =>
                {
                    var sType = s.GetType().Name.ToUpper();
                    if (sType == "SHELLBAG0X2F")
                    {
                        targetPath += ((ShellBag0X2F)s).Value + "\\";
                    }
                    else if (sType == "SHELLBAG0X31")
                    {
                        targetPath += ((ShellBag0X31)s).ShortName + "\\";
                    }
                    else if (sType == "SHELLBAG0X32")
                    {
                        targetPath += ((ShellBag0X32)s).ShortName;
                    }
                    else if (sType == "SHELLBAG0X00")
                    {
                        ShellBag0X00 castedShellBag = ((ShellBag0X00)s);
                        //targetPath += ((ShellBag0X00)s).PropertyStore.Sheets.First().PropertyNames.First().Value; // Super super hacky
                        for (int i = 0; i < castedShellBag.PropertyStore.Sheets.Count; i++)
                        {
                            var testPath = "";
                            if (castedShellBag.PropertyStore.Sheets[i].PropertyNames.TryGetValue("2", out testPath))
                            {
                                if (System.IO.File.Exists(testPath))
                                {
                                    targetPath = testPath;
                                }
                            }
                        }

                        //((ShellBag0X00)s).PropertyStore.Sheets.First().PropertyNames.TryGetValue(2, out testPath); // Super super hacky
                    }
                });


                if (string.IsNullOrEmpty(iconLC))
                {
                    iconLC = linkFile.IconLocation;
                }
            }
            
            */


            //var iconLC = linkFile.IconLocation;


            // Pass #3 using IWshShortcut (native)
            if (string.IsNullOrEmpty(targetPath))
            {
                try
                {
                    //string[] testPath = handleWindowsApp.GetLnkTarget(file); // Try using old method to get path
                    IWshShortcut lnkIcon = (IWshShortcut)new WshShell().CreateShortcut(file);
                    String[] icLocation = lnkIcon.IconLocation.Split(',');
                    String testPath = lnkIcon.TargetPath;

                    if (string.IsNullOrEmpty(targetPath) && (System.IO.File.Exists(testPath) || Directory.Exists(testPath)))
                    {
                        targetPath = testPath;
                    }

                    if (string.IsNullOrEmpty(iconLC))
                    {
                        iconLC = icLocation[0];
                    }

                }
                catch (Exception e)
                { }
            }



            //String[] icLocation = iconLC.Split(',');
            // Check if iconLocation exists to get an .ico from; if not then take the image from the .exe it is referring to
            // Checks for link iconLocations as those are used by some applications

            // Return the icon
            try
            {
                if (!string.IsNullOrEmpty(iconLC) && !iconLC.Contains("http"))
                {

                    return HighResIcon.Get(Path.GetFullPath(expandEnvironment(iconLC)));
                }
                else if (string.IsNullOrEmpty(iconLC) && (targetPath == "" || !System.IO.File.Exists(targetPath)))
                {
                    return handleWindowsApp.getWindowsAppIcon(file);

                } else
                {
                    return HighResIcon.Get(Path.GetFullPath(expandEnvironment(targetPath)));
                }
            } catch (Exception e)
            {
                return HighResIcon.Get(Path.GetFullPath(expandEnvironment(file)));
            }
            
           
        }


        public static String handleExtName(String file)
        {
            string fileName = Path.GetFileName(file);
            file = Path.GetDirectoryName(Path.GetFullPath(file));
            Shell32.Folder shellFolder = shell.NameSpace(file);
            Shell32.FolderItem shellItem = shellFolder.Items().Item(fileName);

            return shellItem.Name;
        }

        // Below two functions highlights the background as you would if you hovered over it with a mosue
        // Use checkExtension to allow file dropping after a series of checks
        // Only highlights if the files being dropped are valid in extension wise
        private void pnlDragDropEnterExt(object sender, DragEventArgs e)
        {
            resetSelection();

            if (checkExtensions(e, extensionExt))
            {
                pnlAddShortcut.BackColor = Color.FromArgb(23, 23, 23);
            }
        }

        private void pnlDragDropEnterImg(object sender, DragEventArgs e)
        {
            resetSelection();

            if (checkExtensions(e, newExt))
            {
                pnlGroupIcon.BackColor = Color.FromArgb(23, 23, 23);
            }
        }

        // Series of checks to make sure it can be dropped
        public Boolean checkExtensions(DragEventArgs e, String[] exts)
        {

            // Make sure the file can be dragged dropped
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return false;

            if (e.Data.GetDataPresent("Shell IDList Array"))
            {
                 e.Effect = e.AllowedEffect;
                 return true;
            }


            // Get the list of files of the files dropped
            String[] files = (String[])e.Data.GetData(DataFormats.FileDrop);

            // Loop through each file and make sure the extension is allowed as defined by a series of arrays at the top of the script
            foreach (var file in files)
            {
                String ext = Path.GetExtension(file);

                if (exts.Contains(ext.ToLower()) || Directory.Exists(file))
                {
                    // Gives the effect that it can be dropped and unlocks the ability to drop files in
                    e.Effect = DragDropEffects.Copy;
                    return true;
                }
                else
                {
                    return false;
                }
            }
            return false;
        }

        //--------------------------------------
        // SAVE/EXIT/DELETE GROUP
        //--------------------------------------

        // Exit editor
        private void cmdExit_Click(object sender, EventArgs e)
        {
            this.Close();
            Client.Reload(); //flush and reload category panel
            Client.Reset();
        }

        // Save group
        private void cmdSave_Click(object sender, EventArgs e)
        {
            resetSelection();

            //List <Directory> directories = 

            if (txtGroupName.Text == Lang.T("group.namePlaceholder")) // Verify category name
            {
                lblErrorTitle.Text = Lang.T("group.errNoName");
                lblErrorTitle.Visible = true;
            }
            else if (IsNew && Directory.Exists(Path.Combine(Paths.ConfigPath, txtGroupName.Text)) ||
                     !IsNew && Category.Name != txtGroupName.Text && Directory.Exists(Path.Combine(Paths.ConfigPath, txtGroupName.Text)))
            {
                lblErrorTitle.Text = Lang.T("group.errNameExists");
                lblErrorTitle.Visible = true;
            }
            else if (!new Regex("^[0-9a-zA-Z \b]+$").IsMatch(txtGroupName.Text))
            {
                lblErrorTitle.Text = Lang.T("group.errSpecialChars");
                lblErrorTitle.Visible = true;
            }
            else if (Category.ShortcutList.Count == 0) // Verify shortcuts
            {
                lblErrorShortcut.Text = Lang.T("group.errNoShortcut");
                lblErrorShortcut.Visible = true;
            }
            else
            {
                if ((string)cmdAddGroupIcon.Tag == "Unchanged") // Verify icon
                {
                    cmdAddGroupIcon.BackgroundImage = constructIcons();
                    //lblErrorIcon.Text = "Must select group icon";
                    //lblErrorIcon.Visible = true;
                }
                try
                {
                    if (!IsNew)
                    {
                        //
                        // Delete old config
                        //
                        string configPath = Path.Combine(Paths.ConfigPath, Category.Name);
                        string shortcutPath = Path.Combine(Paths.ShortcutsPath, Regex.Replace(Category.Name, @"(_)+", " ") + ".lnk");

                        try
                        {
                            IFileManager fm = new TxFileManager();
                            using (TransactionScope scope1 = new TransactionScope())
                            {
                                fm.DeleteDirectory(configPath);
                                fm.Delete(shortcutPath);
                                scope1.Complete();
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(Lang.T("group.closeProgramsSave"));
                            return;
                        }
                    }
                    //
                    // Creating new config
                    //
                    //int width = int.Parse(lblNum.Text);

                    Category.Width = int.Parse(lblNum.Text);

                    //Category category = new Category(txtGroupName.Text, Category.ShortcutList, width, System.Drawing.ColorTranslator.ToHtml(CategoryColor), Category.Opacity); // Instantiate category

                    // Normalize string so it can be used in path; remove spaces
                    Category.Name = Regex.Replace(txtGroupName.Text, @"\s+", "_");

                    Category.CreateConfig(cmdAddGroupIcon.BackgroundImage); // Creating group config files

                    // v1.0.2 : comme pour Apparence, les raccourcis déjà posés (bureau, barre des tâches, menu Démarrer)
                    // prennent la nouvelle icône, puis Windows relit ses icônes. Fait ici en plus de CreateConfig,
                    // dont les erreurs sont avalées en silence (catch vide) et qui pourrait s'arrêter avant.
                    try
                    {
                        Category.RefreshShortcuts(Category.ShortcutIconPath(Path.Combine(Paths.ConfigPath, Category.Name)));
                        client.Classes.ShellLink.RefreshIconCache(); // nom complet : WindowsAPICodePack a aussi une classe ShellLink
                    }
                    catch { }
                    Client.LoadCategory(Path.Combine(Paths.ConfigPath, Category.Name)); // Loading visuals

                    this.Close();
                    Client.Reload();
                }
                catch (IOException ex)
                {
                    MessageBox.Show(ex.Message);
                }

                Client.Reset();
            }

        }

        // Delete group
        private void cmdDelete_Click(object sender, EventArgs e)
        {
            resetSelection();

            try
            {
                string configPath = Path.Combine(Paths.ConfigPath, Category.Name);
                string shortcutPath = Path.Combine(Paths.ShortcutsPath, Regex.Replace(Category.Name, @"(_)+", " ") + ".lnk");

                var dir = new DirectoryInfo(configPath);

                try
                {
                    IFileManager fm = new TxFileManager();
                    using (TransactionScope scope1 = new TransactionScope())
                    {
                        fm.DeleteDirectory(configPath);
                        fm.Delete(shortcutPath);
                        //this.Hide();
                        //this.Dispose();
                        this.Close();

                        Client.Reload(); //flush and reload category panels
                        scope1.Complete();
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show(Lang.T("group.closeProgramsDelete"));
                    return;
                }

            }
            catch (IOException ex)
            {
                MessageBox.Show(ex.Message);
            }
            Client.Reset();

        }

        //--------------------------------------
        // UI CUSTOMIZATION
        //--------------------------------------

        // Change category width
        private void cmdWidthUp_Click(object sender, EventArgs e)
        {
            resetSelection();

            int num = int.Parse(lblNum.Text);
            if (num > 19)
            {
                lblErrorNum.Text = Lang.T("group.errMaxWidth");
                lblErrorNum.Visible = true;
            }
            else
            {
                num++;
                lblErrorNum.Visible = false;
                lblNum.Text = num.ToString();
            }
        }
        private void cmdWidthDown_Click(object sender, EventArgs e)
        {
            resetSelection();

            int num = int.Parse(lblNum.Text);
            if (num == 1)
            {
                lblErrorNum.Text = Lang.T("group.errMinWidth");
                lblErrorNum.Visible = true;
            }
            else
            {
                num--;
                lblErrorNum.Visible = false;
                lblNum.Text = num.ToString();
            }
        }

        // Custom colors
        private void radioCustom_Click(object sender, MouseEventArgs e)
        {
            Color picked;
            if (frmColorPicker.Pick(this, pnlCustomColor.BackColor, out picked))
            {
                Category.ColorString = ColorTranslator.ToHtml(picked);
                //pnlCustomColor.Visible = true;
                pnlCustomColor.BackColor = picked;

                pnlCustomColor1.BackColor = Category.calculateHoverColor();
                Category.HoverColor = ColorTranslator.ToHtml(pnlCustomColor1.BackColor);
            }
        }

        private void pnlCustomColor1_Click(object sender, EventArgs e)
        {
            Color picked;
            if (frmColorPicker.Pick(this, pnlCustomColor1.BackColor, out picked))
            {
                Category.HoverColor = ColorTranslator.ToHtml(picked);
                pnlCustomColor1.BackColor = picked;
            }
        }

        private void radioDark_Click(object sender, EventArgs e)
        {
            Category.ColorString = System.Drawing.ColorTranslator.ToHtml(Color.FromArgb(31, 31, 31));
            //pnlCustomColor.Visible = false;
        }

        private void radioLight_Click(object sender, EventArgs e)
        {
            Category.ColorString = System.Drawing.ColorTranslator.ToHtml(Color.FromArgb(230, 230, 230));
            //pnlCustomColor.Visible = false;
        }

        // ---------- Option "Thème Windows" (fond flouté Acrylic, clair / sombre automatique) ----------

        private RadioButton radioTheme;

        // Ajoute le bouton "Thème Windows" dans l'onglet Color Config.
        // Les options existantes sont décalées à gauche pour lui faire de la place.
        private void AjouterOptionThemeWindows()
        {
            radioDark.Left = 12;
            radioLight.Left = 12;
            radioSystem.Left = 12;
            radioCustom.Left = 12;
            pnlCustomColor.Left = 131;
            pnlCustomColor1.Left = 154;

            radioTheme = new RadioButton();
            radioTheme.AutoSize = true;
            radioTheme.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(0)));
            radioTheme.ForeColor = Color.White;
            radioTheme.Location = new Point(165, 4);
            radioTheme.Name = "radioTheme";
            radioTheme.Text = Lang.T("group.colorTheme");
            radioTheme.UseVisualStyleBackColor = true;
            radioTheme.Click += new EventHandler(this.radioTheme_Click);

            Label lblThemeInfo = new Label();
            lblThemeInfo.AutoSize = true;
            lblThemeInfo.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(0)));
            lblThemeInfo.ForeColor = Color.Gray;
            lblThemeInfo.Location = new Point(183, 28);
            lblThemeInfo.Text = Lang.T("group.colorThemeInfo");

            colorConfigPage.Controls.Add(radioTheme);
            colorConfigPage.Controls.Add(lblThemeInfo);

            ApplyLanguage();
            BuildModernEditor();
        }

        // Barre de titre sombre, assortie à la fenêtre
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(this.Handle, !Theme.Light, Theme.Bg, Theme.Text);
            Theme.ApplyScrollbars(this);
        }

        // ---------- Traduction de la fenêtre ----------

        private void ApplyLanguage()
        {
            this.Text = Lang.T("group.titleNew");
            lblWith.Text = Lang.T("group.width");
            cmdSave.Text = Lang.T("group.save");
            cmdExit.Text = Lang.T("group.exit");
            cmdDelete.Text = Lang.T("group.delete");
            lblAddGroupIcon.Text = Lang.T("group.changeIcon");
            lblAddGroupIconDesc.Text = Lang.T("group.changeIconDesc");
            txtGroupName.Text = Lang.T("group.namePlaceholder");
            lblAddShortcut.Text = Lang.T("group.addShortcut");
            generalConfigPage.Text = Lang.T("group.tabGeneral");
            colorConfigPage.Text = Lang.T("group.tabColor");
            pnlAllowOpenAll.Text = Lang.T("group.allowOpenAll");
            IconSeparationText.Text = Lang.T("group.iconSeparation");
            IconSizeText.Text = Lang.T("group.iconSize");
            lblOpacityTooltip.Text = Lang.T("group.opacity");
            radioDark.Text = Lang.T("group.colorDark");
            radioLight.Text = Lang.T("group.colorLight");
            radioSystem.Text = Lang.T("group.colorSystem");
            radioCustom.Text = Lang.T("group.colorCustom");
            cmdSelectProgramPath.Text = Lang.T("group.selectProgram");
            label10.Text = Lang.T("group.programPath");
            cmdSelectDirectory.Text = Lang.T("group.selectDirectory");
            label5.Text = Lang.T("group.workingDir");
            label3.Text = Lang.T("group.arguments");
            confirmDelete.Text = Lang.T("group.yes");
            label2.Text = Lang.T("group.confirmDelete");

            // Les carrés de couleur personnalisée se placent juste après le texte (sa longueur dépend de la langue)
            pnlCustomColor.Left = radioCustom.Left + radioCustom.PreferredSize.Width + 6;
            pnlCustomColor1.Left = pnlCustomColor.Right + 8;
        }

        private void radioTheme_Click(object sender, EventArgs e)
        {
            Category.ColorString = "theme";
        }

        private void radioSystem_Click(object sender, EventArgs e)
        {
            Category.ColorString = "sys";
        }

        // Opacity buttons
        private void numOpacUp_Click(object sender, EventArgs e)
        {
            double op = double.Parse(lblOpacity.Text);
            op += 10;
            Category.Opacity = op;
            lblOpacity.Text = op.ToString();
            numOpacDown.Enabled = true;
            numOpacDown.BackgroundImage = global::client.Properties.Resources.NumDownWhite;

            if (op > 90)
            {
                numOpacUp.Enabled = false;
                numOpacUp.BackgroundImage = global::client.Properties.Resources.NumUpGray;
            }
        }

        private void numOpacDown_Click(object sender, EventArgs e)
        {
            double op = double.Parse(lblOpacity.Text);
            op -= 10;
            Category.Opacity = op;
            lblOpacity.Text = op.ToString();
            numOpacUp.Enabled = true;
            numOpacUp.BackgroundImage = global::client.Properties.Resources.NumUpWhite;

            if (op < 10)
            {
                numOpacDown.Enabled = false;
                numOpacDown.BackgroundImage = global::client.Properties.Resources.NumDownGray;
            }
        }

        //--------------------------------------
        // FORM VISUAL INTERACTIONS
        //--------------------------------------

        private bool iconHover, addHover;

        private void pnlGroupIcon_MouseEnter(object sender, EventArgs e)
        {
            iconHover = true;
            pnlGroupIcon.Invalidate();
        }

        private void pnlGroupIcon_MouseLeave(object sender, EventArgs e)
        {
            iconHover = pnlGroupIcon.ClientRectangle.Contains(pnlGroupIcon.PointToClient(Cursor.Position));
            pnlGroupIcon.Invalidate();
        }

        private void pnlAddShortcut_MouseEnter(object sender, EventArgs e)
        {
            addHover = true;
            pnlAddShortcut.Invalidate();
        }

        private void pnlAddShortcut_MouseLeave(object sender, EventArgs e)
        {
            addHover = pnlAddShortcut.ClientRectangle.Contains(pnlAddShortcut.PointToClient(Cursor.Position));
            pnlAddShortcut.Invalidate();
        }

        // Handles placeholder text for group name
        private void txtGroupName_MouseClick(object sender, MouseEventArgs e)
        {
            resetSelection();
            if (txtGroupName.Text == Lang.T("group.namePlaceholder"))
                txtGroupName.Text = "";
        }

        private void txtGroupName_Leave(object sender, EventArgs e)
        {
            if (txtGroupName.Text == "")
                txtGroupName.Text = Lang.T("group.namePlaceholder");
        }

        // Error labels
        private void txtGroupName_TextChanged(object sender, EventArgs e)
        {
            lblErrorTitle.Visible = false;
        }

        //--------------------------------------
        // SHORTCUT/PROGRAM SELECTION
        //--------------------------------------

        // Deselect selected program/shortcut
        public void resetSelection()
        {
            // If either timer has pending checks, do them before selected shortcut gets nulled
            if(validaitonTimerDirec.Enabled)
            {
                validaitonTimerDirec.Stop();
                validaitonTimerDirec_Tick(this, new EventArgs());
            }
            if(validationTimerPrgm.Enabled)
            {
                validationTimerPrgm.Stop();
                validationTimer_Tick(this, new EventArgs());
            }

            pnlArgumentTextbox.Enabled = false;
            cmdSelectDirectory.Enabled = false;
            pnlProgramPath.Enabled = false;
            cmdSelectProgramPath.Enabled = false;
            if (selectedShortcut != null)
            {
                pnlColor.Visible = true;
                pnlArguments.Visible = false;
                LayoutEditor();
                selectedShortcut.ucDeselected();
                selectedShortcut.IsSelected = false;
                selectedShortcut = null;
            }
        }

        // Enable the argument textbox once a shortcut/program has been selected
        public void enableSelection(ucProgramShortcut passedShortcut)
        {
            selectedShortcut = passedShortcut;
            passedShortcut.ucSelected();
            passedShortcut.IsSelected = true;

            pnlArgumentTextbox.Text = Category.ShortcutList[selectedShortcut.Position].Arguments;
            pnlArgumentTextbox.Enabled = true;

            pnlProgramPath.Text = Category.ShortcutList[selectedShortcut.Position].FilePath;
            pnlProgramPath.Enabled = true;
            cmdSelectProgramPath.Enabled = true;

            pnlWorkingDirectory.Text = Category.ShortcutList[selectedShortcut.Position].WorkingDirectory;
            pnlWorkingDirectory.Enabled = true;
            cmdSelectDirectory.Enabled = true;

            pnlColor.Visible = false;
            pnlArguments.Visible = true;
            LayoutEditor();
        }

        // Set the argument property to whatever the user set
        private void pnlArgumentTextbox_TextChanged(object sender, EventArgs e)
        {
            Category.ShortcutList[selectedShortcut.Position].Arguments = pnlArgumentTextbox.Text;
        }

        // Clear textbox focus
        private void pnlArgumentTextbox_KeyDown(object sender, System.Windows.Forms.KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                lblAddGroupIcon.Focus();


                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        // Manage the checkbox allowing opening all shortcuts
        private void pnlAllowOpenAll_CheckedChanged(object sender, EventArgs e)
        {
            Category.allowOpenAll = pnlAllowOpenAll.Checked;
        }

        private void cmdSelectDirectory_Click(object sender, EventArgs e)
        {
            CommonOpenFileDialog openFileDialog = new CommonOpenFileDialog()
            {
                EnsurePathExists = true,
                IsFolderPicker = true,
                InitialDirectory = Category.ShortcutList[selectedShortcut.Position].WorkingDirectory
            };

            if (openFileDialog.ShowDialog() == CommonFileDialogResult.Ok)
            {
                Category.ShortcutList[selectedShortcut.Position].WorkingDirectory = openFileDialog.FileName;
                pnlWorkingDirectory.Text = openFileDialog.FileName;
            }
            this.Focus();
        }

        private void cmdSelectProgramPath_Click(object sender, EventArgs e)
        {
            CommonOpenFileDialog openFileDialog = new CommonOpenFileDialog()
            {
                EnsurePathExists = true,
                IsFolderPicker = false,
                InitialDirectory = Category.ShortcutList[selectedShortcut.Position].WorkingDirectory
            };

            if (openFileDialog.ShowDialog() == CommonFileDialogResult.Ok)
            {
                Category.ShortcutList[selectedShortcut.Position].FilePath = openFileDialog.FileName;
                pnlProgramPath.Text = openFileDialog.FileName;
            }
            this.Focus();
        }


        // Wait 1 second for user to "finish typing"
        // Reset the timer everytime the text is changed
        private void pnlWorkingDirectory_TextChanged(object sender, EventArgs e)
        {
            validaitonTimerDirec.Stop();
            validaitonTimerDirec.Start();
        }

        private void pnlProgramPath_TextChanged(object sender, EventArgs e)
        {
            validationTimerPrgm.Stop();
            validationTimerPrgm.Start();
        }

        // Both timers actively validate the path after a certain amount of time
        private void validationTimer_Tick(object sender, EventArgs e)
        {
            validationTimerPrgm.Stop();
            if (fileRegex.IsMatch(pnlProgramPath.Text))
            {
                if (System.IO.File.Exists(pnlProgramPath.Text))
                {
                    Category.ShortcutList[selectedShortcut.Position].FilePath = pnlProgramPath.Text;
                }
            }
        }

        private void validaitonTimerDirec_Tick(object sender, EventArgs e)
        {
            validaitonTimerDirec.Stop();
            if (directoryRegex.IsMatch(pnlWorkingDirectory.Text))
            {
                if (System.IO.Directory.Exists(pnlWorkingDirectory.Text))
                {
                    Category.ShortcutList[selectedShortcut.Position].WorkingDirectory = pnlWorkingDirectory.Text;
                }
            }
        }

        private String getProperDirectory(String file)
        {
            try
            {
                if (Path.GetExtension(file).ToLower() == ".lnk")
                {
                    IWshShortcut extension = (IWshShortcut)new WshShell().CreateShortcut(file);

                    return Path.GetDirectoryName(extension.TargetPath);
                }
                else
                {
                    return Path.GetDirectoryName(file);
                }
            }
            catch (Exception)
            {
                return Paths.exeString;
            }
        }

        private void frmGroup_MouseClick(object sender, MouseEventArgs e)
        {
            if (pnlDeleteConfo.Visible)
            {
                pnlDeleteConfo.Visible = false;
            }

            resetSelection();
        }

        public static String expandEnvironment(string path)
        {
            if (path.Contains("%ProgramFiles%"))
            {
                path = path.Replace("%ProgramFiles%", "%ProgramW6432%");
            }

            return Environment.ExpandEnvironmentVariables(path);
        }

        private void frmGroup_SizeChanged(object sender, EventArgs e)
        {
            LayoutEditor();

            if (pnlDeleteConfo.Visible)
            {
                Point deleteButton = cmdDelete.FindForm().PointToClient(cmdDelete.Parent.PointToScreen(cmdDelete.Location));
                pnlDeleteConfo.Location = new Point(deleteButton.X - 63, deleteButton.Y - 100);
            }

        }

        private void openDeleteConformation(object sender, EventArgs e)
        {
            // Nouvelle interface : vraie fenêtre de confirmation au style de l'application
            // (l'ancien petit panneau s'affichait hors de la fenêtre ou derrière les cartes, d'où le clic "sans effet")
            if (modernReady)
            {
                if (frmConfirm.Ask(this, Lang.T("group.deleteGroup"),
                                   Lang.T("group.confirmDeleteNamed", Category.Name),
                                   Lang.T("group.delete")))
                    cmdDelete_Click(sender, e);
                return;
            }

            Point deleteButton = cmdDelete.FindForm().PointToClient(cmdDelete.Parent.PointToScreen(cmdDelete.Location));
            pnlDeleteConfo.Location = new Point(deleteButton.X - 63, deleteButton.Y - 100);
            pnlDeleteConfo.Visible = true;
        }

        private Image constructIcons()
        {
            List<Image> iconImages = new List<Image>();
            if (pnlShortcuts.Controls.Count >= 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    iconImages.Insert(0, ((ucProgramShortcut)pnlShortcuts.Controls[i]).logo);
                }
            }
            else
            {
                foreach (ucProgramShortcut controlItem in pnlShortcuts.Controls)
                {
                    iconImages.Insert(0, controlItem.logo);
                }
            }

            var image = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(image))
            {
                g.Clear(Color.Transparent);

                PointF drawLocation = new PointF(0, 0);
                int counter = 0;

                foreach (Image iconImage in iconImages)
                {
                    if (counter == 2)
                    {
                        counter = 0;
                        drawLocation.Y += 128;
                        drawLocation.X = 0;
                    }

                    g.DrawImage(ImageFunctions.ResizeImage(iconImage, 128, 128), drawLocation);

                    drawLocation.X += 128;
                    counter += 1;


                }
                g.Dispose();
            }
            return image;
        }

        private void cmdAddGroupIcon_BackgroundImageChanged(object sender, EventArgs e)
        {
            cmdAddGroupIcon.Tag = "Changed";
            pnlGroupIcon.Invalidate(); // cadre en trait plein maintenant qu'il y a une icône
        }

        public static Bitmap BitmapFromFile(string path)
        {
            var bytes = System.IO.File.ReadAllBytes(path);
            var ms = new MemoryStream(bytes);
            var bp = (Bitmap)Image.FromStream(ms);
            return bp;
        }

        private void pnlShortcuts_ControlAdded(object sender, ControlEventArgs e)
        {
            for(int i=0; i< pnlShortcuts.Controls.Count; i++)
            {
                ((ucProgramShortcut)pnlShortcuts.Controls[i]).ucProgramShortcut_ReadjustArrows(i);
            }
        }

        // Icon size
        private void IconSizeTopButton_Click(object sender, EventArgs e)
        {
            int iconSize = int.Parse(lblIconSize.Text);
            iconSize += 1;
            Category.IconSize = iconSize;
            lblIconSize.Text = iconSize.ToString();
            IconSizeBottomButton.Enabled = true;
            IconSizeBottomButton.BackgroundImage = global::client.Properties.Resources.NumDownWhite;

            if (iconSize > 255)
            {
                IconSizeTopButton.Enabled = false;
                IconSizeTopButton.BackgroundImage = global::client.Properties.Resources.NumUpGray;
            }
        }

        private void IconSizeBottomButton_Click(object sender, EventArgs e)
        {
            int iconSize = int.Parse(lblIconSize.Text);
            iconSize -= 1;
            Category.IconSize = iconSize;
            lblIconSize.Text = iconSize.ToString();
            IconSizeTopButton.Enabled = true;
            IconSizeTopButton.BackgroundImage = global::client.Properties.Resources.NumUpWhite;

            if (iconSize < 11)
            {
                IconSizeBottomButton.Enabled = false;
                IconSizeBottomButton.BackgroundImage = global::client.Properties.Resources.NumDownGray;
            }
        }

        // Icon separation
        private void IconSeparationTopButton_Click(object sender, EventArgs e)
        {
            int separation = int.Parse(lblIconSeparation.Text);
            separation += 1;
            Category.Separation = separation;
            lblIconSeparation.Text = separation.ToString();
            IconSeparationBottomButton.Enabled = true;
            IconSeparationBottomButton.BackgroundImage = global::client.Properties.Resources.NumDownWhite;

            if (separation > 49)
            {
                IconSeparationTopButton.Enabled = false;
                IconSeparationTopButton.BackgroundImage = global::client.Properties.Resources.NumUpGray;
            }
        }

        private void IconSeparationBottomButton_Click(object sender, EventArgs e)
        {
            int separation = int.Parse(lblIconSeparation.Text);
            separation -= 1;
            Category.Separation = separation;
            lblIconSeparation.Text = separation.ToString();
            IconSeparationTopButton.Enabled = true;
            IconSeparationTopButton.BackgroundImage = global::client.Properties.Resources.NumUpWhite;

            if (separation < 2)
            {
                IconSeparationBottomButton.Enabled = false;
                IconSeparationBottomButton.BackgroundImage = global::client.Properties.Resources.NumDownGray;
            }
        }

        private void cmdRightSettings_Click(object sender, EventArgs e)
        {
            if(groupSettingsTabControl.SelectedIndex<groupSettingsTabControl.TabCount)
            {
                groupSettingsTabControl.SelectedIndex += 1;
                cmdLeftSettings.Enabled = true;
                cmdLeftSettings.BackgroundImage = Resources.LeftArrow;

                if(groupSettingsTabControl.SelectedIndex== groupSettingsTabControl.TabCount-1)
                {
                    cmdRightSettings.BackgroundImage = Resources.RightArrowGrey;
                    cmdRightSettings.Enabled = false;
                }
            }

        }

        private void cmdLeftSettings_Click(object sender, EventArgs e)
        {
            if (groupSettingsTabControl.SelectedIndex > 0)
            {
                groupSettingsTabControl.SelectedIndex -= 1;
                cmdRightSettings.Enabled = true;
                cmdRightSettings.BackgroundImage = Resources.RightArrow;

                if (groupSettingsTabControl.SelectedIndex == 0)
                {
                    cmdLeftSettings.BackgroundImage = Resources.LeftArrowGrey;
                    cmdLeftSettings.Enabled = false;
                }
            }
        }
    
        // =================================================================================
        // NOUVELLE INTERFACE DE L'ÉDITEUR (même style que la fenêtre principale)
        // Les contrôles d'origine sont gardés (leur logique reste la même) mais replacés,
        // redessinés ou remplacés par des boutons modernes qui appellent les mêmes fonctions.
        // =================================================================================

        private Panel cardShortcuts;
        private RoundedPanel nameBox;

        // Texte d'exemple ("Nommez le nouveau groupe...") en gris, vrai nom en couleur normale
        private void UpdateNameColor()
        {
            txtGroupName.ForeColor = txtGroupName.Text == Lang.T("group.namePlaceholder") ? Theme.Sub : Theme.Text;
        }
        private Label lblNameTitle, lblIconHint, lblShortcutsTitle, lblAppearanceTitle, lblBackgroundTitle;
        private Label lblStOpacity, lblStIconSize, lblStSeparation, lblStWidth;
        private Stepper stOpacity, stIconSize, stSeparation, stWidth;
        private readonly Dictionary<string, ChipButton> styleChips = new Dictionary<string, ChipButton>();
        private ModernButton btnSave2, btnExit2, btnDelete2;
        private bool modernReady, layingOut;

        private static int S(int px) { return Theme.S(px); }

        private void BuildModernEditor()
        {
            SuspendLayout();
            BackColor = Theme.Bg;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimumSize = Size.Empty;
            try { Icon = IconLibrary.ToIcon(IconLibrary.CurrentAppLogo(64)); } catch { }

            // Anciens éléments masqués (remplacés plus bas)
            pictureBox1.Visible = false;
            pictureBox2.Visible = false;
            lblWith.Visible = false; lblNum.Visible = false; cmdWidthUp.Visible = false; cmdWidthDown.Visible = false;
            lblAddGroupIcon.Visible = false; lblAddGroupIconDesc.Visible = false;
            groupSettingsTabControl.Visible = false; cmdLeftSettings.Visible = false; cmdRightSettings.Visible = false;
            cmdSave.Visible = false; cmdExit.Visible = false; cmdDelete.Visible = false;

            Color error = Theme.Danger;

            // Tout est placé par LayoutEditor : on retire les ancrages d'origine (ils étiraient le cadre de l'icône)
            foreach (Control c in new Control[] { pnlGroupIcon, pnlColor, pnlArguments, pnlEnd, pnlShortcuts, txtGroupName,
                                                  lblErrorTitle, lblErrorIcon, lblErrorShortcut, lblErrorNum, pnlAllowOpenAll,
                                                  pnlCustomColor, pnlCustomColor1, cmdAddGroupIcon, cmdAddShortcut, lblAddShortcut })
            {
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            }
            pnlGroupIcon.AutoSize = false;
            pnlShortcuts.HandleCreated += (s, e) => Theme.ApplyScrollbars(pnlShortcuts);

            // ---------- En-tête : icône + nom ----------
            pnlGroupIcon.BackColor = Theme.Bg;
            pnlGroupIcon.Cursor = Cursors.Hand;
            pnlGroupIcon.Paint += PaintGroupIconBox;
            cmdAddGroupIcon.BackColor = Theme.AccentSoft;
            cmdAddGroupIcon.BackgroundImageLayout = ImageLayout.Zoom;
            cmdAddGroupIcon.Cursor = Cursors.Hand;
            cmdAddGroupIcon.AccessibleName = Lang.T("group.changeIcon");
            if ((string)cmdAddGroupIcon.Tag == "Unchanged")
            {
                // Nouveau groupe : un "+" dans la couleur de l'application (l'ancien "+" blanc était invisible en thème clair)
                cmdAddGroupIcon.BackgroundImage = IconLibrary.RenderUiGlyph(IconLibrary.UiPlus, Theme.AccentText, S(64), 1.6f);
                cmdAddGroupIcon.Tag = "Unchanged";
            }

            lblNameTitle = NewLabel(Lang.T("group.nameTitle"), Theme.UiFont(9F), Theme.Sub, Theme.Bg);
            Controls.Add(lblNameTitle);
            nameBox = new RoundedPanel { Radius = 8, FillColor = Theme.Card, BorderColor = Theme.ToggleBorder, BackColor = Theme.Bg };
            Controls.Add(nameBox);
            txtGroupName.Parent = nameBox;
            txtGroupName.BorderStyle = BorderStyle.None;
            txtGroupName.BackColor = Theme.Card;
            txtGroupName.Font = Theme.UiFont(13F);
            txtGroupName.Enter += (s, e) => { nameBox.BorderColor = Theme.AccentText; nameBox.Invalidate(); };
            txtGroupName.Leave += (s, e) => { nameBox.BorderColor = Theme.ToggleBorder; nameBox.Invalidate(); };
            txtGroupName.TextChanged += (s, e) => UpdateNameColor();
            nameBox.Click += (s, e) => txtGroupName.Focus();
            UpdateNameColor();
            lblIconHint = NewLabel(Lang.T("group.iconHint"), Theme.UiFont(9F), Theme.AccentText, Theme.Bg);
            Controls.Add(lblIconHint);
            lblErrorTitle.ForeColor = error; lblErrorTitle.BackColor = Theme.Bg;
            lblErrorIcon.ForeColor = error; lblErrorIcon.BackColor = Theme.Bg;

            // ---------- Carte "Raccourcis" ----------
            cardShortcuts = new Panel { BackColor = Theme.Bg };
            cardShortcuts.Paint += PaintCard;
            Controls.Add(cardShortcuts);
            lblShortcutsTitle = NewLabel("", Theme.UiFontSemibold(10.5F), Theme.Text, Theme.Card);
            lblShortcutsTitle.Location = new Point(S(20), S(16));
            cardShortcuts.Controls.Add(lblShortcutsTitle);

            pnlShortcuts.Parent = cardShortcuts;
            pnlShortcuts.BackColor = Theme.Card;
            pnlShortcuts.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            pnlShortcuts.ControlAdded += (s, e) => LayoutEditor();
            pnlShortcuts.ControlRemoved += (s, e) => LayoutEditor();

            pnlAddShortcut.Parent = cardShortcuts;
            pnlAddShortcut.AutoSize = false; // sinon le panneau garde sa grande taille d'origine
            pnlAddShortcut.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            pnlAddShortcut.BackColor = Theme.Card;
            pnlAddShortcut.Cursor = Cursors.Hand;
            pnlAddShortcut.Paint += PaintAddShortcut;
            cmdAddShortcut.BackColor = Theme.Card;
            cmdAddShortcut.BackgroundImage = IconLibrary.RenderUiGlyph(IconLibrary.UiPlus, Theme.AccentText, S(18));
            cmdAddShortcut.BackgroundImageLayout = ImageLayout.Center;
            lblAddShortcut.AutoSize = true;
            lblAddShortcut.ForeColor = Theme.AccentText;
            lblAddShortcut.BackColor = Theme.Card;
            lblAddShortcut.Font = Theme.UiFont(10.5F);
            lblErrorShortcut.Parent = cardShortcuts;
            lblErrorShortcut.ForeColor = error;
            lblErrorShortcut.BackColor = Theme.Card;

            // ---------- Carte "Apparence" (le panneau pnlColor d'origine, redessiné) ----------
            pnlColor.BackColor = Theme.Bg;
            pnlColor.Paint += PaintCard;
            lblAppearanceTitle = NewLabel(Lang.T("group.appearanceTitle"), Theme.UiFontSemibold(10.5F), Theme.Text, Theme.Card);
            lblBackgroundTitle = NewLabel(Lang.T("group.backgroundTitle"), Theme.UiFont(9F), Theme.Sub, Theme.Card);
            pnlColor.Controls.Add(lblAppearanceTitle);
            pnlColor.Controls.Add(lblBackgroundTitle);

            AddStyleChip("theme", Lang.T("group.colorTheme"), () => { radioTheme.Checked = true; radioTheme_Click(this, EventArgs.Empty); });
            AddStyleChip("dark", Lang.T("group.colorDark"), () => { radioDark.Checked = true; radioDark_Click(this, EventArgs.Empty); });
            AddStyleChip("light", Lang.T("group.colorLight"), () => { radioLight.Checked = true; radioLight_Click(this, EventArgs.Empty); });
            AddStyleChip("sys", Lang.T("group.colorSystem"), () => { radioSystem.Checked = true; radioSystem_Click(this, EventArgs.Empty); });
            AddStyleChip("custom", Lang.T("group.colorCustom"), () =>
            {
                radioCustom_Click(this, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0));
                if (StyleKey() == "custom") radioCustom.Checked = true;
            });

            // Petits carrés de la couleur personnalisée (fond + survol), visibles en mode "Personnalisée"
            foreach (Panel swatch in new[] { pnlCustomColor, pnlCustomColor1 })
            {
                swatch.Parent = pnlColor;
                swatch.Size = new Size(S(22), S(22));
                swatch.BorderStyle = BorderStyle.FixedSingle;
                swatch.Cursor = Cursors.Hand;
            }

            stOpacity = AddStepper(out lblStOpacity, Lang.T("group.opacity").TrimEnd(' ', ':', '\u00A0'),
                () => numOpacDown_Click(this, EventArgs.Empty), () => numOpacUp_Click(this, EventArgs.Empty));
            stIconSize = AddStepper(out lblStIconSize, Lang.T("group.iconSize").TrimEnd(' ', ':', '\u00A0'),
                () => IconSizeBottomButton_Click(this, EventArgs.Empty), () => IconSizeTopButton_Click(this, EventArgs.Empty));
            stSeparation = AddStepper(out lblStSeparation, Lang.T("group.iconSeparation").TrimEnd(' ', ':', '\u00A0'),
                () => IconSeparationBottomButton_Click(this, EventArgs.Empty), () => IconSeparationTopButton_Click(this, EventArgs.Empty));
            stWidth = AddStepper(out lblStWidth, Lang.T("group.iconsPerRow"),
                () => cmdWidthDown_Click(this, EventArgs.Empty), () => cmdWidthUp_Click(this, EventArgs.Empty));

            lblErrorNum.Parent = pnlColor;
            lblErrorNum.ForeColor = error;
            lblErrorNum.BackColor = Theme.Card;
            pnlAllowOpenAll.Parent = pnlColor;
            pnlAllowOpenAll.BackColor = Theme.Card;
            pnlAllowOpenAll.ForeColor = Theme.Text;
            pnlAllowOpenAll.Font = Theme.UiFont(10F);
            pnlAllowOpenAll.AutoSize = true;

            // ---------- Carte "détails du raccourci sélectionné" (panneau d'origine, recoloré) ----------
            pnlArguments.BackColor = Theme.Bg;
            pnlArguments.Paint += PaintCard;
            foreach (Control c in pnlArguments.Controls)
            {
                if (c is Label)
                {
                    if (c.Height <= 2) c.BackColor = Theme.Border; // lignes de séparation
                    else { c.BackColor = Theme.Card; c.ForeColor = Theme.Sub; }
                }
                else if (c is TextBox)
                {
                    c.BackColor = Theme.Card;
                    c.ForeColor = Theme.Text;
                }
                else if (c is Button)
                {
                    Button b = (Button)c;
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderSize = 1;
                    b.FlatAppearance.BorderColor = Theme.Border;
                    b.BackColor = Theme.Btn;
                    b.ForeColor = Theme.Text;
                }
            }

            // ---------- Confirmation de suppression ----------
            pnlDeleteConfo.BackColor = Theme.Card;
            foreach (Control c in pnlDeleteConfo.Controls)
            {
                c.ForeColor = Theme.Text;
                if (c is Label) c.BackColor = Theme.Card;
            }
            confirmDelete.FlatStyle = FlatStyle.Flat;
            confirmDelete.FlatAppearance.BorderSize = 0;
            confirmDelete.BackColor = Theme.Light ? Color.FromArgb(196, 43, 28) : Color.FromArgb(200, 60, 50);
            confirmDelete.ForeColor = Color.White;

            // ---------- Boutons du bas ----------
            pnlEnd.BackColor = Theme.Bg;
            btnSave2 = new ModernButton { Style = ModernButton.Kind.Primary, Text = Lang.T("group.save"), Font = Theme.UiFontSemibold(10.5F) };
            btnSave2.Click += cmdSave_Click;
            btnExit2 = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("group.exit"), Font = Theme.UiFont(10.5F) };
            btnExit2.Click += cmdExit_Click;
            btnDelete2 = new ModernButton { Style = ModernButton.Kind.Danger, Text = Lang.T("group.deleteGroup"), Font = Theme.UiFont(10.5F) };
            btnDelete2.Click += openDeleteConformation;
            foreach (ModernButton b in new[] { btnSave2, btnExit2, btnDelete2 })
            {
                b.Size = new Size(b.IdealWidth(), S(40));
                pnlEnd.Controls.Add(b);
            }

            modernReady = true;
            ResumeLayout(false);
            LayoutEditor();
        }

        private static Label NewLabel(string text, Font font, Color fore, Color back)
        {
            return new Label { Text = text, Font = font, ForeColor = fore, BackColor = back, AutoSize = true, UseMnemonic = false };
        }

        private void AddStyleChip(string key, string text, Action onClick)
        {
            ChipButton chip = new ChipButton { Text = text, Font = Theme.UiFont(9.75F), ParentColor = Theme.Card };
            chip.Size = new Size(chip.IdealWidth(), S(34));
            chip.Click += (s, e) => { onClick(); UpdateEditorValues(); };
            pnlColor.Controls.Add(chip);
            styleChips[key] = chip;
        }

        private Stepper AddStepper(out Label label, string text, Action minus, Action plus)
        {
            label = NewLabel(text, Theme.UiFont(10F), Theme.Text, Theme.Card);
            pnlColor.Controls.Add(label);
            Stepper stepper = new Stepper(Theme.Card);
            stepper.Minus.Click += (s, e) => { minus(); UpdateEditorValues(); };
            stepper.Plus.Click += (s, e) => { plus(); UpdateEditorValues(); };
            stepper.Minus.AccessibleName = text + " -";
            stepper.Plus.AccessibleName = text + " +";
            pnlColor.Controls.Add(stepper);
            return stepper;
        }

        // Style de fond actuel du groupe
        private string StyleKey()
        {
            string color = Category.ColorString ?? "";
            if (color == "theme") return "theme";
            if (color == "sys") return "sys";
            try
            {
                Color c = ImageFunctions.FromString(color);
                if (c.R == 31 && c.G == 31 && c.B == 31) return "dark";
                if (c.R == 230 && c.G == 230 && c.B == 230) return "light";
            }
            catch { }
            return "custom";
        }

        // Recopie les valeurs des réglages d'origine dans les nouveaux contrôles
        private void UpdateEditorValues()
        {
            if (!modernReady) return;
            stOpacity.Value = lblOpacity.Text + " %";
            stIconSize.Value = lblIconSize.Text;
            stSeparation.Value = lblIconSeparation.Text;
            stWidth.Value = lblNum.Text;

            string key = StyleKey();
            foreach (KeyValuePair<string, ChipButton> chip in styleChips) chip.Value.Selected = chip.Key == key;
            pnlCustomColor.Visible = key == "custom";
            pnlCustomColor1.Visible = key == "custom";
            LayoutEditor();
        }

        // Place tous les éléments (appelé à chaque changement : ajout/suppression de raccourci, sélection...)
        // Fenêtre en paysage :  [ icône + nom                                   ]
        //                       [ Raccourcis (liste)  |  Apparence / détails      ]
        //                       [ Supprimer                    Fermer  Enregistrer ]
        private const int EditorWidth = 1120;

        private void LayoutEditor()
        {
            if (!modernReady || layingOut) return;
            layingOut = true;
            SuspendLayout();
            try
            {
                int pad = S(32);
                int w = S(EditorWidth) - 2 * pad;
                int gap = S(20);
                int rightW = S(500);
                int leftW = w - rightW - gap;

                // En-tête
                pnlGroupIcon.Bounds = new Rectangle(pad, S(28), S(76), S(76));
                cmdAddGroupIcon.Bounds = new Rectangle(S(10), S(10), S(56), S(56));
                int textLeft = pad + S(96);
                lblNameTitle.Location = new Point(textLeft, S(26));
                lblErrorTitle.Location = new Point(lblNameTitle.Right + S(12), S(26));
                nameBox.Bounds = new Rectangle(textLeft, S(48), leftW - S(96), S(44));
                txtGroupName.Bounds = new Rectangle(S(14), (nameBox.Height - txtGroupName.Height) / 2, nameBox.Width - S(28), txtGroupName.Height);
                lblIconHint.Location = new Point(textLeft, nameBox.Bottom + S(8));
                lblErrorIcon.Location = new Point(pad, pnlGroupIcon.Bottom + S(2));
                int top = Math.Max(pnlGroupIcon.Bottom, lblIconHint.Bottom) + S(22);

                // Colonne de droite : "Apparence" (ou détails du raccourci sélectionné)
                int innerLeft = S(20);
                lblAppearanceTitle.Location = new Point(innerLeft, S(16));
                lblBackgroundTitle.Location = new Point(innerLeft, S(48));
                int cx = innerLeft, cy = S(70);
                foreach (ChipButton chip in styleChips.Values)
                {
                    if (cx + chip.Width > rightW - innerLeft) { cx = innerLeft; cy += chip.Height + S(8); }
                    chip.Location = new Point(cx, cy);
                    cx += chip.Width + S(8);
                }
                if (pnlCustomColor.Visible)
                {
                    if (cx + S(56) > rightW - innerLeft) { cx = innerLeft; cy += S(42); }
                    pnlCustomColor.Location = new Point(cx + S(2), cy + S(6));
                    pnlCustomColor1.Location = new Point(cx + S(30), cy + S(6));
                }
                int rowY = cy + S(34) + S(20);
                Label[] labels = { lblStOpacity, lblStIconSize, lblStSeparation, lblStWidth };
                Stepper[] steppers = { stOpacity, stIconSize, stSeparation, stWidth };
                for (int i = 0; i < steppers.Length; i++)
                {
                    steppers[i].Location = new Point(rightW - innerLeft - steppers[i].Width, rowY);
                    labels[i].Location = new Point(innerLeft, rowY + (steppers[i].Height - labels[i].Height) / 2);
                    rowY += S(46);
                }
                lblErrorNum.Location = new Point(innerLeft, rowY - S(6));
                pnlAllowOpenAll.Location = new Point(innerLeft, rowY + S(10));
                int appearanceH = pnlAllowOpenAll.Bottom + S(18);
                int detailsH = pnlArguments.Visible ? pnlArguments.Height : 0;

                // Hauteur de la rangée : au moins celle de la carte "Apparence", et assez pour 5 raccourcis
                int count = pnlShortcuts.Controls.Count;
                int rowH = count > 0 ? pnlShortcuts.Controls[0].Height : S(50);
                int listChrome = S(48) + S(8) + S(46) + S(32); // titre + marge + "Ajouter" + marge du bas
                int cardH = Math.Max(Math.Max(appearanceH, detailsH), listChrome + 5 * rowH);

                pnlColor.Bounds = new Rectangle(pad + leftW + gap, top, rightW, cardH);
                pnlArguments.Location = new Point(pad + leftW + gap, top);
                pnlArguments.Width = rightW;

                // Colonne de gauche : carte "Raccourcis", la liste défile si elle est trop longue
                lblShortcutsTitle.Text = Lang.T("group.shortcutsTitle", count);
                int innerW = leftW - S(24);
                int listMax = cardH - listChrome;
                int listH = Math.Min(count * rowH, listMax);
                bool scroll = count * rowH > listMax;
                pnlShortcuts.Visible = count > 0;
                pnlShortcuts.Bounds = new Rectangle(S(12), S(48), innerW, Math.Max(1, listH));
                pnlShortcuts.AutoScroll = scroll;
                int rowWidth = innerW - (scroll ? SystemInformation.VerticalScrollBarWidth + S(2) : 0);
                foreach (Control row in pnlShortcuts.Controls) row.Width = rowWidth;

                int addTop = count > 0 ? pnlShortcuts.Bottom + S(8) : S(48);
                pnlAddShortcut.Bounds = new Rectangle(S(12), addTop, innerW, S(46));
                int plus = S(22);
                int total = plus + S(6) + lblAddShortcut.PreferredWidth;
                int x0 = (innerW - total) / 2;
                cmdAddShortcut.Bounds = new Rectangle(x0, (S(46) - plus) / 2, plus, plus);
                lblAddShortcut.Location = new Point(x0 + plus + S(6), (S(46) - lblAddShortcut.Height) / 2);
                lblErrorShortcut.Location = new Point(S(16), pnlAddShortcut.Bottom + S(6));
                cardShortcuts.Bounds = new Rectangle(pad, top, leftW, cardH);

                // Boutons du bas
                pnlEnd.Bounds = new Rectangle(pad, top + cardH + S(20), w, S(44));
                btnSave2.Location = new Point(w - btnSave2.Width, 0);
                btnExit2.Location = new Point(btnSave2.Left - S(10) - btnExit2.Width, 0);
                btnDelete2.Location = new Point(0, 0);
                cmdDelete.Location = btnDelete2.Location; // la confirmation s'affiche près de ce bouton

                // Taille de la fenêtre
                int width = S(EditorWidth);
                int height = Math.Min(pnlEnd.Bottom + S(24), Screen.FromControl(this).WorkingArea.Height - S(60));
                if (ClientSize.Width != width || ClientSize.Height != height)
                    ClientSize = new Size(width, height);
            }
            finally
            {
                ResumeLayout(true);
                layingOut = false;
            }
        }

        // ---------- Dessins ----------

        private void PaintCard(object sender, PaintEventArgs e)
        {
            Control c = (Control)sender;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Bg);
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedRect(new Rectangle(0, 0, c.Width - 1, c.Height - 1), S(12)))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) e.Graphics.FillPath(b, path);
                using (Pen p = new Pen(Theme.Border)) e.Graphics.DrawPath(p, path);
            }
        }

        private void PaintAddShortcut(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Card);
            Rectangle r = new Rectangle(1, 1, pnlAddShortcut.Width - 3, pnlAddShortcut.Height - 3);
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedRect(r, S(8)))
            {
                if (addHover) using (SolidBrush b = new SolidBrush(Theme.Btn)) e.Graphics.FillPath(b, path);
                using (Pen p = new Pen(Theme.ToggleBorder) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
                    e.Graphics.DrawPath(p, path);
            }
            Color back = addHover ? Theme.Btn : Theme.Card;
            if (lblAddShortcut.BackColor != back) { lblAddShortcut.BackColor = back; cmdAddShortcut.BackColor = back; }
        }

        private void PaintGroupIconBox(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Bg);
            Rectangle r = new Rectangle(1, 1, pnlGroupIcon.Width - 3, pnlGroupIcon.Height - 3);
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedRect(r, S(16)))
            {
                using (SolidBrush b = new SolidBrush(Theme.AccentSoft)) e.Graphics.FillPath(b, path);
                bool empty = (string)cmdAddGroupIcon.Tag == "Unchanged";
                using (Pen p = new Pen(iconHover ? Theme.AccentText : (empty ? Theme.ToggleBorder : Theme.Border), 1.5f))
                {
                    if (empty) p.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                    e.Graphics.DrawPath(p, path);
                }
            }
        }
}
}
